using System;
using UnityEngine;

namespace JetCombat.Weapons
{
    public enum HardpointWeaponType
    {
        Empty = 0,
        Gun = 1,
        RocketPod = 2,
        MissilePlaceholder = 3,
        MissileShortRange = 4,
        MissileLongRange = 5,
        Bomb = 6
    }

    [Serializable]
    public struct HardpointSlotConfig
    {
        public string hardpointName;
        public HardpointWeaponType weaponType;
        public GameObject placeholderPrefab;
        public MissileData missileData;
    }

    /// <summary>
    /// ScriptableObject loadout mapping Hardpoint_01..Hardpoint_08 (odd = right, even = left)
    /// to weapon slot types, scale multiplier, and optional placeholder/missile assets.
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponLoadoutData", menuName = "Jet Combat/Weapon Loadout Data")]
    public class WeaponLoadoutData : ScriptableObject
    {
        [Header("Visual Scale")]
        [Range(1f, 4f)] public float projectileScaleMultiplier = 2.5f;

        [Header("Hardpoints (01-08, Odd=Right, Even=Left)")]
        public HardpointSlotConfig[] hardpoints = new HardpointSlotConfig[]
        {
            new HardpointSlotConfig { hardpointName = "Hardpoint_01", weaponType = HardpointWeaponType.MissileShortRange },
            new HardpointSlotConfig { hardpointName = "Hardpoint_02", weaponType = HardpointWeaponType.MissileShortRange },
            new HardpointSlotConfig { hardpointName = "Hardpoint_03", weaponType = HardpointWeaponType.MissileShortRange },
            new HardpointSlotConfig { hardpointName = "Hardpoint_04", weaponType = HardpointWeaponType.MissileShortRange },
            new HardpointSlotConfig { hardpointName = "Hardpoint_05", weaponType = HardpointWeaponType.MissileLongRange },
            new HardpointSlotConfig { hardpointName = "Hardpoint_06", weaponType = HardpointWeaponType.MissileLongRange },
            new HardpointSlotConfig { hardpointName = "Hardpoint_07", weaponType = HardpointWeaponType.Bomb },
            new HardpointSlotConfig { hardpointName = "Hardpoint_08", weaponType = HardpointWeaponType.Bomb }
        };

        public HardpointSlotConfig GetSlot(int index)
        {
            if (hardpoints == null || index < 0 || index >= hardpoints.Length)
            {
                return default;
            }
            return hardpoints[index];
        }
    }
}
