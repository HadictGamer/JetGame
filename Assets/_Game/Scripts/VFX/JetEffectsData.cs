using UnityEngine;

namespace JetCombat.VFX
{
    /// <summary>
    /// Tuning parameters for Mach 1 sonic boom, condensation cloud, shock ring, and fighter wing vapour.
    /// </summary>
    [CreateAssetMenu(fileName = "JetEffectsData", menuName = "Jet Combat/Jet Effects Data")]
    public class JetEffectsData : ScriptableObject
    {
        [Header("Atmosphere")]
        [Range(0f, 1f)] public float humidity = 0.75f;

        [Header("Mach 1 Sonic Boom & Mach Cone")]
        [Range(0.8f, 0.99f)] public float machResetThreshold = 0.96f;
        [Min(0f)] public float boomShakeIntensity = 0.28f;
        [Min(0.05f)] public float boomShakeDuration = 0.4f;
        [Min(500f)] public float maxBoomAudibleDistance = 8000f;

        [Header("Prandtl-Glauert Condensation & Shock Ring")]
        [Range(0.85f, 1f)] public float condensationMinMach = 0.95f;
        [Range(1f, 1.15f)] public float condensationMaxMach = 1.05f;
        [Min(0.2f)] public float condensationDuration = 1.5f;
        [Min(0.2f)] public float condensationMaxScale = 1.35f;
        [Min(0.1f)] public float shockRingDuration = 0.65f;
        [Min(2f)] public float shockRingMaxScale = 22f;

        [Header("Wing Vapour (Upper Surface, LEX/Root & Wingtip)")]
        [Min(1f)] public float vapourMinG = 4.0f;
        [Min(2f)] public float vapourFullG = 7.5f;
        [Range(5f, 35f)] public float vapourMinAoA = 14f;
        [Range(15f, 50f)] public float vapourFullAoA = 28f;
        [Min(10f)] public float vapourMinSpeed = 40f;
        [Range(0.15f, 0.6f)] public float vapourLifetime = 0.28f;
        [Range(0f, 1f)] public float maxWingtipAlpha = 0f;
        [Min(0f)] public float maxUpperWingEmission = 35f;
        [Min(0f)] public float maxWingRootEmission = 25f;

        [Header("Engine Contrails")]
        [Min(0f)] public float contrailMinAltitude = 5000f;
        [Min(1000f)] public float contrailFullAltitude = 6500f;
        [Range(5f, 20f)] public float contrailLifetime = 12f;
        [Min(0.1f)] public float contrailMinWidth = 0.65f;
        [Min(0.2f)] public float contrailMaxWidth = 1.65f;
        [Range(0f, 1f)] public float contrailBaseAlpha = 0.30f;
        [Range(0f, 1f)] public float contrailThrottleAlpha = 0.65f;
    }
}
