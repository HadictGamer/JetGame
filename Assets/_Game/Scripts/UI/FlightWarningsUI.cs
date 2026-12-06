using JetCombat.Camera;
using JetCombat.Flight;
using UnityEngine;

namespace JetCombat.UI
{
    /// <summary>
    /// Controls flashing Stall and Low-Altitude warning indicators on the HUD.
    /// </summary>
    public class FlightWarningsUI : MonoBehaviour
    {
        [SerializeField] private JetCameraData cameraData;
        [SerializeField] private GameObject stallWarning;
        [SerializeField] private GameObject lowAltitudeWarning;
        [SerializeField, Min(1f)] private float flashRateHz = 4f;

        private FlightController flightController;

        public void Bind(FlightController jet)
        {
            flightController = jet;
            if (jet == null)
            {
                if (stallWarning != null) stallWarning.SetActive(false);
                if (lowAltitudeWarning != null) lowAltitudeWarning.SetActive(false);
            }
        }

        private void Update()
        {
            if (flightController == null) return;

            bool flashOn = Mathf.Repeat(Time.unscaledTime * flashRateHz, 1f) < 0.65f;

            if (stallWarning != null)
            {
                stallWarning.SetActive(flightController.IsStalling && flashOn);
            }

            if (lowAltitudeWarning != null)
            {
                float altThreshold = cameraData != null ? cameraData.lowAltitudeThreshold : 50f;
                float minSpeed = cameraData != null ? cameraData.lowAltitudeMinAirspeed : 25f;

                bool lowAlt = !flightController.GearDeployed &&
                              flightController.Speed > minSpeed &&
                              flightController.Altitude < altThreshold;

                lowAltitudeWarning.SetActive(lowAlt && flashOn);
            }
        }
    }
}
