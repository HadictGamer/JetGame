using JetCombat.Flight;
using JetCombat.Settings;
using UnityEngine;

namespace JetCombat.VFX
{
    /// <summary>
    /// High-altitude world-space engine contrails behind the jet nozzles (5000-6500 m+),
    /// scaling width and opacity slightly with throttle and fading out with distance/age.
    /// Completely separate from local-space WingVapourController. Zero per-frame allocations.
    /// </summary>
    public class ContrailController : MonoBehaviour
    {
        [SerializeField] private FlightController flightController;
        [SerializeField] private JetEffectsData effectsData;
        [SerializeField] private Vector3 leftNozzleOffset = new Vector3(-1.1f, 0f, -6.5f);
        [SerializeField] private Vector3 rightNozzleOffset = new Vector3(1.1f, 0f, -6.5f);

        private TrailRenderer[] trails;
        private GraphicsSettingsManager graphicsSettings;
        private bool contrailsEnabledByQuality = true;
        private float qualityScale = 1f;

        private void Awake()
        {
            if (flightController == null) flightController = GetComponentInParent<FlightController>();
            BuildTrails();
        }

        private void OnDisable()
        {
            if (graphicsSettings != null) graphicsSettings.OnQualityChanged -= HandleQualityChanged;
            SetTrailsEmitting(false);
        }

        public void Configure(FlightController fc, JetEffectsData data)
        {
            if (fc != null) flightController = fc;
            if (data != null) effectsData = data;
            ApplyStaticTrailSettings();
        }

        public void BindGraphicsSettings(GraphicsSettingsManager manager)
        {
            if (graphicsSettings != null) graphicsSettings.OnQualityChanged -= HandleQualityChanged;
            graphicsSettings = manager;
            if (graphicsSettings != null)
            {
                graphicsSettings.OnQualityChanged += HandleQualityChanged;
                HandleQualityChanged(graphicsSettings.CurrentLevel, graphicsSettings.CurrentPreset);
            }
        }

        private void HandleQualityChanged(GraphicsQualityLevel level, GraphicsPreset preset)
        {
            contrailsEnabledByQuality = preset.enableWingVapour;
            qualityScale = Mathf.Max(0.35f, preset.vfxEmissionMultiplier);
        }

        private void BuildTrails()
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var mat = new Material(unlit) { name = "Runtime_Contrail_URP" };
            mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = 3000;

            var curve = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.5f, 0.65f),
                new Keyframe(1f, 0.10f));

            trails = new TrailRenderer[2];
            trails[0] = CreateTrail("EngineContrail_L", leftNozzleOffset, mat, curve);
            trails[1] = CreateTrail("EngineContrail_R", rightNozzleOffset, mat, curve);
            ApplyStaticTrailSettings();
        }

        private TrailRenderer CreateTrail(string goName, Vector3 localPos, Material mat, AnimationCurve widthCurve)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            var tr = go.AddComponent<TrailRenderer>();
            tr.sharedMaterial = mat;
            tr.widthCurve = widthCurve;
            tr.minVertexDistance = 4f;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            tr.emitting = false;
            return tr;
        }

        private void ApplyStaticTrailSettings()
        {
            if (trails == null) return;
            float life = effectsData != null ? effectsData.contrailLifetime : 12f;
            for (int i = 0; i < trails.Length; i++)
            {
                if (trails[i] != null) trails[i].time = life;
            }
        }

        private void Update()
        {
            if (flightController == null || effectsData == null || trails == null) return;

            if (!contrailsEnabledByQuality)
            {
                SetTrailsEmitting(false);
                return;
            }

            float altFactor = Mathf.InverseLerp(effectsData.contrailMinAltitude, effectsData.contrailFullAltitude, flightController.Altitude);
            if (altFactor <= 0.01f || flightController.Speed < 30f)
            {
                SetTrailsEmitting(false);
                return;
            }

            float throttle = Mathf.Clamp01(flightController.Throttle);
            float width = Mathf.Lerp(effectsData.contrailMinWidth, effectsData.contrailMaxWidth, throttle);
            float alpha = Mathf.Lerp(effectsData.contrailBaseAlpha, effectsData.contrailThrottleAlpha, throttle) * altFactor * qualityScale;
            Color startCol = new Color(0.96f, 0.98f, 1f, Mathf.Clamp01(alpha));
            Color endCol = new Color(0.96f, 0.98f, 1f, 0f);

            for (int i = 0; i < trails.Length; i++)
            {
                var tr = trails[i];
                if (tr == null) continue;
                tr.emitting = true;
                tr.widthMultiplier = width;
                tr.startColor = startCol;
                tr.endColor = endCol;
            }
        }

        private void SetTrailsEmitting(bool emit)
        {
            if (trails == null) return;
            for (int i = 0; i < trails.Length; i++)
            {
                if (trails[i] != null && trails[i].emitting != emit)
                {
                    trails[i].emitting = emit;
                }
            }
        }
    }
}
