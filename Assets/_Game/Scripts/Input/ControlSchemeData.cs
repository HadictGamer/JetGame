using UnityEngine;

namespace JetCombat.Input
{
    /// <summary>
    /// Tuning parameters for the War Thunder-style mouse-aim control scheme.
    /// </summary>
    [CreateAssetMenu(fileName = "ControlScheme", menuName = "Jet Combat/Control Scheme Data")]
    public class ControlSchemeData : ScriptableObject
    {
        [Header("Mouse Input & Filtering")]
        [Min(0.05f)] public float mouseSensitivity = 1.0f;
        [Min(1f)] public float mouseFilterRate = 18f;
        [Min(1f)] public float aimFilterRate = 14f;
        [Min(0f)] public float deadZoneRadiusPx = 18f;
        [Range(0.5f, 8f)] public float errorDeadZoneDeg = 2.0f;
        public bool invertMouseY;

        [Header("Idle Recenter (Optional)")]
        public bool autoRecenterAim;
        [Min(0f)] public float recenterDelay = 0.6f;
        [Range(0.05f, 3f)] public float recenterSpeed = 0.35f;

        [Header("Bank-to-Turn & Roll Control")]
        [Range(10f, 80f)] public float maxBankAngle = 60f;
        [Range(10f, 70f)] public float bankFullErrorDeg = 35f;
        [Min(0.002f)] public float rollGain = 0.024f;
        [Min(0f)] public float rollDamper = 0.016f;
        [Min(0.5f)] public float rollSlewRate = 3.5f;

        [Header("Pitch, Yaw & Limits")]
        [Min(5f)] public float maxTurnRateDegPerSec = 45f;
        [Min(1f)] public float maxGForce = 9.0f;
        [Min(0.002f)] public float pitchGain = 0.045f;
        [Min(0f)] public float pitchDamper = 0.014f;
        [Min(0.002f)] public float yawGain = 0.025f;
        [Min(0f)] public float yawDamper = 0.010f;
    }
}
