using System.Collections.Generic;
using JetCombat.Damage;
using UnityEngine;

namespace JetCombat.Weapons
{
    /// <summary>
    /// Pooled missile/rocket/bomb projectile: sits mounted on the hardpoint, unparents in the exact same pose
    /// when launched, renders a pooled fire-to-smoke ParticleSystem trail (missiles/rockets only), and explodes on hit.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class OrdnanceProjectile : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float ejectSpeed = 25f;
        [SerializeField, Min(10f)] private float rocketAcceleration = 110f;
        [SerializeField, Min(1f)] private float maxLifetime = 10f;
        [SerializeField, Min(10f)] private float impactEnergy = 320f;
        [SerializeField, Min(0f)] private float ignoreJetDuration = 0.5f;

        private Rigidbody rb;
        private Collider ownCollider;
        private Collider[] ignoredJetColliders;
        private MissileData missileData;
        private HeatSource currentTarget;
        private GameObject explosionVisual;
        private ParticleSystem fireTrail;
        private ParticleSystem smokeTrail;

        private readonly Collider[] overlapHits = new Collider[24];
        private readonly List<DamageReceiver> hitReceivers = new List<DamageReceiver>(8);

        private float age;
        private float flareCheckTimer;
        private float explosionTimer;
        private bool jetCollisionsRestored;
        private bool exploded;
        private bool launched;
        private bool isBomb;
        private bool switchedToCoastSmoke;

        private void Awake()
        {
            EnsureComponents();
        }

        private void EnsureComponents()
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
            if (ownCollider == null) ownCollider = GetComponentInChildren<Collider>(true);
        }

        public void SetExplosionVisual(GameObject visual)
        {
            explosionVisual = visual;
            if (explosionVisual != null) explosionVisual.SetActive(false);
        }

        public void EnsureTrailSystems(bool createTrails)
        {
            if (!createTrails || fireTrail != null) return;

            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            Material addMat = new Material(particleShader) { name = "Runtime_MissileFire_URP" };
            addMat.SetColor("_BaseColor", Color.white);
            if (addMat.HasProperty("_Surface")) addMat.SetFloat("_Surface", 1f);
            if (addMat.HasProperty("_Blend")) addMat.SetFloat("_Blend", 2f);

            Material alphaMat = new Material(particleShader) { name = "Runtime_MissileSmoke_URP" };
            alphaMat.SetColor("_BaseColor", Color.white);
            if (alphaMat.HasProperty("_Surface")) alphaMat.SetFloat("_Surface", 1f);

            fireTrail = BuildTrailEmitter("MotorFireTrail", new Color(1f, 0.55f, 0.1f, 0.95f), 0.38f, 0.25f, 45f, addMat);
            smokeTrail = BuildTrailEmitter("MotorSmokeTrail", new Color(0.22f, 0.22f, 0.24f, 0.65f), 0.75f, 1.4f, 28f, alphaMat);
        }

        private ParticleSystem BuildTrailEmitter(string goName, Color startCol, float startSize, float lifetime, float rate, Material mat)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.9f);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = lifetime;
            main.startSpeed = 4f;
            main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.7f, startSize * 1.25f);
            main.startColor = startCol;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = rate;

            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = mat;
            return ps;
        }

        public void MountOnPylon(Transform pylon, Vector3 localPos, Quaternion localRot, Vector3 localScale)
        {
            EnsureComponents();
            launched = false;
            exploded = false;
            currentTarget = null;
            if (explosionVisual != null) explosionVisual.SetActive(false);
            if (fireTrail != null) fireTrail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (smokeTrail != null) smokeTrail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            transform.SetParent(pylon, false);
            transform.localPosition = localPos;
            transform.localRotation = localRot;
            transform.localScale = localScale;

            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }
            if (ownCollider != null) ownCollider.enabled = false;
            gameObject.SetActive(true);
        }

        public void Launch(Vector3 inheritedVelocity, Collider[] jetColliders, MissileData data, HeatSource initialTarget, bool isBombWeapon)
        {
            EnsureComponents();
            missileData = data;
            currentTarget = initialTarget;
            isBomb = isBombWeapon;
            launched = true;
            exploded = false;
            switchedToCoastSmoke = false;
            explosionTimer = 0f;
            if (explosionVisual != null) explosionVisual.SetActive(false);

            // Detach exact mounted mesh in the exact same world pose
            transform.SetParent(null, true);
            Vector3 dir = transform.forward;
            Quaternion spawnRot = transform.rotation;

            ignoredJetColliders = jetColliders;
            age = 0f;
            flareCheckTimer = 0f;
            jetCollisionsRestored = false;
            SetJetCollisionIgnored(true);
            if (ownCollider != null) ownCollider.enabled = true;

            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = isBomb;
                rb.linearDamping = isBomb ? 0.01f : 0.02f;
                rb.constraints = isBomb ? RigidbodyConstraints.None : RigidbodyConstraints.FreezeRotation;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.position = transform.position;
                rb.rotation = spawnRot;
                float initEject = isBomb ? 2f : (missileData != null ? missileData.ejectSpeed : ejectSpeed);
                rb.linearVelocity = inheritedVelocity + dir * initEject + (isBomb ? Vector3.down * 4f : Vector3.zero);
                rb.angularVelocity = Vector3.zero;
            }

            if (!isBomb)
            {
                if (fireTrail != null) fireTrail.Play(true);
                if (smokeTrail != null) smokeTrail.Play(true);
            }
        }

        private void FixedUpdate()
        {
            if (!launched) return;

            if (exploded)
            {
                explosionTimer -= Time.fixedDeltaTime;
                if (explosionTimer <= 0f)
                {
                    if (explosionVisual != null) explosionVisual.SetActive(false);
                    gameObject.SetActive(false);
                }
                return;
            }

            float dt = Time.fixedDeltaTime;
            age += dt;

            float ignoreDur = missileData != null ? missileData.ignoreJetDuration : ignoreJetDuration;
            if (!jetCollisionsRestored && age >= ignoreDur)
            {
                jetCollisionsRestored = true;
                SetJetCollisionIgnored(false);
            }

            float lifeLimit = isBomb ? 20f : (missileData != null ? missileData.maxLifetime : maxLifetime);
            if (age >= lifeLimit)
            {
                StopTrails();
                gameObject.SetActive(false);
                return;
            }

            if (isBomb) return;

            float burnTime = missileData != null ? missileData.motorBurnTime : 4.5f;
            float accel = missileData != null ? missileData.rocketAcceleration : rocketAcceleration;
            float maxSpd = missileData != null ? missileData.maxSpeed : 620f;

            if (age <= burnTime)
            {
                if (rb != null && rb.linearVelocity.magnitude < maxSpd)
                {
                    rb.AddForce(transform.forward * accel, ForceMode.Acceleration);
                }
            }
            else if (!switchedToCoastSmoke)
            {
                switchedToCoastSmoke = true;
                if (fireTrail != null) fireTrail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            UpdateGuidanceAndFuze(dt, ignoreDur);
        }

        private void UpdateGuidanceAndFuze(float dt, float ignoreDur)
        {
            if (missileData == null) return;

            if (currentTarget != null)
            {
                if (!currentTarget.gameObject.activeInHierarchy || currentTarget.HeatValue < missileData.minLockHeat)
                {
                    currentTarget = null;
                }
                else
                {
                    Vector3 toT = currentTarget.WorldPosition - transform.position;
                    float dist = toT.magnitude;
                    float angle = Vector3.Angle(transform.forward, toT);
                    if (dist > missileData.seekerMaxRange || angle > missileData.seekerConeHalfAngleDeg)
                    {
                        currentTarget = null;
                    }
                }
            }

            flareCheckTimer -= dt;
            if (flareCheckTimer <= 0f)
            {
                flareCheckTimer = missileData.flareDecoyCheckInterval;
                CheckFlareDecoy();
            }

            if (age >= ignoreDur && currentTarget != null && !currentTarget.IsFlare)
            {
                float distToTarget = Vector3.Distance(transform.position, currentTarget.WorldPosition);
                if (distToTarget <= missileData.proximityRadius)
                {
                    Explode();
                    return;
                }
            }

            if (currentTarget != null && rb != null)
            {
                Vector3 r = currentTarget.WorldPosition - transform.position;
                float rSq = r.sqrMagnitude;
                if (rSq > 1f)
                {
                    Vector3 relVel = currentTarget.Velocity - rb.linearVelocity;
                    Vector3 losRate = Vector3.Cross(r, relVel) / rSq;
                    float speed = Mathf.Max(rb.linearVelocity.magnitude, 25f);
                    Vector3 accelCmd = missileData.pnNavGain * speed * Vector3.Cross(losRate, transform.forward);
                    Vector3 desiredDir = (transform.forward * speed + accelCmd * dt + r.normalized * (speed * 0.25f * dt)).normalized;

                    float maxStepRad = missileData.maxTurnRateDegPerSec * Mathf.Deg2Rad * dt;
                    Vector3 newDir = Vector3.RotateTowards(transform.forward, desiredDir, maxStepRad, 0f);
                    Quaternion newRot = Quaternion.LookRotation(newDir);
                    transform.rotation = newRot;
                    rb.rotation = newRot;
                    rb.linearVelocity = newDir * speed;
                }
            }
        }

        private void CheckFlareDecoy()
        {
            var sources = HeatSource.ActiveSources;
            float currentHeat = currentTarget != null ? currentTarget.HeatValue : missileData.minLockHeat;
            float coneDeg = missileData.seekerConeHalfAngleDeg;

            for (int i = 0; i < sources.Count; i++)
            {
                HeatSource src = sources[i];
                if (src == null || !src.IsFlare || !src.gameObject.activeInHierarchy) continue;
                if (src.HeatValue <= currentHeat) continue;

                Vector3 toFlare = src.WorldPosition - transform.position;
                float dist = toFlare.magnitude;
                if (dist > missileData.seekerMaxRange || dist < 1f) continue;

                float angle = Vector3.Angle(transform.forward, toFlare);
                if (angle > coneDeg) continue;

                float angleFactor = 1f - (angle / Mathf.Max(coneDeg, 1f)) * 0.6f;
                float distFactor = Mathf.Clamp01(1f - dist / 1500f);
                float chance = Mathf.Clamp01(missileData.flareDecoyBaseChance * angleFactor * (0.4f + 0.6f * distFactor));
                if (Random.value <= chance)
                {
                    currentTarget = src;
                    return;
                }
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!launched || exploded) return;
            float ignoreDur = missileData != null ? missileData.ignoreJetDuration : ignoreJetDuration;
            if (age < ignoreDur && ignoredJetColliders != null)
            {
                for (int i = 0; i < ignoredJetColliders.Length; i++)
                {
                    if (collision.collider == ignoredJetColliders[i]) return;
                }
            }

            Explode();
        }

        private void Explode()
        {
            if (exploded) return;
            exploded = true;
            StopTrails();

            float radius = missileData != null ? missileData.explosionRadius : (isBomb ? 35f : 28f);
            float energy = missileData != null ? missileData.explosionEnergy : (isBomb ? 450f : impactEnergy);

            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, radius, overlapHits, ~0, QueryTriggerInteraction.Ignore);
            hitReceivers.Clear();

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = overlapHits[i];
                if (col == null || col == ownCollider) continue;

                var target = col.GetComponentInParent<GroundTarget>();
                if (target != null)
                {
                    float dist = Vector3.Distance(transform.position, col.ClosestPoint(transform.position));
                    float falloff = Mathf.Clamp01(1f - dist / Mathf.Max(radius, 0.1f));
                    target.ApplyDamage(energy * falloff);
                    continue;
                }

                var hb = col.GetComponent<JetPartHitbox>();
                if (hb != null && hb.Receiver != null && !hitReceivers.Contains(hb.Receiver))
                {
                    hitReceivers.Add(hb.Receiver);
                    Vector3 pt = col.ClosestPoint(transform.position);
                    float dist = Vector3.Distance(transform.position, pt);
                    float falloff = Mathf.Clamp01(1f - dist / Mathf.Max(radius, 0.1f));
                    hb.Receiver.ApplyHitDamage(hb.PartType, pt, energy * falloff, radius * 0.6f);
                }
            }

            if (rb != null)
            {
                rb.isKinematic = true;
                rb.linearVelocity = Vector3.zero;
            }
            if (ownCollider != null) ownCollider.enabled = false;

            if (explosionVisual != null)
            {
                explosionVisual.transform.position = transform.position;
                explosionVisual.transform.localScale = Vector3.one * (radius * 0.45f);
                explosionVisual.SetActive(true);
                explosionTimer = 0.35f;
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void StopTrails()
        {
            if (fireTrail != null) fireTrail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (smokeTrail != null) smokeTrail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void SetJetCollisionIgnored(bool ignore)
        {
            if (ownCollider == null || ignoredJetColliders == null) return;
            for (int i = 0; i < ignoredJetColliders.Length; i++)
            {
                if (ignoredJetColliders[i] != null && ignoredJetColliders[i] != ownCollider)
                {
                    Physics.IgnoreCollision(ownCollider, ignoredJetColliders[i], ignore);
                }
            }
        }
    }
}
