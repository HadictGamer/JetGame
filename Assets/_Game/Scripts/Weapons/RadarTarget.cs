using System.Collections.Generic;
using JetCombat.Damage;
using UnityEngine;

namespace JetCombat.Weapons
{
    /// <summary>
    /// Registers an aircraft or drone as a radar-trackable target with zero per-frame allocations.
    /// </summary>
    public class RadarTarget : MonoBehaviour
    {
        public static readonly List<RadarTarget> ActiveTargets = new List<RadarTarget>(32);

        [SerializeField, Min(0.1f)] private float radarCrossSection = 1.0f;
        [SerializeField] private Rigidbody sourceRigidbody;
        [SerializeField] private DamageReceiver damageReceiver;

        private Vector3 lastPosition;
        private Vector3 fallbackVelocity;

        public float RadarCrossSection => radarCrossSection;
        public DamageReceiver Receiver => damageReceiver;
        public Vector3 WorldPosition => transform.position;
        public Vector3 Velocity => sourceRigidbody != null ? sourceRigidbody.linearVelocity : fallbackVelocity;

        private void Awake()
        {
            if (sourceRigidbody == null) sourceRigidbody = GetComponentInParent<Rigidbody>();
            if (damageReceiver == null) damageReceiver = GetComponentInParent<DamageReceiver>();
            lastPosition = transform.position;
        }

        private void OnEnable()
        {
            lastPosition = transform.position;
            if (!ActiveTargets.Contains(this))
            {
                ActiveTargets.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveTargets.Remove(this);
        }

        private void FixedUpdate()
        {
            if (sourceRigidbody == null)
            {
                float dt = Time.fixedDeltaTime;
                if (dt > 0.0001f)
                {
                    fallbackVelocity = (transform.position - lastPosition) / dt;
                }
                lastPosition = transform.position;
            }
        }
        public void Configure(float rcs, Rigidbody rb = null, DamageReceiver dr = null)
        {
            radarCrossSection = Mathf.Max(0.05f, rcs);
            if (rb != null) sourceRigidbody = rb;
            if (dr != null) damageReceiver = dr;
        }
    }
}
