using JetCombat.Damage;
using UnityEngine;

namespace JetCombat.Weapons
{
    /// <summary>
    /// Attached to each Hardpoint_01..Hardpoint_08 transform.
    /// Mounts 1 weapon mesh/projectile on the pylon once in Awake; when fired, that exact
    /// mounted mesh unparents in the same pose and becomes the live projectile.
    /// </summary>
    public class HardpointController : MonoBehaviour
    {
        [SerializeField] private WeaponLoadoutData loadoutData;
        [SerializeField] private GameObject fallbackOrdnancePrefab;
        [SerializeField] private MissileData defaultMissileData;
        [SerializeField, Range(0, 7)] private int hardpointIndex;
        [SerializeField] private bool autoDetectIndexFromName = true;

        private OrdnanceProjectile mountedProjectile;
        private GameObject explosionVisual;
        private Collider[] jetColliders;
        private DamageReceiver damageReceiver;
        private Material runtimeMat;

        private Vector3 mountedLocalPos;
        private Vector3 mountedLocalScale;
        private int remainingOrdnance;

        public WeaponLoadoutData LoadoutData => loadoutData;
        public int HardpointIndex => hardpointIndex;

        public HardpointWeaponType WeaponType =>
            loadoutData != null ? loadoutData.GetSlot(hardpointIndex).weaponType : HardpointWeaponType.Empty;

        public MissileData SlotMissileData
        {
            get
            {
                if (loadoutData != null)
                {
                    var slot = loadoutData.GetSlot(hardpointIndex);
                    if (slot.missileData != null) return slot.missileData;
                }
                return defaultMissileData;
            }
        }

        public bool IsSecondaryWeapon =>
            WeaponType == HardpointWeaponType.MissileShortRange ||
            WeaponType == HardpointWeaponType.MissileLongRange ||
            WeaponType == HardpointWeaponType.MissilePlaceholder ||
            WeaponType == HardpointWeaponType.RocketPod ||
            WeaponType == HardpointWeaponType.Bomb;

        public bool IsHeatSeekingMissile =>
            WeaponType == HardpointWeaponType.MissileShortRange ||
            WeaponType == HardpointWeaponType.MissileLongRange ||
            WeaponType == HardpointWeaponType.MissilePlaceholder;

        public int RemainingOrdnance => remainingOrdnance;
        public bool CanFireSecondary => IsSecondaryWeapon && remainingOrdnance > 0 && mountedProjectile != null;

        private void Awake()
        {
            damageReceiver = GetComponentInParent<DamageReceiver>();
            if (autoDetectIndexFromName)
            {
                hardpointIndex = ParseIndexFromName(name, hardpointIndex);
            }

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            runtimeMat = new Material(lit) { name = "Runtime_Hardpoint_URP", color = new Color(0.24f, 0.26f, 0.29f, 1f) };

            BuildMountedWeapon();
        }

        private void OnEnable()
        {
            if (damageReceiver != null) damageReceiver.OnPartsReset += ResetOrdnance;
        }

        private void OnDisable()
        {
            if (damageReceiver != null) damageReceiver.OnPartsReset -= ResetOrdnance;
        }

        private static int ParseIndexFromName(string objName, int fallback)
        {
            if (string.IsNullOrEmpty(objName) || objName.Length < 2) return fallback;
            string tail = objName.Substring(objName.Length - 2);
            if (int.TryParse(tail, out int num) && num >= 1 && num <= 8) return num - 1;
            return fallback;
        }

        private void BuildMountedWeapon()
        {
            if (loadoutData == null) return;
            HardpointSlotConfig slot = loadoutData.GetSlot(hardpointIndex);
            if (slot.weaponType == HardpointWeaponType.Empty || slot.weaponType == HardpointWeaponType.Gun)
            {
                remainingOrdnance = 0;
                return;
            }

            float scaleMult = Mathf.Clamp(loadoutData.projectileScaleMultiplier, 1f, 4f);
            GameObject prefab = slot.placeholderPrefab != null ? slot.placeholderPrefab : fallbackOrdnancePrefab;

            GameObject weaponGo;
            if (prefab != null)
            {
                weaponGo = Instantiate(prefab);
                weaponGo.name = $"WP_{hardpointIndex + 1:00}_{slot.weaponType}";
            }
            else
            {
                weaponGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                weaponGo.name = $"WP_{hardpointIndex + 1:00}_{slot.weaponType}";
                weaponGo.GetComponent<MeshRenderer>().sharedMaterial = runtimeMat;
            }

            mountedLocalPos = new Vector3(0f, -0.18f * scaleMult * 0.5f, 0f);
            mountedLocalScale = Vector3.one * scaleMult;

            OrdnanceProjectile proj = weaponGo.GetComponent<OrdnanceProjectile>() ?? weaponGo.AddComponent<OrdnanceProjectile>();
            bool hasTrail = slot.weaponType != HardpointWeaponType.Bomb;
            proj.EnsureTrailSystems(hasTrail);

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            Material expMat = new Material(unlit) { name = "Runtime_Explosion_URP", color = new Color(1f, 0.55f, 0.12f, 0.85f) };
            explosionVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            explosionVisual.name = $"{name}_Explosion";
            Destroy(explosionVisual.GetComponent<Collider>());
            explosionVisual.GetComponent<MeshRenderer>().sharedMaterial = expMat;
            explosionVisual.SetActive(false);
            proj.SetExplosionVisual(explosionVisual);

            jetColliders = transform.root != null ? transform.root.GetComponentsInChildren<Collider>(true) : null;
            proj.MountOnPylon(transform, mountedLocalPos, Quaternion.identity, mountedLocalScale);

            mountedProjectile = proj;
            remainingOrdnance = 1;
        }

        public bool TryFireOrdnance(Vector3 inheritedVelocity, HeatSource lockedTarget = null)
        {
            if (!CanFireSecondary) return false;

            remainingOrdnance = 0;
            bool isBomb = WeaponType == HardpointWeaponType.Bomb;
            HeatSource target = IsHeatSeekingMissile ? lockedTarget : null;
            mountedProjectile.Launch(inheritedVelocity, jetColliders, SlotMissileData, target, isBomb);
            return true;
        }

        public void ResetOrdnance()
        {
            if (mountedProjectile == null) return;
            mountedProjectile.MountOnPylon(transform, mountedLocalPos, Quaternion.identity, mountedLocalScale);
            remainingOrdnance = IsSecondaryWeapon ? 1 : 0;
        }
    }
}
