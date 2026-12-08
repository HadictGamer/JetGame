using System.Collections.Generic;
using UnityEngine;

namespace JetCombat.Weapons
{
    /// <summary>
    /// Pooled countermeasure chaff cloud with a particle puff and radar reflectivity that lasts ~4 s.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ChaffCloud : MonoBehaviour
    {
        public static readonly List<ChaffCloud> ActiveClouds = new List<ChaffCloud>(32);

        private Rigidbody rb;
        private ParticleSystem puffParticles;
        private float age;
        private float maxDuration = 4f;
        private float radarReflectValue = 280f;

        public float RadarReflectValue => radarReflectValue;
        public Vector3 WorldPosition => transform.position;
        public Vector3 Velocity => rb != null ? rb.linearVelocity : Vector3.zero;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.useGravity = true;
                rb.linearDamping = 2.8f;
                rb.constraints = RigidbodyConstraints.FreezeRotation;
            }
        }

        private void OnEnable()
        {
            if (!ActiveClouds.Contains(this)) ActiveClouds.Add(this);
        }

        private void OnDisable()
        {
            ActiveClouds.Remove(this);
            if (puffParticles != null) puffParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public void SetParticleSystem(ParticleSystem ps)
        {
            puffParticles = ps;
            if (puffParticles != null) puffParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public void Launch(Vector3 position, Vector3 jetVelocity, Vector3 ejectVelocity, ChaffData data)
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
            age = 0f;
            maxDuration = data != null ? data.cloudDuration : 4f;
            radarReflectValue = data != null ? data.radarReflectValue : 280f;

            transform.position = position;
            gameObject.SetActive(true);

            if (rb != null)
            {
                rb.position = position;
                rb.linearVelocity = jetVelocity * 0.45f + ejectVelocity;
            }

            if (puffParticles != null)
            {
                puffParticles.Play(true);
            }
        }

        private void FixedUpdate()
        {
            age += Time.fixedDeltaTime;
            if (age >= maxDuration)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
