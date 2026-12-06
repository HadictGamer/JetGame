using System;
using UnityEngine;

namespace JetCombat.Flight
{
    [Serializable]
    public class ControlSurfaceSettings
    {
        public Transform surface;
        public Vector3 rotationAxis = Vector3.right;
        [Range(0f, 60f)] public float maxAngle = 25f;
        public bool invert;
        [Min(0.5f)] public float smoothingSpeed = 14f;

        private Quaternion baseLocalRotation;
        private float currentNormalized;
        private bool initialized;

        public void Initialize()
        {
            if (surface != null)
            {
                baseLocalRotation = surface.localRotation;
                initialized = true;
            }
        }

        public void UpdateDeflection(float targetNormalized, float deltaTime)
        {
            if (surface == null) return;
            if (!initialized) Initialize();

            currentNormalized = Mathf.Lerp(currentNormalized, targetNormalized, deltaTime * smoothingSpeed);
            float sign = invert ? -1f : 1f;
            float angle = currentNormalized * maxAngle * sign;
            Vector3 axis = rotationAxis.sqrMagnitude > 0.0001f ? rotationAxis.normalized : Vector3.right;
            surface.localRotation = baseLocalRotation * Quaternion.AngleAxis(angle, axis);
        }
    }

    [Serializable]
    public class FowlerFlapSettings
    {
        public Transform flap;
        public Vector3 slideDirectionAxis = Vector3.back;

        [Header("Slide Distance Per Setting (m)")]
        [Min(0f)] public float combatSlideDistance = 0.22f;
        [Min(0f)] public float takeoffSlideDistance = 0.42f;
        [Min(0f)] public float landingSlideDistance = 0.62f;

        [Header("Tilt Angle Per Setting (deg)")]
        [Range(0f, 60f)] public float combatTiltAngle = 10f;
        [Range(0f, 60f)] public float takeoffTiltAngle = 22f;
        [Range(0f, 60f)] public float landingTiltAngle = 38f;

        [Header("Hinge & Smoothing")]
        public Vector3 hingeAxis = Vector3.right;
        public bool invert = true;
        [Min(0.5f)] public float speed = 6f;

        private Vector3 baseLocalPosition;
        private Quaternion baseLocalRotation;
        private float currentSlide;
        private float currentTilt;
        private bool initialized;

        public void Initialize()
        {
            if (flap != null)
            {
                baseLocalPosition = flap.localPosition;
                baseLocalRotation = flap.localRotation;
                initialized = true;
            }
        }

        public void UpdateFlap(FlapSetting setting, bool damaged, float deltaTime)
        {
            if (flap == null) return;
            if (!initialized) Initialize();

            FlapSetting effective = damaged ? FlapSetting.Up : setting;
            float targetSlide = GetSlideDistance(effective);
            float targetTilt = GetTiltAngle(effective);

            // Slide backward first before tilting down; un-tilt before tucking flush on retraction.
            currentSlide = Mathf.Lerp(currentSlide, targetSlide, deltaTime * speed);
            float slideFraction = landingSlideDistance > 0.001f ? Mathf.Clamp01(currentSlide / landingSlideDistance) : 1f;
            float tiltGate = effective == FlapSetting.Up
                ? Mathf.InverseLerp(0.1f, 0.5f, slideFraction)
                : Mathf.InverseLerp(0.15f, 0.65f, slideFraction);

            float gatedTargetTilt = targetTilt * tiltGate;
            currentTilt = Mathf.Lerp(currentTilt, gatedTargetTilt, deltaTime * speed * 1.15f);

            Vector3 slideDir = slideDirectionAxis.sqrMagnitude > 0.0001f ? slideDirectionAxis.normalized : Vector3.back;
            flap.localPosition = baseLocalPosition + slideDir * currentSlide;

            float sign = invert ? -1f : 1f;
            Vector3 axis = hingeAxis.sqrMagnitude > 0.0001f ? hingeAxis.normalized : Vector3.right;
            flap.localRotation = baseLocalRotation * Quaternion.AngleAxis(currentTilt * sign, axis);
        }

        private float GetSlideDistance(FlapSetting setting)
        {
            return setting switch
            {
                FlapSetting.Combat => combatSlideDistance,
                FlapSetting.Takeoff => takeoffSlideDistance,
                FlapSetting.Landing => landingSlideDistance,
                _ => 0f
            };
        }

        private float GetTiltAngle(FlapSetting setting)
        {
            return setting switch
            {
                FlapSetting.Combat => combatTiltAngle,
                FlapSetting.Takeoff => takeoffTiltAngle,
                FlapSetting.Landing => landingTiltAngle,
                _ => 0f
            };
        }
    }

    /// <summary>
    /// Animates aircraft control surfaces around their hinge lines using the exact deflection values from FlightController.
    /// </summary>
    public class ControlSurfaceAnimator : MonoBehaviour
    {
        [SerializeField] private FlightController flightController;

        [Header("Elevators (Pitch)")]
        [SerializeField] private ControlSurfaceSettings elevatorLeft = new ControlSurfaceSettings
        {
            rotationAxis = Vector3.right,
            maxAngle = 25f,
            invert = true,
            smoothingSpeed = 14f
        };
        [SerializeField] private ControlSurfaceSettings elevatorRight = new ControlSurfaceSettings
        {
            rotationAxis = Vector3.right,
            maxAngle = 25f,
            invert = true,
            smoothingSpeed = 14f
        };

        [Header("Ailerons (Roll)")]
        [SerializeField] private ControlSurfaceSettings aileronLeft = new ControlSurfaceSettings
        {
            rotationAxis = Vector3.right,
            maxAngle = 22f,
            invert = true,
            smoothingSpeed = 16f
        };
        [SerializeField] private ControlSurfaceSettings aileronRight = new ControlSurfaceSettings
        {
            rotationAxis = Vector3.right,
            maxAngle = 22f,
            invert = false,
            smoothingSpeed = 16f
        };

        [Header("Rudder (Yaw)")]
        [SerializeField] private ControlSurfaceSettings rudder = new ControlSurfaceSettings
        {
            rotationAxis = Vector3.up,
            maxAngle = 24f,
            invert = true,
            smoothingSpeed = 14f
        };

        [Header("Fowler Flaps")]
        [SerializeField] private FowlerFlapSettings flapLeft = new FowlerFlapSettings();
        [SerializeField] private FowlerFlapSettings flapRight = new FowlerFlapSettings();

        private void Awake()
        {
            if (flightController == null)
            {
                flightController = GetComponentInParent<FlightController>();
            }

            elevatorLeft.Initialize();
            elevatorRight.Initialize();
            aileronLeft.Initialize();
            aileronRight.Initialize();
            rudder.Initialize();
            flapLeft.Initialize();
            flapRight.Initialize();
        }

        private void Update()
        {
            if (flightController == null) return;

            float dt = Time.deltaTime;
            elevatorLeft.UpdateDeflection(flightController.ElevatorDeflection, dt);
            elevatorRight.UpdateDeflection(flightController.ElevatorDeflection, dt);
            aileronLeft.UpdateDeflection(flightController.AileronDeflection, dt);
            aileronRight.UpdateDeflection(flightController.AileronDeflection, dt);
            rudder.UpdateDeflection(flightController.RudderDeflection, dt);
            flapLeft.UpdateFlap(flightController.CurrentFlapSetting, flightController.FlapsDamaged, dt);
            flapRight.UpdateFlap(flightController.CurrentFlapSetting, flightController.FlapsDamaged, dt);
        }
    }
}
