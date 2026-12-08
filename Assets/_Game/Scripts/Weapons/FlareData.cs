using UnityEngine;

namespace JetCombat.Weapons
{
    /// <summary>
    /// Tuning parameters for countermeasure flares.
    /// </summary>
    [CreateAssetMenu(fileName = "FlareData", menuName = "Jet Combat/Flare Data")]
    public class FlareData : ScriptableObject
    {
        [Min(1)] public int maxFlares = 30;
        [Min(0.5f)] public float burnDuration = 5.0f;
        [Min(10f)] public float heatValue = 260f;
        [Min(1f)] public float ejectSpeed = 24f;
        [Range(4, 32)] public int poolSize = 16;
        [Min(0.05f)] public float cooldown = 0.25f;
    }
}
