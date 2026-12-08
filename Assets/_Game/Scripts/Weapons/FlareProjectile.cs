using UnityEngine;

namespace JetCombat.Weapons
{
    /// <summary>
    /// Pooled countermeasure flare projectile: inherits jet velocity, burns for burnDuration (~5s)
    /// while advertising a bright HeatSource (heatValue ~260) to decoy IR missiles.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(HeatSource))]
    public class FlareProjectile : MonoBehaviour
    {
        private Rigidbody rb;
        private HeatSource heatSource;
        private float burnTimer;

        private void Awake()
        {
            EnsureComponents();
        }

        private void EnsureComponents()
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
            if (heatSource == null) heatSource = GetComponent<HeatSource>();
        }

        public void Launch(Vector3 spawnPos, Vector3 inheritedVelocity, Vector3 ejectVelocity, FlareData data)
        {
            gameObject.SetActive(true);
            EnsureComponents();

            burnTimer = data != null ? data.burnDuration : 5f;
            float heat = data != null ? data.heatValue : 260f;

            transform.position = spawnPos;
            if (rb != null)
            {
                rb.useGravity = true;
                rb.linearDamping = 1.2f;
                rb.position = spawnPos;
                rb.linearVelocity = inheritedVelocity + ejectVelocity;
                rb.angularVelocity = Vector3.zero;
            }

            if (heatSource != null)
            {
                heatSource.Configure(heat, true, rb, null);
            }
        }

        private void Update()
        {
            burnTimer -= Time.deltaTime;
            if (burnTimer <= 0f)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
