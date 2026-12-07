using UnityEngine;

namespace JetCombat.Damage
{
    /// <summary>
    /// Holds per-stage thresholds, pooled decal settings/materials, and VFX prefabs for component damage.
    /// Empty slots automatically fall back to URP-safe runtime placeholders until polish-stage art is assigned.
    /// </summary>
    [CreateAssetMenu(fileName = "DamageVisuals", menuName = "Jet Combat/Damage Visuals")]
    public class DamageVisuals : ScriptableObject
    {
        [Header("Damage Stage Thresholds")]
        [Range(0.1f, 0.95f)] public float lightThreshold = 0.70f;
        [Range(0.05f, 0.65f)] public float heavyThreshold = 0.35f;

        [Header("Hit-Point Decals (Pooled)")]
        [Range(1, 40)] public int maxDecals = 40;
        [Min(0.05f)] public float baseDecalSize = 0.25f;
        [Min(0.1f)] public float decalMaxSize = 1.10f;
        [Min(10f)] public float decalFadeStartDist = 60f;
        [Min(20f)] public float decalCullDist = 140f;
        public Material bulletDentMaterial;
        public Material scorchMaterial;

        [Header("Stage & Impact VFX Prefabs (Optional)")]
        public GameObject sparksPrefab;
        public GameObject smokeTrailPrefab;
        public GameObject firePrefab;
        public GameObject fuelLeakPrefab;
        public GameObject fallbackDetachedPiecePrefab;
    }
}
