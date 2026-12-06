using UnityEngine;

namespace JetCombat.VFX
{
    /// <summary>
    /// Tuning parameters for Mach 1 sonic boom, vapour cone, and G/AoA-driven wing vapour.
    /// </summary>
    [CreateAssetMenu(fileName = "JetEffectsData", menuName = "Jet Combat/Jet Effects Data")]
    public class JetEffectsData : ScriptableObject
    {
        [Header("Mach 1 Sonic Boom")]
        [Range(0.8f, 0.99f)] public float machResetThreshold = 0.96f;
        [Min(0.1f)] public float coneDuration = 0.85f;
        [Min(0.2f)] public float coneMaxScale = 1.35f;
        [Min(0f)] public float boomShakeIntensity = 0.35f;
        [Min(0.05f)] public float boomShakeDuration = 0.45f;

        [Header("Wingtip & Wing-Root Vapour")]
        [Min(10f)] public float vapourMinSpeed = 85f;
        [Min(20f)] public float vapourFullSpeed = 210f;
        [Range(0f, 30f)] public float vapourMinAoA = 8f;
        [Range(5f, 45f)] public float vapourFullAoA = 20f;
        [Min(1f)] public float vapourMinG = 2.5f;
        [Min(2f)] public float vapourFullG = 7.5f;
        [Range(0f, 1f)] public float maxWingtipAlpha = 0.65f;
        [Min(0f)] public float maxWingRootEmission = 45f;
    }
}
