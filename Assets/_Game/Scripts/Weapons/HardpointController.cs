using UnityEngine;

namespace JetCombat.Weapons
{
    /// <summary>
    /// Attached to each Hardpoint_01..Hardpoint_08 transform.
    /// Applies its slot from WeaponLoadoutData, mounts a visible placeholder mesh,
    /// and pre-allocates a small ordnance (missile/bomb) pool once in Awake.
    /// </summary>
    public class HardpointController : MonoBehaviour
    {
        private const int DefaultPoolSize = 4;

        [SerializeField] private WeaponLoadoutData loadoutData;
        [SerializeField] private GameObject ordnancePrefab;
        [SerializeField, Range(0, 7)] private int hardpointIndex;
        [SerializeField] private bool autoDetectIndexFromName = true;
        [SerializeField, Min(1)] private int poolSize = DefaultPoolSize;
        [SerializeField, Min(10f)] private float launchSpeed = 120f;

        private GameObject mountedMesh;
        private GameObject[] ordnancePool;
        private OrdnanceProjectile[] ordnanceProjectiles;
        private Collider[] jetColliders;
        private int poolCursor;
        private int remainingOrdnance;
        private Material runtimeMat;
        private JetCombat.Damage.DamageReceiver damageReceiver;

        public WeaponLoadoutData LoadoutData => loadoutData;
        public int HardpointIndex => hardpointIndex;
        public HardpointWeaponType WeaponType => loadoutData != null ? loadoutData.GetSlot(hardpointIndex).weaponType : HardpointWeaponType.Empty;
        public bool IsSecondaryWeapon => WeaponType == HardpointWeaponType.RocketPod || WeaponType == HardpointWeaponType.MissilePlaceholder;
        public int RemainingOrdnance => remainingOrdnance;
        public bool CanFireSecondary => IsSecondaryWeapon && remainingOrdnance > 0 && ordnancePool != null;

        private void Awake()
        {
            damageReceiver = GetComponentInParent<JetCombat.Damage.DamageReceiver>();
            if (autoDetectIndexFromName)
            {
                hardpointIndex = ParseIndexFromName(name, hardpointIndex);
            }

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            runtimeMat = new Material(lit) { name = "Runtime_Hardpoint_URP", color = new Color(0.24f, 0.26f, 0.29f, 1f) };

            ApplyLoadout();
            BuildOrdnancePool();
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

        public void ApplyLoadout()
        {
            if (mountedMesh != null)
            {
                Destroy(mountedMesh);
                mountedMesh = null;
            }

            if (loadoutData == null) return;
            HardpointSlotConfig slot = loadoutData.GetSlot(hardpointIndex);
            if (slot.weaponType == HardpointWeaponType.Empty) return;

            mountedMesh = CreatePlaceholderMesh(slot);
        }

        private GameObject CreatePlaceholderMesh(in HardpointSlotConfig slot)
        {
            GameObject go;
            if (slot.placeholderPrefab != null)
            {
                go = Instantiate(slot.placeholderPrefab, transform, false);
                go.name = $"WP_{hardpointIndex + 1:00}_{slot.weaponType}";
                Collider[] cols = go.GetComponentsInChildren<Collider>(true);
                for (int c = 0; c < cols.Length; c++) Destroy(cols[c]);
                return go;
            }

            PrimitiveType prim = slot.weaponType == HardpointWeaponType.Gun ? PrimitiveType.Cube : PrimitiveType.Capsule;
            go = GameObject.CreatePrimitive(prim);
            go.name = $"WP_{hardpointIndex + 1:00}_{slot.weaponType}";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);

            if (slot.weaponType == HardpointWeaponType.Gun)
            {
                go.transform.localScale = new Vector3(0.26f, 0.24f, 1.55f);
                go.transform.localPosition = new Vector3(0f, -0.14f, 0f);
            }
            else if (slot.weaponType == HardpointWeaponType.RocketPod)
            {
                go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                go.transform.localScale = new Vector3(0.38f, 0.85f, 0.38f);
                go.transform.localPosition = new Vector3(0f, -0.22f, 0f);
            }
            else
            {
                go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                go.transform.localScale = new Vector3(0.18f, 1.35f, 0.18f);
                go.transform.localPosition = new Vector3(0f, -0.16f, 0f);
            }

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = runtimeMat;
            return go;
        }

        private void BuildOrdnancePool()
        {
            int count = Mathf.Clamp(poolSize, 1, 8);
            ordnancePool = new GameObject[count];
            ordnanceProjectiles = new OrdnanceProjectile[count];
            remainingOrdnance = IsSecondaryWeapon ? count : 0;
            poolCursor = 0;
            if (ordnancePrefab == null) return;

            jetColliders = transform.root != null ? transform.root.GetComponentsInChildren<Collider>(true) : null;
            GameObject poolRoot = new GameObject($"{name}_OrdnancePool");
            for (int i = 0; i < count; i++)
            {
                GameObject item = Instantiate(ordnancePrefab, poolRoot.transform, false);
                item.name = $"{name}_Ordnance_{i}";
                var proj = item.GetComponent<OrdnanceProjectile>();
                if (proj == null) proj = item.AddComponent<OrdnanceProjectile>();
                item.SetActive(false);
                ordnancePool[i] = item;
                ordnanceProjectiles[i] = proj;
            }
        }

        public bool TryFireOrdnance(Vector3 inheritedVelocity, Vector3 forwardDir)
        {
            if (!CanFireSecondary) return false;

            GameObject item = ordnancePool[poolCursor];
            OrdnanceProjectile proj = ordnanceProjectiles[poolCursor];
            poolCursor = (poolCursor + 1) % ordnancePool.Length;
            remainingOrdnance--;

            if (item != null)
            {
                item.transform.SetPositionAndRotation(transform.position + transform.up * -0.25f, transform.rotation);
                if (proj != null)
                {
                    proj.Launch(inheritedVelocity, transform.rotation, jetColliders);
                }
                else
                {
                    item.SetActive(true);
                }
            }

            if (remainingOrdnance <= 0 && mountedMesh != null)
            {
                mountedMesh.SetActive(false);
            }

            return true;
        }

        public void ResetOrdnance()
        {
            if (ordnancePool != null)
            {
                for (int i = 0; i < ordnancePool.Length; i++)
                {
                    if (ordnancePool[i] != null) ordnancePool[i].SetActive(false);
                }
                remainingOrdnance = IsSecondaryWeapon ? ordnancePool.Length : 0;
                poolCursor = 0;
            }
            if (mountedMesh != null) mountedMesh.SetActive(true);
        }
    }
}
