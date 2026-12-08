using JetCombat.Damage;
using UnityEngine;

namespace JetCombat.Weapons
{
    /// <summary>
    /// Pooled missile/rocket projectile: inherits jet velocity, applies forward rocket thrust
    /// with gravity off, ignores parent jet colliders for the first second, and applies damage on hit.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class OrdnanceProjectile : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float ejectSpeed = 25f;
        [SerializeField, Min(10f)] private float rocketAcceleration = 95f;
        [SerializeField, Min(1f)] private float maxLifetime = 6f;
        [SerializeField, Min(10f)] private float impactEnergy = 240f;
        [SerializeField, Min(0f)] private float ignoreJetDuration = 0.5f;

        private Rigidbody rb;
        private Collider ownCollider;
        private Collider[] ignoredJetColliders;
        private float age;
        private bool jetCollisionsRestored;

        private void Awake()
        {
            EnsureComponents();
        }

        private void EnsureComponents()
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
            if (ownCollider == null) ownCollider = GetComponentInChildren<Collider>(true);
        }

        public void Launch(Vector3 inheritedVelocity, Quaternion spawnRotation, Collider[] jetColliders)
        {
            gameObject.SetActive(true);
            EnsureComponents();

            transform.rotation = spawnRotation;
            Vector3 dir = transform.forward;

            ignoredJetColliders = jetColliders;
            age = 0f;
            jetCollisionsRestored = false;
            SetJetCollisionIgnored(true);

            if (rb != null)
            {
                rb.useGravity = false;
                rb.linearDamping = 0.02f;
                rb.constraints = RigidbodyConstraints.FreezeRotation;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.position = transform.position;
                rb.rotation = spawnRotation;
                rb.linearVelocity = inheritedVelocity + dir * ejectSpeed;
                rb.angularVelocity = Vector3.zero;
            }
        }

        private void FixedUpdate()
        {
            age += Time.fixedDeltaTime;
            if (!jetCollisionsRestored && age >= ignoreJetDuration)
            {
                jetCollisionsRestored = true;
                SetJetCollisionIgnored(false);
            }

            if (age >= maxLifetime)
            {
                gameObject.SetActive(false);
                return;
            }

            if (rb != null)
            {
                rb.AddForce(transform.forward * rocketAcceleration, ForceMode.Acceleration);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (age < ignoreJetDuration && ignoredJetColliders != null)
            {
                for (int i = 0; i < ignoredJetColliders.Length; i++)
                {
                    if (collision.collider == ignoredJetColliders[i]) return;
                }
            }

            var target = collision.collider.GetComponentInParent<GroundTarget>();
            if (target != null)
            {
                target.ApplyDamage(impactEnergy);
            }
            else
            {
                var hb = collision.collider.GetComponent<JetPartHitbox>();
                if (hb != null && hb.Receiver != null)
                {
                    Vector3 pt = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
                    hb.Receiver.ApplyHitDamage(hb.PartType, pt, impactEnergy);
                }
            }

            gameObject.SetActive(false);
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
