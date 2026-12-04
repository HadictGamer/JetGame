using System;
using UnityEngine;

namespace JetCombat.Flight
{
    /// <summary>
    /// Force-based arcade-sim flight controller shared by player and AI aircraft.
    /// Aircraft forward is +Z and up is +Y.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class FlightController : MonoBehaviour
    {
        [SerializeField] private JetData jetData;
        [SerializeField] private bool startWithGearDeployed = true;

        private Rigidbody rb;
        private FlightControlInput currentInput;
        private Vector3 previousVelocity;
        private float throttle;
        private bool gearDeployed;

        public JetData Data => jetData;
        public float Speed { get; private set; }
        public float Altitude { get; private set; }
        public float Throttle => throttle;
        public bool AfterburnerActive { get; private set; }
        public float GForce { get; private set; }
        public float AngleOfAttack { get; private set; }
        public bool IsStalling { get; private set; }
        public bool GearDeployed => gearDeployed;
        public bool FlapsDeployed => currentInput.Flaps;
        public bool AirbrakeActive => currentInput.Airbrake;

        public event Action<bool> OnGearChanged;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            gearDeployed = startWithGearDeployed;
            ApplyRigidbodySettings();
        }

        private void OnValidate()
        {
            if (rb == null)
            {
                rb = GetComponent<Rigidbody>();
            }

            if (rb != null && jetData != null)
            {
                ApplyRigidbodySettings();
            }
        }

        private void ApplyRigidbodySettings()
        {
            if (jetData == null) return;

            rb.mass = jetData.mass;
            rb.linearDamping = jetData.linearDamping;
            rb.angularDamping = jetData.angularDamping;
            rb.useGravity = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        public void SetControlInput(in FlightControlInput input)
        {
            currentInput = input;
        }

        public void ToggleGear()
        {
            SetGear(!gearDeployed);
        }

        public void SetGear(bool deployed)
        {
            if (gearDeployed == deployed) return;
            gearDeployed = deployed;
            OnGearChanged?.Invoke(gearDeployed);
        }

        private void FixedUpdate()
        {
            if (jetData == null) return;

            float dt = Time.fixedDeltaTime;
            Vector3 velocity = rb.linearVelocity;
            Speed = velocity.magnitude;
            Altitude = transform.position.y;

            UpdateThrottle(dt);
            UpdateTelemetry(velocity, dt);

            Vector3 localVelocity = transform.InverseTransformDirection(velocity);
            float forwardSpeed = localVelocity.z;

            ApplyThrust();
            float liftCoefficient = ApplyAerodynamics(velocity, localVelocity, forwardSpeed);
            ApplyControlTorques(forwardSpeed, liftCoefficient);
        }

        private void UpdateThrottle(float dt)
        {
            throttle = Mathf.Clamp01(throttle + currentInput.ThrottleDelta * jetData.throttleResponseRate * dt);
            AfterburnerActive = currentInput.Afterburner ||
                                (throttle >= jetData.afterburnerThreshold && currentInput.ThrottleDelta > 0.05f);
        }

        private void UpdateTelemetry(Vector3 velocity, float dt)
        {
            Vector3 localVel = transform.InverseTransformDirection(velocity);
            float forwardRef = Mathf.Max(Mathf.Abs(localVel.z), 1f);
            AngleOfAttack = Speed > 1f
                ? Mathf.Atan2(-localVel.y, forwardRef) * Mathf.Rad2Deg
                : 0f;

            Vector3 acceleration = dt > 0f ? (velocity - previousVelocity) / dt : Vector3.zero;
            previousVelocity = velocity;

            Vector3 feltAccel = acceleration - Physics.gravity;
            GForce = Vector3.Dot(feltAccel, transform.up) / 9.81f;
        }

        private void ApplyThrust()
        {
            float thrust = throttle * jetData.maxThrust;
            if (AfterburnerActive)
            {
                thrust *= jetData.afterburnerThrustMultiplier;
            }

            rb.AddForce(transform.forward * thrust, ForceMode.Force);
        }

        private float ApplyAerodynamics(Vector3 velocity, Vector3 localVelocity, float forwardSpeed)
        {
            if (Speed < 0.5f)
            {
                IsStalling = false;
                return 0f;
            }

            float dynamicPressure = 0.5f * jetData.airDensity * Speed * Speed;

            float effectiveAoA = AngleOfAttack + jetData.zeroLiftAoA;
            if (currentInput.Flaps)
            {
                effectiveAoA += jetData.flapsLiftAoABonus;
            }

            float absAoA = Mathf.Abs(AngleOfAttack);
            IsStalling = Speed > 15f && absAoA > jetData.stallAoA;

            float aoARad = Mathf.Clamp(effectiveAoA, -45f, 45f) * Mathf.Deg2Rad;
            float liftCoeff = jetData.liftCoefficient * Mathf.Sin(aoARad) * Mathf.Cos(aoARad);

            if (IsStalling)
            {
                float stallBlend = Mathf.InverseLerp(jetData.stallAoA, jetData.stallAoA + 15f, absAoA);
                liftCoeff *= Mathf.Lerp(1f, jetData.stallLiftFactor, stallBlend);
            }

            // Lift acts along aircraft up, scaled by forward airspeed ratio so reversing doesn't generate lift.
            float forwardFactor = Mathf.Clamp01(forwardSpeed / Mathf.Max(Speed, 0.1f));
            float liftMagnitude = dynamicPressure * jetData.wingArea * liftCoeff * forwardFactor;
            rb.AddForce(transform.up * liftMagnitude, ForceMode.Force);

            // Drag: parasitic + induced + systems (airbrake, flaps, gear)
            float dragCoeff = jetData.baseDragCoefficient + jetData.inducedDragFactor * liftCoeff * liftCoeff;
            if (currentInput.Airbrake) dragCoeff += jetData.airbrakeDragBonus;
            if (currentInput.Flaps) dragCoeff += jetData.flapsDragBonus;
            if (gearDeployed) dragCoeff += jetData.gearDragBonus;

            float dragMagnitude = dynamicPressure * jetData.wingArea * dragCoeff;
            rb.AddForce(-velocity.normalized * dragMagnitude, ForceMode.Force);

            // Lateral side-slip damping to keep flight crisp in turns.
            Vector3 sideVelocity = transform.right * localVelocity.x;
            rb.AddForce(-sideVelocity * (jetData.sideSlipDragFactor * Speed * jetData.wingArea * 0.1f), ForceMode.Force);

            return liftCoeff;
        }

        private void ApplyControlTorques(float forwardSpeed, float liftCoeff)
        {
            float speedRatio = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / jetData.referenceControlSpeed);
            float authority = Mathf.Lerp(jetData.minControlAuthority, 1f, speedRatio);

            if (IsStalling)
            {
                authority *= 0.65f;
                rb.AddRelativeTorque(Vector3.right * jetData.stallPitchDownTorque, ForceMode.Force);
            }

            Vector3 torque = new Vector3(
                currentInput.Pitch * jetData.pitchTorque,
                currentInput.Yaw * jetData.yawTorque,
                -currentInput.Roll * jetData.rollTorque
            ) * authority;

            rb.AddRelativeTorque(torque, ForceMode.Force);

            // Weathervane stability: gently aligns aircraft nose toward velocity vector at speed.
            if (Speed > 15f && jetData.weathervaneTorque > 0f)
            {
                Vector3 cross = Vector3.Cross(transform.forward, rb.linearVelocity.normalized);
                rb.AddTorque(cross * (jetData.weathervaneTorque * speedRatio), ForceMode.Force);
            }
        }
    }
}
