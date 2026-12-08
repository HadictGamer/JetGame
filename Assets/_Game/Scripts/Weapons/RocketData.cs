using UnityEngine;

namespace JetCombat.Weapons
{
    /// <summary>
    /// Tuning parameters for unguided rocket pods (salvo size, spread, motor burn, explosion falloff).
    /// </summary>
    [CreateAssetMenu(fileName = "RocketData", menuName = "Jet Combat/Rocket Data")]
    public class RocketData : ScriptableObject
    {
        [Header("Salvo")]
        [Range(4, 8)] public int salvoCount = 6;
        [Min(0.02f)] public float salvoInterval = 0.06f;
        [Range(0f, 8f)] public float spreadAngleDeg = 1.8f;
        [Range(4, 16)] public int poolSizePerPod = 8;

        [Header("Flight")]
        [Min(50f)] public float rocketSpeed = 380f;
        [Min(10f)] public float rocketAcceleration = 90f;
        [Min(0.2f)] public float motorBurnTime = 1.8f;
        [Min(50f)] public float maxSpeed = 650f;
        [Min(1f)] public float maxLifetime = 8f;
        [Min(0f)] public float ignoreJetDuration = 0.4f;

        [Header("Warhead")]
        [Min(2f)] public float explosionRadius = 18f;
        [Min(10f)] public float explosionEnergy = 180f;
    }
}
