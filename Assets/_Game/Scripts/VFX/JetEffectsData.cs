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
        [Range(0.3f, 2f)] public float vapourLifetime = 1.0f;
        [Range(0f, 1f)] public float maxWingtipAlpha = 0.55f;
        [Min(0f)] public float maxUpperWingEmission = 55f;
        [Min(0f)] public float maxWingRootEmission = 45f;
    }
}
