using JetCombat.Damage;
using UnityEngine;

namespace JetCombat.Weapons
{
    /// <summary>
    /// Pooled countermeasure flare dispenser shared by player and AI aircraft.
    /// </summary>
    public class FlareDispenser : MonoBehaviour
    {
        [SerializeField] private FlareData flareData;
        [SerializeField] private Rigidbody jetRigidbody;
        [SerializeField] private DamageReceiver damageReceiver;

        private FlareProjectile[] pool;
        private int poolCursor;
        private float cooldownTimer;
        private bool alternateSide;

        public FlareData Data => flareData;
        public int FlaresRemaining { get; private set; }
        public int MaxFlares => flareData != null ? flareData.maxFlares : 30;

        private void Awake()
        {
            if (jetRigidbody == null) jetRigidbody = GetComponent<Rigidbody>();
            if (damageReceiver == null) damageReceiver = GetComponent<DamageReceiver>();
            FlaresRemaining = MaxFlares;
            BuildPool();
        }

        private void OnEnable()
        {
            if (damageReceiver != null) damageReceiver.OnPartsReset += ResetFlares;
        }

        private void OnDisable()
        {
            if (damageReceiver != null) damageReceiver.OnPartsReset -= ResetFlares;
        }

        private void Update()
        {
            if (cooldownTimer > 0f) cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);
        }

        private void BuildPool()
        {
            int size = flareData != null ? Mathf.Clamp(flareData.poolSize, 4, 32) : 16;
            pool = new FlareProjectile[size];

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            Material flareMat = new Material(unlit) { name = "Runtime_Flare_URP", color = new Color(1f, 0.92f, 0.55f, 1f) };

            GameObject poolRoot = new GameObject($"{name}_FlarePool");
            for (int i = 0; i < size; i++)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = $"Flare_{i}";
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(poolRoot.transform, false);
                go.transform.localScale = Vector3.one * 0.35f;
                go.GetComponent<MeshRenderer>().sharedMaterial = flareMat;
                go.AddComponent<Rigidbody>().mass = 0.5f;
                go.AddComponent<HeatSource>();
                FlareProjectile fp = go.AddComponent<FlareProjectile>();
                go.SetActive(false);
                pool[i] = fp;
            }
        }

        public bool TryDeployFlare()
        {
            if (FlaresRemaining <= 0 || cooldownTimer > 0f || pool == null) return false;
            if (damageReceiver != null && damageReceiver.IsDestroyed) return false;

            FlaresRemaining--;
            cooldownTimer = flareData != null ? flareData.cooldown : 0.25f;
            alternateSide = !alternateSide;

            float sideSign = alternateSide ? 1f : -1f;
            float ejectSpd = flareData != null ? flareData.ejectSpeed : 24f;
            Vector3 jetVel = jetRigidbody != null ? jetRigidbody.linearVelocity : Vector3.zero;
            Vector3 ejectDir = (-transform.up * 0.7f + transform.right * (0.65f * sideSign) - transform.forward * 0.25f).normalized;
            Vector3 spawnPos = transform.position - transform.up * 0.8f - transform.forward * 2.2f;

            FlareProjectile fp = pool[poolCursor];
            poolCursor = (poolCursor + 1) % pool.Length;
            if (fp != null)
            {
                fp.Launch(spawnPos, jetVel, ejectDir * ejectSpd, flareData);
            }
            return true;
        }

        public void ResetFlares()
        {
            FlaresRemaining = MaxFlares;
            cooldownTimer = 0f;
            if (pool != null)
            {
                for (int i = 0; i < pool.Length; i++)
                {
                    if (pool[i] != null) pool[i].gameObject.SetActive(false);
                }
            }
        }
    }
}
