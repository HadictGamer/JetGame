using UnityEngine;

namespace JetCombat.Flight
{
    /// <summary>
    /// Holds all physical, aerodynamic, and control parameters for an aircraft.
    /// </summary>
    [CreateAssetMenu(fileName = "JetData", menuName = "Jet Combat/Jet Data")]
    public class JetData : ScriptableObject
    {
        [Header("Mass & Damping")]
        [Min(100f)] public float mass = 10000f;
        [Min(0f)] public float linearDamping = 0.02f;
        [Min(0f)] public float angularDamping = 2.5f;

        [Header("Thrust & Throttle")]
        [Min(0f)] public float maxThrust = 95000f;
        [Min(1f)] public float afterburnerThrustMultiplier = 1.55f;
        [Min(0.05f)] public float throttleResponseRate = 0.6f;
        [Range(0.5f, 1f)] public float afterburnerThreshold = 0.98f;

        [Header("Lift & Stall")]
        [Min(0.1f)] public float wingArea = 32f;
        [Min(0.1f)] public float airDensity = 1.225f;
        [Tooltip("Lift coefficient per radian (or scaled degree factor) before stall.")]
        [Min(0f)] public float liftCoefficient = 4.2f;
        [Tooltip("Positive AoA offset in degrees for level-flight lift.")]
        public float zeroLiftAoA = 2.5f;
        [Tooltip("Angle of attack (degrees) where the wing stalls.")]
        [Range(10f, 45f)] public float stallAoA = 22f;
        [Tooltip("Multiplier applied to lift when stalled (0 = total loss, 0.3 = partial lift).")]
        [Range(0f, 1f)] public float stallLiftFactor = 0.3f;
        [Tooltip("Nose-down pitch torque applied during a stall.")]
        [Min(0f)] public float stallPitchDownTorque = 45000f;

        [Header("Drag")]
        [Min(0f)] public float baseDragCoefficient = 0.025f;
        [Min(0f)] public float inducedDragFactor = 0.06f;
        [Min(0f)] public float sideSlipDragFactor = 1.2f;
        [Min(0f)] public float airbrakeDragBonus = 0.14f;

        [Header("Flaps & Landing Gear")]
        [Tooltip("Extra effective AoA degrees provided by flaps.")]
        [Min(0f)] public float flapsLiftAoABonus = 6f;
        [Min(0f)] public float flapsDragBonus = 0.045f;
        [Min(0f)] public float gearDragBonus = 0.03f;
        [Min(0.1f)] public float gearTransitionTime = 0.6f;

        [Header("Control Authority")]
        [Min(0f)] public float pitchTorque = 95000f;
        [Min(0f)] public float rollTorque = 135000f;
        [Min(0f)] public float yawTorque = 42000f;
        [Tooltip("Airspeed (m/s) at which full control authority is reached.")]
        [Min(1f)] public float referenceControlSpeed = 120f;
        [Tooltip("Minimum control authority fraction at 0 airspeed.")]
        [Range(0f, 1f)] public float minControlAuthority = 0.12f;
        [Tooltip("Weathervane alignment torque pulling velocity toward aircraft nose.")]
        [Min(0f)] public float weathervaneTorque = 25000f;
    }
}
