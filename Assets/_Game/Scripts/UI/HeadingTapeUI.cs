using System.Text;
using JetCombat.Flight;
using TMPro;
using UnityEngine;

namespace JetCombat.UI
{
    /// <summary>
    /// Scrolls a compass heading tape and updates the numeric heading readout with zero per-frame allocations.
    /// </summary>
    public class HeadingTapeUI : MonoBehaviour
    {
        [SerializeField] private RectTransform tapeContent;
        [SerializeField] private TMP_Text headingText;
        [SerializeField] private float pixelsPerDegree = 4f;

        private FlightController flightController;
        private readonly StringBuilder sb = new StringBuilder(8);
        private int lastRoundedHeading = -1;

        public void Bind(FlightController jet)
        {
            flightController = jet;
            lastRoundedHeading = -1;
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
                if (rounded != lastRoundedHeading)
                {
                    lastRoundedHeading = rounded;
                    sb.Clear();
                    if (rounded < 100) sb.Append('0');
                    if (rounded < 10) sb.Append('0');
                    sb.Append(rounded).Append('°');
                    headingText.SetText(sb);
                }
            }
        }
    }
}
