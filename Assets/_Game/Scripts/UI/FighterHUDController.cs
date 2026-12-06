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

        public void Bind(
            FlightController jet,
            Rigidbody jetRb,
            PlayerJetInput input,
            JetCameraController camCtrl,
            UnityEngine.Camera cam)
        {
            flightController = jet;
            playerInput = input;
            cameraController = camCtrl;
            peakG = 1f;

            if (headingTapeUI != null) headingTapeUI.Bind(jet);
            if (pitchLadderUI != null) pitchLadderUI.Bind(jet);
            if (flightPathMarkerUI != null) flightPathMarkerUI.Bind(jet, jetRb, cam);
            if (flightWarningsUI != null) flightWarningsUI.Bind(jet);

            gameObject.SetActive(jet != null);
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
                airspeedText.text = $"SPD\n{flightController.Speed:0} m/s\n{knots:0} kts";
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
                gMeterText.text = $"G {g:0.0}  (MAX {peakG:0.0}) | AoA {flightController.AngleOfAttack:0.0}°";
            }

            if (statusText != null)
            {
                string camMode = cameraController != null ? cameraController.CurrentMode.ToString().ToUpperInvariant() : "CHASE";
                string ctrlMode = playerInput != null && playerInput.MouseAimEnabled ? "MOUSE-AIM [M]" : "STICK/KEY [M]";
                string flapText = flightController.FlapsDamaged
                    ? "JAMMED"
                    : flightController.CurrentFlapSetting.ToString().ToUpperInvariant();
                string postStall = flightController.PostStallActive ? " | POST-STALL" : string.Empty;
                statusText.text = $"CAM: {camMode} [V] | {ctrlMode}{postStall}\nGEAR: {(flightController.GearDeployed ? "DN" : "UP")} | FLAPS: {flapText} | TRIM: {flightController.PitchTrim:+0.00;-0.00;0.00} | BRK: {(flightController.AirbrakeActive ? "ON" : "OFF")}";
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
