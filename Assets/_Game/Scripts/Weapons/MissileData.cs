using UnityEngine;

namespace JetCombat.Weapons
{
    /// <summary>
    /// Tuning parameters for heat-seeking missiles: seeker cone/range, PN guidance,
    /// motor burn, proximity fuze, explosion falloff, and flare decoy susceptibility.
    /// </summary>
    [CreateAssetMenu(fileName = "MissileData", menuName = "Jet Combat/Missile Data")]
    public class MissileData : ScriptableObject
    {
        [Header("Seeker")]
        [Range(5f, 60f)] public float seekerConeHalfAngleDeg = 25f;
        [Min(200f)] public float seekerMaxRange = 4000f;
        [Min(1f)] public float minLockHeat = 20f;

        [Header("Flight & Guidance")]
        [Min(0f)] public float ejectSpeed = 25f;
        [Min(10f)] public float rocketAcceleration = 110f;
        [Min(0.5f)] public float motorBurnTime = 4.5f;
        [Min(50f)] public float maxSpeed = 620f;
        [Min(5f)] public float maxTurnRateDegPerSec = 32f;
        [Range(1f, 6f)] public float pnNavGain = 3.5f;
        [Min(1f)] public float maxLifetime = 10f;
        [Min(0f)] public float ignoreJetDuration = 0.5f;

        [Header("Warhead & Proximity Fuze")]
        [Min(1f)] public float proximityRadius = 12f;
        [Min(2f)] public float explosionRadius = 28f;
        [Min(10f)] public float explosionEnergy = 320f;

        [Header("Flare Countermeasure")]
        [Range(0f, 1f)] public float flareDecoyBaseChance = 0.65f;
        [Min(0.05f)] public float flareDecoyCheckInterval = 0.15f;

        [Header("Lock Tone Placeholder")]
        [Min(100f)] public float lockToneFreqHz = 880f;
        [Range(0f, 0.5f)] public float lockToneVolume = 0.08f;
    }
}
