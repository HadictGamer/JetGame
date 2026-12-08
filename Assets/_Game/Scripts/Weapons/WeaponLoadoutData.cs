using System;
using UnityEngine;

namespace JetCombat.Weapons
{
    public enum HardpointWeaponType
    {
        Empty = 0,
        Gun = 1,
        RocketPod = 2,
        MissilePlaceholder = 3
    }

    [Serializable]
    public struct HardpointSlotConfig
    {
        public string hardpointName;
        public HardpointWeaponType weaponType;
        public GameObject placeholderPrefab;
    }

    /// <summary>
    /// ScriptableObject loadout mapping Hardpoint_01..Hardpoint_08 (odd = right, even = left)
    /// to weapon slot types and optional placeholder meshes.
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponLoadoutData", menuName = "Jet Combat/Weapon Loadout Data")]
    public class WeaponLoadoutData : ScriptableObject
    {
        public HardpointSlotConfig[] hardpoints = new HardpointSlotConfig[]
        {
            new HardpointSlotConfig { hardpointName = "Hardpoint_01", weaponType = HardpointWeaponType.MissilePlaceholder },
            new HardpointSlotConfig { hardpointName = "Hardpoint_02", weaponType = HardpointWeaponType.MissilePlaceholder },
            new HardpointSlotConfig { hardpointName = "Hardpoint_03", weaponType = HardpointWeaponType.RocketPod },
            new HardpointSlotConfig { hardpointName = "Hardpoint_04", weaponType = HardpointWeaponType.RocketPod },
            new HardpointSlotConfig { hardpointName = "Hardpoint_05", weaponType = HardpointWeaponType.Gun },
            new HardpointSlotConfig { hardpointName = "Hardpoint_06", weaponType = HardpointWeaponType.Gun },
            new HardpointSlotConfig { hardpointName = "Hardpoint_07", weaponType = HardpointWeaponType.MissilePlaceholder },
            new HardpointSlotConfig { hardpointName = "Hardpoint_08", weaponType = HardpointWeaponType.MissilePlaceholder }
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
