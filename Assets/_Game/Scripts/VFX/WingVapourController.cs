using JetCombat.Diagnostics;
using JetCombat.Flight;
using JetCombat.Settings;
using UnityEngine;

namespace JetCombat.VFX
{
    /// <summary>
    /// Drives upper-wing, LEX/wing-root, and wingtip vapour in world space based on G-load,
    /// angle of attack (including low-speed Cobras), humidity, altitude, and GraphicsSettings.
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

        private void Awake()
        {
            if (flightController == null)
            {
                flightController = GetComponentInParent<FlightController>();
            }
            ApplyStaticParticleSettings();
        }

        private void ApplyStaticParticleSettings()
        {
            if (effectsData == null) return;
            SetLifetime(upperWingParticles, effectsData.vapourLifetime);
            SetLifetime(wingRootParticles, effectsData.vapourLifetime);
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

            if (!vapourEnabledByQuality)
            {
                currentIntensity = 0f;
                ApplyEffects(0f);
                FrameSpikeLogger.End(SpikeSystemId.Vapour, tVap);
                return;
            }

            float speedFactor = Mathf.InverseLerp(effectsData.vapourMinSpeed, effectsData.vapourMinSpeed + 60f, flightController.Speed);
            float gFactor = Mathf.InverseLerp(effectsData.vapourMinG, effectsData.vapourFullG, Mathf.Abs(flightController.GForce));
            float aoaFactor = Mathf.InverseLerp(effectsData.vapourMinAoA, effectsData.vapourFullAoA, Mathf.Abs(flightController.AngleOfAttack));
            float altFactor = Mathf.Exp(-Mathf.Max(0f, flightController.Altitude) / 8500f);

            // High AoA (e.g. Cobra at low speed) or >= 4G turns both produce upper-wing/LEX vapour.
            float loadFactor = Mathf.Max(gFactor, aoaFactor);
            float targetIntensity = Mathf.Clamp01(speedFactor * loadFactor * effectsData.humidity * altFactor);

            float fadeRate = targetIntensity < currentIntensity ? 5f : 4f;
            currentIntensity = Mathf.MoveTowards(currentIntensity, targetIntensity, Time.deltaTime * fadeRate);
            if (Mathf.Abs(currentIntensity - lastAppliedIntensity) > 0.01f)
            {
                lastAppliedIntensity = currentIntensity;
                ApplyEffects(currentIntensity);
            }
            FrameSpikeLogger.End(SpikeSystemId.Vapour, tVap);
        }

        private void ApplyEffects(float intensity)
        {
            UpdateWingtipTrails(intensity);
            UpdateParticleGroup(upperWingParticles, intensity * effectsData.maxUpperWingEmission * qualityEmissionScale);
            UpdateParticleGroup(wingRootParticles, intensity * effectsData.maxWingRootEmission * qualityEmissionScale);
        }

        private void UpdateWingtipTrails(float intensity)
        {
            if (wingtipTrails == null) return;

            for (int i = 0; i < wingtipTrails.Length; i++)
            {
                TrailRenderer tr = wingtipTrails[i];
                if (tr == null) continue;
                if (tr.emitting) tr.emitting = false;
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
