using System;
using UnityEngine;

namespace JetCombat.Damage
{
    public enum JetPartType
    {
        Fuselage = 0,
        Engine = 1,
        WingLeft = 2,
        WingRight = 3,
        Tail = 4,
        GearNose = 5,
        GearLeft = 6,
        GearRight = 7,
        Count = 8
    }

    public enum JetDestructionCause
    {
        None = 0,
        StructuralFailure = 1,
        Fire = 2,
        Crash = 3,
        PilotLost = 4
    }

    [Serializable]
    public struct PartDamageConfig
    {
        public JetPartType part;
        [Min(0f)] public float armour;
        [Min(1f)] public float maxEnergyCapacity;
        [Min(0f)] public float splashRadius;
    }

    /// <summary>
    /// Holds per-component armour, energy capacity, splash radius, and destruction consequence thresholds.
    /// </summary>
    [CreateAssetMenu(fileName = "JetDamageData", menuName = "Jet Combat/Jet Damage Data")]
    public class JetDamageData : ScriptableObject
    {
        [Header("Per-Component Armour & Energy Capacity")]
        public PartDamageConfig fuselage = new PartDamageConfig { part = JetPartType.Fuselage, armour = 18f, maxEnergyCapacity = 160f, splashRadius = 2.2f };
        public PartDamageConfig engine = new PartDamageConfig { part = JetPartType.Engine, armour = 12f, maxEnergyCapacity = 120f, splashRadius = 1.8f };
        public PartDamageConfig wingLeft = new PartDamageConfig { part = JetPartType.WingLeft, armour = 8f, maxEnergyCapacity = 110f, splashRadius = 2.0f };
        public PartDamageConfig wingRight = new PartDamageConfig { part = JetPartType.WingRight, armour = 8f, maxEnergyCapacity = 110f, splashRadius = 2.0f };
        public PartDamageConfig tail = new PartDamageConfig { part = JetPartType.Tail, armour = 8f, maxEnergyCapacity = 90f, splashRadius = 1.8f };
        public PartDamageConfig gearNose = new PartDamageConfig { part = JetPartType.GearNose, armour = 5f, maxEnergyCapacity = 70f, splashRadius = 1.2f };
        public PartDamageConfig gearLeft = new PartDamageConfig { part = JetPartType.GearLeft, armour = 5f, maxEnergyCapacity = 70f, splashRadius = 1.2f };
        public PartDamageConfig gearRight = new PartDamageConfig { part = JetPartType.GearRight, armour = 5f, maxEnergyCapacity = 70f, splashRadius = 1.2f };

        [Header("Consequence Thresholds")]
        [Range(0f, 0.3f)] public float structuralFailureCondition = 0.05f;
        [Range(0f, 0.4f)] public float fireCondition = 0.1f;

        [Header("Collision & Landing")]
        [Min(0.5f)] public float minDamageImpactSpeed = 3.0f;
        [Min(0.5f)] public float safeLandingSinkSpeed = 4.0f;
        [Range(1f, 45f)] public float safeLandingMaxAngleDeg = 12.0f;
        [Min(10f)] public float extremeSinkSpeed = 25.0f;
        [Min(20f)] public float extremeImpactSpeed = 60.0f;
        [Range(0.05f, 1f)] public float hardLandingWingDamageScale = 0.25f;
        [Min(0.000001f)] public float impactEnergyScale = 0.000018f;
        [Min(50f)] public float extremeImpactEnergy = 650f;
        [Min(1f)] public float bellySideWingMultiplier = 1.35f;
        [Min(1f)] public float noseEngineMultiplier = 1.4f;
        [Min(0.01f)] public float wingScrapeEnergyScale = 0.25f;
        [Min(0f)] public float damagedWingDragBonus = 0.06f;

        [Header("Debug")]
        [Min(1f)] public float debugTestEnergy = 45f;

        public PartDamageConfig GetConfig(JetPartType part)
        {
            return part switch
            {
                JetPartType.Engine => engine,
                JetPartType.WingLeft => wingLeft,
                JetPartType.WingRight => wingRight,
                JetPartType.Tail => tail,
                JetPartType.GearNose => gearNose,
                JetPartType.GearLeft => gearLeft,
                JetPartType.GearRight => gearRight,
                _ => fuselage
            };
        }
    }
}
