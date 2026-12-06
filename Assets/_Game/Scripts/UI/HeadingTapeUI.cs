using JetCombat.Flight;
using TMPro;
using UnityEngine;

namespace JetCombat.UI
{
    /// <summary>
    /// Scrolls a compass heading tape and updates the numeric heading readout.
    /// </summary>
    public class HeadingTapeUI : MonoBehaviour
    {
        [SerializeField] private RectTransform tapeContent;
        [SerializeField] private TMP_Text headingText;
        [SerializeField] private float pixelsPerDegree = 4f;

        private FlightController flightController;

        public void Bind(FlightController jet)
        {
            flightController = jet;
        }

        private void Update()
        {
            if (flightController == null) return;

            float heading = Mathf.Repeat(flightController.transform.eulerAngles.y, 360f);

            if (tapeContent != null)
            {
                tapeContent.anchoredPosition = new Vector2(-heading * pixelsPerDegree, tapeContent.anchoredPosition.y);
            }

            if (headingText != null)
            {
                int rounded = Mathf.RoundToInt(heading) % 360;
                headingText.text = $"{rounded:000}°";
            }
        }
    }
}
