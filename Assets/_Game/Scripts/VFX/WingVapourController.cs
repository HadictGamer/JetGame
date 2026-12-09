using JetCombat.Diagnostics;
using JetCombat.Flight;
using JetCombat.Settings;
using UnityEngine;

namespace JetCombat.VFX
{
    /// <summary>
    /// Drives local-space upper-wing/root vapour (extreme turns only with hysteresis)
    /// and world-space white wingtip trails (real turns >= 2.5 G or >= 30 deg bank with pitch input).
    /// Zero per-frame allocations.
    /// </summary>
    public class WingVapourController : MonoBehaviour
    {
        [SerializeField] private FlightController flightController;
        [SerializeField] private JetEffectsData effectsData;
        [SerializeField] private TrailRenderer[] wingtipTrails;
        [SerializeField] private ParticleSystem[] upperWingParticles;
        [SerializeField] private ParticleSystem[] wingRootParticles;

        private GraphicsSettingsManager graphicsSettings;
        private float currentIntensity;
        private float lastAppliedIntensity = -1f;
        private float qualityEmissionScale = 0.75f;
        private bool vapourEnabledByQuality = true;
        private bool vapourHysteresisActive;

        public bool IsVapourActive => vapourHysteresisActive && currentIntensity > 0.01f;
        public bool IsWingtipTrailEmitting => wingtipTrails != null && wingtipTrails.Length > 0 && wingtipTrails[0] != null && wingtipTrails[0].emitting;

        private void Awake()
        {
            if (flightController == null)
            {
                flightController = GetComponentInParent<FlightController>();
            }
            ApplyStaticParticleSettings();
            ApplyStaticTrailSettings();
        }

        private void ApplyStaticParticleSettings()
        {
            if (effectsData == null) return;
            SetLifetime(upperWingParticles, effectsData.vapourLifetime);
            SetLifetime(wingRootParticles, effectsData.vapourLifetime);
        }

        private void ApplyStaticTrailSettings()
        {
            if (wingtipTrails == null || effectsData == null) return;

            var curve = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.7f, 0.45f),
                new Keyframe(1f, 0.05f));

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            Material trailMat = new Material(unlit) { name = "Runtime_WingtipTrail_URP" };
            trailMat.SetColor("_BaseColor", Color.white);
            if (trailMat.HasProperty("_Surface")) trailMat.SetFloat("_Surface", 1f);
            if (trailMat.HasProperty("_SrcBlend")) trailMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (trailMat.HasProperty("_DstBlend")) trailMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (trailMat.HasProperty("_ZWrite")) trailMat.SetFloat("_ZWrite", 0f);
            trailMat.renderQueue = 3000;

            for (int i = 0; i < wingtipTrails.Length; i++)
            {
                TrailRenderer tr = wingtipTrails[i];
                if (tr == null) continue;
                tr.time = effectsData.wingtipTrailTime;
                tr.minVertexDistance = 1.5f;
                tr.widthCurve = curve;
                tr.sharedMaterial = trailMat;
                tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tr.receiveShadows = false;
                tr.emitting = false;
            }
        }

        private static void SetLifetime(ParticleSystem[] systems, float lifetime)
        {
            if (systems == null) return;
            float clamped = Mathf.Clamp(lifetime, 0.15f, 0.4f);
            for (int i = 0; i < systems.Length; i++)
            {
                if (systems[i] == null) continue;
                var main = systems[i].main;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.startLifetime = clamped;
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
            }
        }

        private void OnDisable()
        {
            if (graphicsSettings != null)
            {
                graphicsSettings.OnQualityChanged -= HandleQualityChanged;
            }
        }

        public void BindGraphicsSettings(GraphicsSettingsManager manager)
        {
            if (graphicsSettings != null)
            {
                graphicsSettings.OnQualityChanged -= HandleQualityChanged;
            }

            graphicsSettings = manager;
            if (graphicsSettings != null)
            {
                graphicsSettings.OnQualityChanged += HandleQualityChanged;
                HandleQualityChanged(graphicsSettings.CurrentLevel, graphicsSettings.CurrentPreset);
            }
        }

        private void HandleQualityChanged(GraphicsQualityLevel level, GraphicsPreset preset)
        {
            qualityEmissionScale = preset.vfxEmissionMultiplier;
            vapourEnabledByQuality = preset.enableWingVapour;
        }

        private void Update()
        {
            if (flightController == null || effectsData == null) return;
            long tVap = FrameSpikeLogger.Begin();

            Vector3 projUp = Vector3.ProjectOnPlane(flightController.transform.up, flightController.transform.forward);
            float bankDeg = projUp.sqrMagnitude > 0.0001f ? Vector3.Angle(Vector3.up, projUp) : 0f;

            EvaluateEffects(
                flightController.Speed,
                Mathf.Abs(flightController.GForce),
                Mathf.Abs(flightController.AngleOfAttack),
                bankDeg,
                Mathf.Abs(flightController.ElevatorDeflection),
                Time.deltaTime);

            FrameSpikeLogger.End(SpikeSystemId.Vapour, tVap);
        }

        public void EvaluateEffects(float speed, float absG, float absAoA, float bankDeg, float absPitchInput, float dt)
        {
            if (effectsData == null) return;

            if (!vapourEnabledByQuality)
            {
                vapourHysteresisActive = false;
                currentIntensity = 0f;
                ApplyVapourParticles(0f);
                UpdateWingtipTrails(false, 0f);
                return;
            }

            // 1. Wing vapour (extreme turns only + hysteresis)
            bool hasSpeed = speed >= effectsData.vapourMinSpeed;
            if (!vapourHysteresisActive)
            {
                if (hasSpeed && (absG >= effectsData.vapourMinG || absAoA >= effectsData.vapourMinAoA))
                {
                    vapourHysteresisActive = true;
                }
            }
            else
            {
                if (!hasSpeed || (absG < effectsData.vapourOffG && absAoA < effectsData.vapourOffAoA))
                {
                    vapourHysteresisActive = false;
                }
            }

            float targetIntensity = 0f;
            if (vapourHysteresisActive)
            {
                float speedFactor = Mathf.InverseLerp(effectsData.vapourMinSpeed, effectsData.vapourMinSpeed + 60f, speed);
                float gFactor = Mathf.InverseLerp(effectsData.vapourOffG, effectsData.vapourFullG, absG);
                float aoaFactor = Mathf.InverseLerp(effectsData.vapourOffAoA, effectsData.vapourFullAoA, absAoA);
                targetIntensity = Mathf.Clamp01(speedFactor * Mathf.Max(gFactor, aoaFactor) * effectsData.humidity);
            }

            float fadeRate = vapourHysteresisActive ? effectsData.vapourFadeRate : effectsData.vapourFadeRate * 1.5f;
            currentIntensity = Mathf.MoveTowards(currentIntensity, targetIntensity, dt * fadeRate);
            if (Mathf.Abs(currentIntensity - lastAppliedIntensity) > 0.01f)
            {
                lastAppliedIntensity = currentIntensity;
                ApplyVapourParticles(currentIntensity);
            }

            // 2. Wingtip trails (world space, real turns >= 2.5 G or >= 30 deg bank with pitch input)
            bool trailCondition = speed >= effectsData.wingtipTrailMinSpeed &&
                (absG >= effectsData.wingtipTrailMinG ||
                 (bankDeg >= effectsData.wingtipTrailMinBankDeg && absPitchInput >= effectsData.wingtipTrailMinPitchInput));
            float gNorm = Mathf.InverseLerp(effectsData.wingtipTrailMinG, effectsData.wingtipTrailFullG, absG);
            UpdateWingtipTrails(trailCondition, gNorm);
        }

        private void ApplyVapourParticles(float intensity)
        {
            UpdateParticleGroup(upperWingParticles, intensity * effectsData.maxUpperWingEmission * qualityEmissionScale);
            UpdateParticleGroup(wingRootParticles, intensity * effectsData.maxWingRootEmission * qualityEmissionScale);
        }

        private void UpdateWingtipTrails(bool active, float gNorm)
        {
            if (wingtipTrails == null || effectsData == null) return;

            float width = Mathf.Lerp(effectsData.wingtipTrailMinWidth, effectsData.wingtipTrailMaxWidth, gNorm);
            float alpha = Mathf.Lerp(effectsData.wingtipTrailMinAlpha, effectsData.wingtipTrailMaxAlpha, gNorm);
            Color startCol = new Color(0.96f, 0.98f, 1f, alpha);
            Color endCol = new Color(0.96f, 0.98f, 1f, 0f);

            for (int i = 0; i < wingtipTrails.Length; i++)
            {
                TrailRenderer tr = wingtipTrails[i];
                if (tr == null) continue;
                tr.emitting = active;
                if (active)
                {
                    tr.widthMultiplier = width;
                    tr.startColor = startCol;
                    tr.endColor = endCol;
                }
            }
        }

        private void UpdateParticleGroup(ParticleSystem[] systems, float rate)
        {
            if (systems == null) return;

            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem ps = systems[i];
                if (ps == null) continue;
                var emission = ps.emission;
                emission.rateOverTimeMultiplier = rate;
            }
        }
    }
}
