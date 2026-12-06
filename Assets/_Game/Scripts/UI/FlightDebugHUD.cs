using System.Text;
using JetCombat.Flight;
using TMPro;
using UnityEngine;

namespace JetCombat.UI
{
    /// <summary>
    /// Displays real-time flight telemetry from FlightController on screen.
    /// </summary>
    public class FlightDebugHUD : MonoBehaviour
    {
        [SerializeField] private FlightController flightController;
        [SerializeField] private TMP_Text readoutText;

        private readonly StringBuilder sb = new StringBuilder(256);

        private void Update()
        {
            if (flightController == null || readoutText == null) return;

            sb.Clear();
            float speedKmh = flightController.Speed * 3.6f;
            sb.AppendFormat("SPD : {0:0.0} m/s ({1:0} km/h)\n", flightController.Speed, speedKmh);
            sb.AppendFormat("ALT : {0:0.0} m\n", flightController.Altitude);
            sb.AppendFormat("THR : {0:0}%{1}\n", flightController.Throttle * 100f,
                flightController.AfterburnerActive ? " [AB]" : string.Empty);
            sb.AppendFormat("G   : {0:0.00} G\n", flightController.GForce);
            sb.AppendFormat("AoA : {0:0.0}°{1}\n", flightController.AngleOfAttack,
                flightController.IsStalling ? " [STALL!]" : string.Empty);
            sb.AppendFormat("SYS : GEAR {0} | FLAPS {1} | BRK {2}",
                flightController.GearDeployed ? "DN" : "UP",
                flightController.CurrentFlapSetting.ToString().ToUpperInvariant(),
                flightController.AirbrakeActive ? "ON" : "OFF");

            readoutText.text = sb.ToString();
        }
    }
}
