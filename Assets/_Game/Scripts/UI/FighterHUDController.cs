using JetCombat.Camera;
using JetCombat.Flight;
using JetCombat.Input;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JetCombat.UI
{
    /// <summary>
    /// Updates numeric airspeed, altitude, throttle, G-meter, system status, and mouse-aim reticle for the bound local jet.
    /// </summary>
    public class FighterHUDController : MonoBehaviour
    {
        [Header("HUD Modules")]
        [SerializeField] private HeadingTapeUI headingTapeUI;
        [SerializeField] private PitchLadderUI pitchLadderUI;
        [SerializeField] private FlightPathMarkerUI flightPathMarkerUI;
        [SerializeField] private FlightWarningsUI flightWarningsUI;

        [Header("Readouts")]
        [SerializeField] private TMP_Text airspeedText;
        [SerializeField] private TMP_Text altitudeText;
        [SerializeField] private TMP_Text throttleText;
        [SerializeField] private Image throttleFill;
        [SerializeField] private TMP_Text gMeterText;
        [SerializeField] private TMP_Text statusText;

        [Header("Mouse-Aim Reticle")]
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private RectTransform mouseAimReticle;

        private FlightController flightController;
        private PlayerJetInput playerInput;
        private JetCameraController cameraController;
        private float peakG = 1f;
        private float peakPitchRate;
        private float peakTurnRate;
        private string flapRefusalText = string.Empty;
        private float flapRefusalTimer;

        public void Bind(
            FlightController jet,
            Rigidbody jetRb,
            PlayerJetInput input,
            JetCameraController camCtrl,
            UnityEngine.Camera cam)
        {
            if (flightController != null)
            {
                flightController.OnFlapChangeRefused -= HandleFlapRefused;
            }

            flightController = jet;
            playerInput = input;
            cameraController = camCtrl;
            peakG = 1f;
            peakPitchRate = 0f;
            peakTurnRate = 0f;
            flapRefusalTimer = 0f;
            flapRefusalText = string.Empty;

            if (flightController != null)
            {
                flightController.OnFlapChangeRefused += HandleFlapRefused;
            }

            if (headingTapeUI != null) headingTapeUI.Bind(jet);
            if (pitchLadderUI != null) pitchLadderUI.Bind(jet);
            if (flightPathMarkerUI != null) flightPathMarkerUI.Bind(jet, jetRb, cam);
            if (flightWarningsUI != null) flightWarningsUI.Bind(jet);

            gameObject.SetActive(jet != null);
        }

        private void HandleFlapRefused(string message)
        {
            flapRefusalText = message;
            flapRefusalTimer = 2.5f;
        }

        public void Unbind()
        {
            Bind(null, null, null, null, null);
        }

        private void Update()
        {
            if (flightController == null) return;

            if (airspeedText != null)
            {
                float knots = flightController.Speed * 1.94384f;
                airspeedText.text = $"SPD\n{flightController.Speed:0} m/s\n{knots:0} kts\nM {flightController.MachNumber:0.00}";
            }

            if (altitudeText != null)
            {
                altitudeText.text = $"ALT\n{flightController.Altitude:0} m";
            }

            if (throttleText != null)
            {
                string ab = flightController.AfterburnerActive ? " AB" : string.Empty;
                throttleText.text = $"THR\n{flightController.Throttle * 100f:0}%{ab}";
            }

            if (throttleFill != null)
            {
                throttleFill.fillAmount = flightController.Throttle;
            }

            if (gMeterText != null)
            {
                float g = flightController.GForce;
                if (Mathf.Abs(g) > Mathf.Abs(peakG)) peakG = g;
                if (flightController.PitchRateDeg > peakPitchRate) peakPitchRate = flightController.PitchRateDeg;
                if (flightController.TurnRateDeg > peakTurnRate) peakTurnRate = flightController.TurnRateDeg;
                gMeterText.text = $"G {g:0.0} (MAX {peakG:0.0}) | AoA {flightController.AngleOfAttack:0.0}° | PITCH {flightController.PitchRateDeg:0.0}°/s (MAX {peakPitchRate:0.0}) | TURN {flightController.TurnRateDeg:0.0}°/s (MAX {peakTurnRate:0.0})";
            }

            if (flapRefusalTimer > 0f)
            {
                flapRefusalTimer -= Time.unscaledDeltaTime;
            }

            if (statusText != null)
            {
                string camMode = cameraController != null ? cameraController.CurrentMode.ToString().ToUpperInvariant() : "CHASE";
                string ctrlMode = playerInput != null && playerInput.MouseAimEnabled ? "MOUSE-AIM [M]" : "STICK/KEY [M]";
                string flapText = flightController.CurrentFlapSetting.ToString().ToUpperInvariant();
                string postStall = flightController.PostStallActive ? " | POST-STALL" : string.Empty;
                string refused = flapRefusalTimer > 0f ? $" | {flapRefusalText}" : string.Empty;
                statusText.text = $"CAM: {camMode} [V] | {ctrlMode}{postStall}{refused}\nGEAR: {(flightController.GearDeployed ? "DN" : "UP")} | FLAPS: {flapText} | TRIM: {flightController.PitchTrim:+0.00;-0.00;0.00} | BRK: {(flightController.AirbrakeActive ? "ON" : "OFF")}";
            }

            UpdateMouseAimReticle();
        }

        private void UpdateMouseAimReticle()
        {
            if (mouseAimReticle == null || canvasRect == null || playerInput == null) return;

            bool show = playerInput.MouseAimEnabled &&
                        (cameraController == null || !cameraController.IsFreeLookActive);

            if (mouseAimReticle.gameObject.activeSelf != show)
            {
                mouseAimReticle.gameObject.SetActive(show);
            }

            if (!show) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, playerInput.MouseAimScreenPosition, null, out Vector2 localPos))
            {
                mouseAimReticle.anchoredPosition = localPos;
            }
        }
    }
}
