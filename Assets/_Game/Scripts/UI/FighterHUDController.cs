using System.Text;
using JetCombat.Camera;
using JetCombat.Diagnostics;
using JetCombat.Flight;
using JetCombat.Input;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JetCombat.UI
{
    /// <summary>
    /// Updates numeric airspeed, Mach, altitude, throttle, fuel, G-meter, system status, and mouse-aim reticle
    /// for the bound local jet with zero per-frame string allocations.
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
        [SerializeField] private GameObject airbrakeIndicator;

        [Header("Mouse-Aim Reticle")]
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private RectTransform mouseAimReticle;

        private readonly StringBuilder sb = new StringBuilder(192);
        private FlightController flightController;
        private PlayerJetInput playerInput;
        private JetCameraController cameraController;
        private float peakG = 1f;
        private float peakPitchRate;
        private float peakTurnRate;
        private string flapRefusalText = string.Empty;
        private float flapRefusalTimer;
        private float hudRefreshTimer;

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
            hudRefreshTimer = 0f;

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
            hudRefreshTimer = 0f;
        }

        public void Unbind()
        {
            Bind(null, null, null, null, null);
        }

        private void Update()
        {
            if (flightController == null) return;
            long tHud = FrameSpikeLogger.Begin();

            if (flapRefusalTimer > 0f)
            {
                flapRefusalTimer -= Time.unscaledDeltaTime;
            }

            if (throttleFill != null)
            {
                throttleFill.fillAmount = flightController.Throttle;
            }

            if (airbrakeIndicator != null)
            {
                bool showBrk = flightController.AirbrakeAmount > 0.05f;
                if (airbrakeIndicator.activeSelf != showBrk)
                {
                    airbrakeIndicator.SetActive(showBrk);
                }
            }

            UpdateMouseAimReticle();

            hudRefreshTimer -= Time.unscaledDeltaTime;
            if (hudRefreshTimer > 0f)
            {
                FrameSpikeLogger.End(SpikeSystemId.HUD, tHud);
                return;
            }
            hudRefreshTimer = 0.05f; // 20 Hz text refresh, zero GC via SetText(StringBuilder)

            if (airspeedText != null)
            {
                int spd = Mathf.RoundToInt(flightController.Speed);
                int kts = Mathf.RoundToInt(flightController.Speed * 1.94384f);
                sb.Clear();
                sb.Append("SPD\n").Append(spd).Append(" m/s\n").Append(kts).Append(" kts\nM ").AppendFormat("{0:0.00}", flightController.MachNumber);
                airspeedText.SetText(sb);
            }

            if (altitudeText != null)
            {
                sb.Clear();
                sb.Append("ALT\n").Append(Mathf.RoundToInt(flightController.Altitude)).Append(" m");
                altitudeText.SetText(sb);
            }

            if (throttleText != null)
            {
                sb.Clear();
                sb.Append("THR\n").Append(Mathf.RoundToInt(flightController.Throttle * 100f)).Append('%');
                if (flightController.AfterburnerActive) sb.Append(" [AB]");
                sb.Append("\nFUEL ").Append(Mathf.RoundToInt(flightController.FuelNormalized * 100f)).Append('%');
                throttleText.SetText(sb);
            }

            if (gMeterText != null)
            {
                float g = flightController.GForce;
                if (Mathf.Abs(g) > Mathf.Abs(peakG)) peakG = g;
                if (flightController.PitchRateDeg > peakPitchRate) peakPitchRate = flightController.PitchRateDeg;
                if (flightController.TurnRateDeg > peakTurnRate) peakTurnRate = flightController.TurnRateDeg;

                sb.Clear();
                sb.AppendFormat("G {0:0.0} (MAX {1:0.0}) | AoA {2:0.0}° | PITCH {3:0.0}°/s (MAX {4:0.0}) | TURN {5:0.0}°/s (MAX {6:0.0})",
                    g, peakG, flightController.AngleOfAttack,
                    flightController.PitchRateDeg, peakPitchRate,
                    flightController.TurnRateDeg, peakTurnRate);
                gMeterText.SetText(sb);
            }

            if (statusText != null)
            {
                string camMode = cameraController != null ? cameraController.CurrentMode.ToString().ToUpperInvariant() : "CHASE";
                string ctrlMode = playerInput != null && playerInput.MouseAimEnabled ? "MOUSE-AIM [M]" : "STICK/KEY [M]";
                string flapText = flightController.CurrentFlapSetting.ToString().ToUpperInvariant();
                sb.Clear();
                sb.Append("CAM: ").Append(camMode).Append(" [V] | ").Append(ctrlMode);
                if (flightController.PostStallActive) sb.Append(" | POST-STALL");
                if (flapRefusalTimer > 0f) sb.Append(" | ").Append(flapRefusalText);
                string chuteText = flightController.DragChuteStage switch
                {
                    ChuteStage.Pilot => "PILOT",
                    ChuteStage.Main => "MAIN",
                    _ => "OFF"
                };
                sb.Append("\nGEAR [G]: ").Append(flightController.GearDeployed ? "DN" : "UP")
                  .Append(" | FLAPS [Z/C]: ").Append(flapText).Append(" (").Append(Mathf.RoundToInt(flightController.CurrentFlapAgilityPercent)).Append("%)")
                  .AppendFormat(" | TRIM [ [/] ]: {0:+0.00;-0.00;0.00}", flightController.PitchTrim)
                  .Append(" | BRK [T]: ").Append(flightController.AirbrakeActive ? "ON" : "OFF")
                  .Append(" | CHUTE [N]: ").Append(chuteText);
                statusText.SetText(sb);
            }

            FrameSpikeLogger.End(SpikeSystemId.HUD, tHud);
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
