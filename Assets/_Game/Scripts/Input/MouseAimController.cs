using UnityEngine;

namespace JetCombat.Input
{
    /// <summary>
    /// Computes normalized pitch, roll, and yaw commands to steer a target aircraft toward a screen-space aim point.
    /// </summary>
    public class MouseAimController : MonoBehaviour
    {
        [Header("Steering Sensitivity")]
        [SerializeField, Min(1f)] private float pitchGain = 0.08f;
        [SerializeField, Min(1f)] private float yawGain = 0.04f;
        [SerializeField, Min(0.1f)] private float bankGain = 0.05f;
        [SerializeField, Range(0f, 85f)] private float maxBankAngle = 70f;
        [SerializeField, Min(0.1f)] private float rollLevelGain = 0.025f;

        public Vector2 AimScreenPosition { get; private set; }

        public void ComputeSteering(
            Transform aircraft,
            Vector2 pointerScreenPos,
            UnityEngine.Camera cam,
            out float pitch,
            out float roll,
            out float yaw)
        {
            AimScreenPosition = new Vector2(
                Mathf.Clamp(pointerScreenPos.x, 0f, Screen.width),
                Mathf.Clamp(pointerScreenPos.y, 0f, Screen.height));

            if (aircraft == null || cam == null)
            {
                pitch = 0f;
                roll = 0f;
                yaw = 0f;
                return;
            }

            Ray aimRay = cam.ScreenPointToRay(AimScreenPosition);
            Vector3 localTarget = aircraft.InverseTransformDirection(aimRay.direction);

            float forwardRef = Mathf.Max(localTarget.z, 0.05f);
            float yawErrorDeg = Mathf.Atan2(localTarget.x, forwardRef) * Mathf.Rad2Deg;
            float pitchErrorDeg = Mathf.Atan2(-localTarget.y, forwardRef) * Mathf.Rad2Deg;

            pitch = Mathf.Clamp(pitchErrorDeg * pitchGain, -1f, 1f);
            yaw = Mathf.Clamp(yawErrorDeg * yawGain, -1f, 1f);

            // Bank wings toward the horizontal turn error; level wings when aligned.
            float desiredBank = Mathf.Clamp(yawErrorDeg * 1.8f, -maxBankAngle, maxBankAngle);
            float currentBank = Vector3.SignedAngle(aircraft.up, Vector3.up, aircraft.forward);
            float bankError = desiredBank - currentBank;

            float rollFromTurn = bankError * bankGain;
            float rollLevel = -currentBank * rollLevelGain * (1f - Mathf.Clamp01(Mathf.Abs(yawErrorDeg) / 15f));
            roll = Mathf.Clamp(rollFromTurn + rollLevel, -1f, 1f);
        }
    }
}
