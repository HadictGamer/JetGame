using System;
using JetCombat.Diagnostics;
using UnityEngine;

namespace JetCombat.Flight
{
    [Serializable]
    public class GearFoldSettings
    {
        public Transform gearTransform;
        public Vector3 foldAxis = Vector3.right;
        [Range(0f, 180f)] public float foldAngle = 95f;
        public bool invert;
        [Min(0.1f)] public float duration = 3f;

        private Quaternion deployedRotation;
        private float retractProgress; // 0 = deployed, 1 = retracted
        private bool initialized;

        public bool IsExtended => retractProgress <= 0.01f;

        public void Initialize(bool startDeployed)
        {
            if (gearTransform != null)
            {
                deployedRotation = gearTransform.localRotation;
                initialized = true;
            }
            retractProgress = startDeployed ? 0f : 1f;
            Apply(startDeployed);
        }

        public void Update(bool targetDeployed, float deltaTime)
        {
            if (!initialized && gearTransform != null) Initialize(targetDeployed);

            float target = targetDeployed ? 0f : 1f;
            if (!Mathf.Approximately(retractProgress, target))
            {
                float step = deltaTime / Mathf.Max(duration, 0.1f);
                retractProgress = Mathf.MoveTowards(retractProgress, target, step);
                Apply(targetDeployed);
            }
        }

        private void Apply(bool targetDeployed)
        {
            if (gearTransform != null)
            {
                float sign = invert ? -1f : 1f;
                Vector3 axis = foldAxis.sqrMagnitude > 0.0001f ? foldAxis.normalized : Vector3.right;
                float angle = retractProgress * foldAngle * sign;
                gearTransform.localRotation = deployedRotation * Quaternion.AngleAxis(angle, axis);
            }
        }
    }

    /// <summary>
    /// Rotates Gear_Front, Gear_L, and Gear_R around their top pivots over ~3 seconds without scaling.
    /// </summary>
    public class LandingGearController : MonoBehaviour
    {
        [SerializeField] private FlightController flightController;

        [Header("Gear Folding Settings")]
        [SerializeField] private GearFoldSettings gearFront = new GearFoldSettings
        {
            foldAxis = Vector3.right,
            foldAngle = 100f,
            invert = false,
            duration = 3f
        };
        [SerializeField] private GearFoldSettings gearLeft = new GearFoldSettings
        {
            foldAxis = Vector3.forward,
            foldAngle = 95f,
            invert = false,
            duration = 3f
        };
        [SerializeField] private GearFoldSettings gearRight = new GearFoldSettings
        {
            foldAxis = Vector3.forward,
            foldAngle = 95f,
            invert = true,
            duration = 3f
        };

        [Header("Static Root Wheel Colliders (Never Animated)")]
        [SerializeField] private Collider[] staticWheelColliders;

        private bool targetDeployed = true;

        public bool IsFullyExtended =>
            targetDeployed &&
            gearFront.IsExtended &&
            gearLeft.IsExtended &&
            gearRight.IsExtended;

        private void Awake()
        {
            if (flightController == null)
            {
                flightController = GetComponentInParent<FlightController>();
            }
        }

        private void OnEnable()
        {
            if (flightController != null)
            {
                flightController.OnGearChanged += HandleGearChanged;
                targetDeployed = flightController.GearDeployed;
            }

            gearFront.Initialize(targetDeployed);
            gearLeft.Initialize(targetDeployed);
            gearRight.Initialize(targetDeployed);
            UpdateWheelColliders();
        }

        private void OnDisable()
        {
            if (flightController != null)
            {
                flightController.OnGearChanged -= HandleGearChanged;
            }
        }

        private void HandleGearChanged(bool deployed)
        {
            targetDeployed = deployed;
        }

        private void Update()
        {
            long tGear = FrameSpikeLogger.Begin();
            float dt = Time.deltaTime;
            gearFront.Update(targetDeployed, dt);
            gearLeft.Update(targetDeployed, dt);
            gearRight.Update(targetDeployed, dt);
            UpdateWheelColliders();
            FrameSpikeLogger.End(SpikeSystemId.Gear, tGear);
        }

        private void UpdateWheelColliders()
        {
            if (staticWheelColliders == null) return;
            bool active = IsFullyExtended;
            for (int i = 0; i < staticWheelColliders.Length; i++)
            {
                if (staticWheelColliders[i] != null && staticWheelColliders[i].enabled != active)
                {
                    staticWheelColliders[i].enabled = active;
                }
            }
        }
    }
}
