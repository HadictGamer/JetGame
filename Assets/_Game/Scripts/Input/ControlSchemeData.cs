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
        [Min(0.05f)] public float mouseSensitivity = 0.75f;
        [Min(1f)] public float mouseFilterRate = 14f;
        [Min(1f)] public float aimFilterRate = 12f;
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
        [Min(0.002f)] public float rollGain = 0.018f;
        [Min(0f)] public float rollDamper = 0.024f;
        [Min(0.5f)] public float rollSlewRate = 2.5f;

        [Header("Pitch, Yaw & Limits")]
        [Min(5f)] public float maxTurnRateDegPerSec = 40f;
        [Min(1f)] public float maxGForce = 9.0f;
        [Min(0.002f)] public float pitchGain = 0.028f;
        [Min(0f)] public float pitchDamper = 0.018f;
        [Min(0.002f)] public float yawGain = 0.018f;
        [Min(0f)] public float yawDamper = 0.012f;
    }
}
