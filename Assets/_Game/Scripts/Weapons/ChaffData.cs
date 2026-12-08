using UnityEngine;

namespace JetCombat.Weapons
{
    /// <summary>
    /// Tuning parameters for countermeasure chaff clouds.
    /// </summary>
    [CreateAssetMenu(fileName = "ChaffData", menuName = "Jet Combat/Chaff Data")]
    public class ChaffData : ScriptableObject
    {
        [Min(1)] public int maxChaff = 30;
        [Min(0.5f)] public float cloudDuration = 4.0f;
        [Min(10f)] public float radarReflectValue = 280f;
        [Min(1f)] public float ejectSpeed = 20f;
        [Range(4, 32)] public int poolSize = 16;
        [Min(0.05f)] public float cooldown = 0.25f;
    }
}
