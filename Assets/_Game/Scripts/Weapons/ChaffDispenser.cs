using JetCombat.Damage;
using UnityEngine;

namespace JetCombat.Weapons
{
    /// <summary>
    /// Pooled countermeasure chaff dispenser shared by player and AI aircraft.
    /// </summary>
    public class ChaffDispenser : MonoBehaviour
    {
        [SerializeField] private ChaffData chaffData;
        [SerializeField] private Rigidbody jetRigidbody;
        [SerializeField] private DamageReceiver damageReceiver;

        private ChaffCloud[] pool;
        private int poolCursor;
        private float cooldownTimer;
        private bool alternateSide;

        public ChaffData Data => chaffData;
        public int ChaffRemaining { get; private set; }
        public int MaxChaff => chaffData != null ? chaffData.maxChaff : 30;

        private void Awake()
        {
            if (jetRigidbody == null) jetRigidbody = GetComponent<Rigidbody>();
            if (damageReceiver == null) damageReceiver = GetComponent<DamageReceiver>();
            ChaffRemaining = MaxChaff;
            BuildPool();
        }

        private void OnEnable()
        {
            if (damageReceiver != null) damageReceiver.OnPartsReset += ResetChaff;
        }

        private void OnDisable()
        {
            if (damageReceiver != null) damageReceiver.OnPartsReset -= ResetChaff;
        }

        private void Update()
        {
            if (cooldownTimer > 0f) cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);
        }

        private void BuildPool()
        {
            int size = chaffData != null ? Mathf.Clamp(chaffData.poolSize, 4, 32) : 16;
            pool = new ChaffCloud[size];

            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            Material chaffMat = new Material(particleShader) { name = "Runtime_Chaff_URP" };
            chaffMat.SetColor("_BaseColor", new Color(0.85f, 0.88f, 0.94f, 0.7f));
            if (chaffMat.HasProperty("_Surface")) chaffMat.SetFloat("_Surface", 1f);

            GameObject poolRoot = new GameObject($"{name}_ChaffPool");
            for (int i = 0; i < size; i++)
            {
                GameObject go = new GameObject($"Chaff_{i}");
                go.transform.SetParent(poolRoot.transform, false);

                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 0.25f;

                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.playOnAwake = false;
                main.loop = true;
                main.startLifetime = 2.2f;
                main.startSpeed = 2.5f;
                main.startSize = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
                main.startColor = new Color(0.86f, 0.90f, 0.96f, 0.55f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emission = ps.emission;
                emission.rateOverTime = 14f;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 1.2f;
                var pr = go.GetComponent<ParticleSystemRenderer>();
                pr.sharedMaterial = chaffMat;

                ChaffCloud cc = go.AddComponent<ChaffCloud>();
                cc.SetParticleSystem(ps);
                go.SetActive(false);
                pool[i] = cc;
            }
        }

        public bool TryDeployChaff()
        {
            if (ChaffRemaining <= 0 || cooldownTimer > 0f || pool == null) return false;
            if (damageReceiver != null && damageReceiver.IsDestroyed) return false;

            ChaffRemaining--;
            cooldownTimer = chaffData != null ? chaffData.cooldown : 0.25f;
            alternateSide = !alternateSide;

            float sideSign = alternateSide ? 1f : -1f;
            float ejectSpd = chaffData != null ? chaffData.ejectSpeed : 20f;
            Vector3 jetVel = jetRigidbody != null ? jetRigidbody.linearVelocity : Vector3.zero;
            Vector3 ejectDir = (-transform.up * 0.4f + transform.right * (0.75f * sideSign) - transform.forward * 0.35f).normalized;
            Vector3 spawnPos = transform.position - transform.up * 0.6f - transform.forward * 2.4f;

            ChaffCloud cc = pool[poolCursor];
            poolCursor = (poolCursor + 1) % pool.Length;
            if (cc != null)
            {
                cc.Launch(spawnPos, jetVel, ejectDir * ejectSpd, chaffData);
            }
            return true;
        }

        public void ResetChaff()
        {
            ChaffRemaining = MaxChaff;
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
