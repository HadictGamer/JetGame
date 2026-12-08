using UnityEngine;

namespace JetCombat.Weapons
{
    /// <summary>
    /// Tuning parameters for an aircraft's primary Muzzle cannon.
    /// </summary>
    [CreateAssetMenu(fileName = "CannonData", menuName = "Jet Combat/Cannon Data")]
    public class CannonData : ScriptableObject
    {
        [Header("Firing & Ballistics")]
        [Min(60f)] public float roundsPerMinute = 1200f;
        [Min(100f)] public float muzzleSpeed = 1050f;
        [Min(0.01f)] public float bulletMassKg = 0.102f;
        [Min(0.0001f)] public float damageEnergyScale = 0.0012f;
        [Range(0f, 5f)] public float spreadDegrees = 0.65f;
        [Min(100f)] public float maxRange = 1800f;
        [Min(0.2f)] public float bulletLifetime = 2.0f;

        [Header("Ammo & Tracers")]
        [Min(1)] public int maxAmmo = 600;
        [Min(1)] public int tracerInterval = 5;
        [Range(16, 200)] public int poolSize = 40;
    }
}
