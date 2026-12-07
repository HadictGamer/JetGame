using System;
using JetCombat.Diagnostics;
using UnityEngine;

namespace JetCombat.Flight
{
    [Serializable]
    public class GearFoldSettings
    {
        public Transform gearTransform;
        public WheelCollider wheelCollider;
        public Vector3 foldAxis = Vector3.right;
        [Range(0f, 180f)] public float foldAngle = 95f;
        public bool invert;
        [Min(0.1f)] public float duration = 3f;

        private Vector3 baseLocalPosition;
        private Quaternion deployedRotation;
        private float baseWheelLocalY;
        private float retractProgress; // 0 = deployed, 1 = retracted
        private bool initialized;

        public bool IsExtended => retractProgress <= 0.01f;
        public float DeployProgress => 1f - retractProgress;
        public bool IsWheelGrounded => wheelCollider != null && wheelCollider.enabled && wheelCollider.isGrounded;
        private bool lastGroundedFrictionState = true;
        private bool lastBrakingState;
        private WheelSuspensionSettings baseSuspension;
        private float lastGearCondition = -1f;

        public void Initialize(bool startDeployed, WheelSuspensionSettings suspension)
        {
            if (gearTransform != null)
            {
                baseLocalPosition = gearTransform.localPosition;
                deployedRotation = gearTransform.localRotation;
                initialized = true;
            }

            if (wheelCollider != null)
            {
                baseWheelLocalY = wheelCollider.transform.localPosition.y;
                ApplySuspensionSettings(suspension);
            }

            retractProgress = startDeployed ? 0f : 1f;
            Apply(startDeployed, false, 0f);
        }

        private void ApplySuspensionSettings(WheelSuspensionSettings s)
        {
            baseSuspension = s;
            lastGearCondition = 1f;
            wheelCollider.mass = 40f;
            wheelCollider.radius = s.wheelRadius;
            wheelCollider.wheelDampingRate = 0.01f;
            wheelCollider.suspensionDistance = s.travel;
            wheelCollider.suspensionSpring = new JointSpring
            {
                spring = s.spring,
                damper = s.damper,
                targetPosition = s.sag
            };

            lastGroundedFrictionState = false;
            lastBrakingState = true;
            SetWheelFriction(true, false);

            wheelCollider.motorTorque = 0f;
            wheelCollider.brakeTorque = 0f;
        }

        private void SetWheelFriction(bool grounded, bool braking)
        {
            if (wheelCollider == null || (lastGroundedFrictionState == grounded && lastBrakingState == braking)) return;
            lastGroundedFrictionState = grounded;
            lastBrakingState = braking;

            var fwd = wheelCollider.forwardFriction;
            fwd.stiffness = !grounded ? 0f : (braking ? 0.15f : 0f);
            wheelCollider.forwardFriction = fwd;

            var side = wheelCollider.sidewaysFriction;
            side.stiffness = grounded ? 0.4f : 0f;
            wheelCollider.sidewaysFriction = side;
        }

        public void Update(bool targetDeployed, float deltaTime, Transform jetRoot, float maxSuspDist, bool braking, float brakeTorque, float extraCompression = 0f, float gearCondition = 1f)
        {
            if (!initialized && gearTransform != null)
            {
                baseLocalPosition = gearTransform.localPosition;
                deployedRotation = gearTransform.localRotation;
                initialized = true;
            }

            if (wheelCollider != null && !Mathf.Approximately(lastGearCondition, gearCondition))
            {
                lastGearCondition = gearCondition;
                float springScale = Mathf.Lerp(0.15f, 1f, Mathf.Clamp01(gearCondition));
                wheelCollider.suspensionSpring = new JointSpring
                {
                    spring = baseSuspension.spring * springScale,
                    damper = baseSuspension.damper * springScale,
                    targetPosition = baseSuspension.sag
                };
            }

            float target = targetDeployed ? 0f : 1f;
            if (!Mathf.Approximately(retractProgress, target))
            {
                float step = deltaTime / Mathf.Max(duration, 0.1f);
                retractProgress = Mathf.MoveTowards(retractProgress, target, step);
            }

            Apply(targetDeployed, braking, brakeTorque);
            UpdateSuspensionVisual(targetDeployed, jetRoot, maxSuspDist, extraCompression);
        }

        private void Apply(bool targetDeployed, bool braking, float brakeTorque)
        {
            if (wheelCollider != null)
            {
                wheelCollider.motorTorque = braking ? 0f : 0.0001f;
                wheelCollider.brakeTorque = braking && wheelCollider.isGrounded ? brakeTorque : 0f;
                SetWheelFriction(wheelCollider.isGrounded, braking);
            }

            if (gearTransform != null)
            {
                float sign = invert ? -1f : 1f;
                Vector3 axis = foldAxis.sqrMagnitude > 0.0001f ? foldAxis.normalized : Vector3.right;
                float angle = retractProgress * foldAngle * sign;
                gearTransform.localRotation = deployedRotation * Quaternion.AngleAxis(angle, axis);
            }
        }

        private void UpdateSuspensionVisual(bool targetDeployed, Transform jetRoot, float maxSuspDist, float extraCompression)
        {
            if (gearTransform == null) return;

            float compOffset = 0f;
            if (targetDeployed && IsExtended && wheelCollider != null && wheelCollider.enabled && jetRoot != null)
            {
                wheelCollider.GetWorldPose(out Vector3 wheelWorldPos, out _);
                float currentLocalY = jetRoot.InverseTransformPoint(wheelWorldPos).y;
                float fullExtendY = baseWheelLocalY - maxSuspDist;
                compOffset = Mathf.Clamp((currentLocalY - fullExtendY) + extraCompression, 0f, maxSuspDist);
            }

            gearTransform.localPosition = baseLocalPosition + Vector3.up * compOffset;
        }
    }

    /// <summary>
    /// Rotates Gear_Front, Gear_L, and Gear_R around their top pivots over ~3 seconds and compresses
    /// struts visually from WheelCollider suspension without scaling.
    /// </summary>
    public class LandingGearController : MonoBehaviour
    {
        [SerializeField] private FlightController flightController;
        [SerializeField] private JetCombat.Damage.DamageReceiver damageReceiver;

        [Header("Gear Folding & Suspension")]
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

        private bool targetDeployed = true;
        private float noseDipVisual;

        public bool IsFullyExtended =>
            targetDeployed &&
            gearFront.IsExtended &&
            gearLeft.IsExtended &&
            gearRight.IsExtended;

        public float DeployProgress =>
            (gearFront.DeployProgress + gearLeft.DeployProgress + gearRight.DeployProgress) / 3f;

        public bool AnyWheelGrounded =>
            gearFront.IsWheelGrounded ||
            gearLeft.IsWheelGrounded ||
            gearRight.IsWheelGrounded;

        private void Awake()
        {
            if (flightController == null)
            {
                flightController = GetComponentInParent<FlightController>();
            }
            if (damageReceiver == null)
            {
                damageReceiver = GetComponentInParent<JetCombat.Damage.DamageReceiver>();
            }
        }

        private void OnEnable()
        {
            JetData data = flightController != null ? flightController.Data : null;
            if (flightController != null)
            {
                flightController.OnGearChanged += HandleGearChanged;
                targetDeployed = flightController.GearDeployed;
            }

            WheelSuspensionSettings frontSusp = data != null ? data.frontWheelSuspension : default;
            WheelSuspensionSettings mainSusp = data != null ? data.mainWheelSuspension : default;

            gearFront.Initialize(targetDeployed, frontSusp);
            gearLeft.Initialize(targetDeployed, mainSusp);
            gearRight.Initialize(targetDeployed, mainSusp);

            IgnoreJetSelfCollisions();
        }

        private void IgnoreJetSelfCollisions()
        {
            Collider[] allCols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < allCols.Length; i++)
            {
                Collider col = allCols[i];
                if (col == null || col is WheelCollider) continue;

                if (gearFront.wheelCollider != null) Physics.IgnoreCollision(gearFront.wheelCollider, col, true);
                if (gearLeft.wheelCollider != null) Physics.IgnoreCollision(gearLeft.wheelCollider, col, true);
                if (gearRight.wheelCollider != null) Physics.IgnoreCollision(gearRight.wheelCollider, col, true);
            }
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
            JetData data = flightController != null ? flightController.Data : null;
            float frontDist = data != null ? data.frontWheelSuspension.travel : 0.42f;
            float mainDist = data != null ? data.mainWheelSuspension.travel : 0.42f;
            bool braking = flightController != null && flightController.AirbrakeActive;
            bool applyWheelTorque = braking && data != null && flightController.Speed > 1.5f;
            float brakeTorque = applyWheelTorque ? data.wheelBrakeTorque : 0f;

            float targetNoseDip = (flightController != null && targetDeployed && gearFront.IsExtended && gearFront.IsWheelGrounded)
                ? flightController.BrakeDipRatio
                : 0f;
            float smoothRate = data != null ? data.noseGearCompressionSmoothRate : 6f;
            noseDipVisual = Mathf.MoveTowards(noseDipVisual, targetNoseDip, smoothRate * dt);
            float frontExtraCompress = data != null ? noseDipVisual * data.noseGearBrakeExtraCompress : 0f;

            float condNose = damageReceiver != null ? damageReceiver.GetCondition(JetCombat.Damage.JetPartType.GearNose) : 1f;
            float condLeft = damageReceiver != null ? damageReceiver.GetCondition(JetCombat.Damage.JetPartType.GearLeft) : 1f;
            float condRight = damageReceiver != null ? damageReceiver.GetCondition(JetCombat.Damage.JetPartType.GearRight) : 1f;

            gearFront.Update(targetDeployed, dt, transform, frontDist, applyWheelTorque, brakeTorque, frontExtraCompress, condNose);
            gearLeft.Update(targetDeployed, dt, transform, mainDist, applyWheelTorque, brakeTorque, 0f, condLeft);
            gearRight.Update(targetDeployed, dt, transform, mainDist, applyWheelTorque, brakeTorque, 0f, condRight);
            FrameSpikeLogger.End(SpikeSystemId.Gear, tGear);
        }
    }
}
