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
        [SerializeField] private RectTransform targetMarker;
        [SerializeField] private TMP_Text headingText;
        [SerializeField] private float pixelsPerDegree = 4f;

        private FlightController flightController;
        private readonly StringBuilder sb = new StringBuilder(8);
        private int lastRoundedHeading = -1;
        private bool hasTargetMarker;
        private Vector3 targetWorldPos;

        private void Awake()
        {
            if (targetMarker == null && tapeContent != null && tapeContent.parent != null)
            {
                var go = new GameObject("CompassTargetMarker");
                go.transform.SetParent(tapeContent.parent, false);
                targetMarker = go.AddComponent<RectTransform>();
                targetMarker.sizeDelta = new Vector2(12f, 12f);
                targetMarker.anchoredPosition = new Vector2(0f, -14f);
                var img = go.AddComponent<UnityEngine.UI.Image>();
                img.color = new Color(1f, 0.35f, 0.2f, 0.95f);
                img.raycastTarget = false;
                go.SetActive(false);
            }
        }

        public void SetTargetMarker(bool active, Vector3 worldPos)
        {
            hasTargetMarker = active;
            targetWorldPos = worldPos;
            if (!active && targetMarker != null && targetMarker.gameObject.activeSelf)
            {
                targetMarker.gameObject.SetActive(false);
            }
        }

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

            if (targetMarker != null)
            {
                if (!hasTargetMarker)
                {
                    if (targetMarker.gameObject.activeSelf) targetMarker.gameObject.SetActive(false);
                }
                else
                {
                    Vector3 toT = targetWorldPos - flightController.transform.position;
                    toT.y = 0f;
                    if (toT.sqrMagnitude > 1f)
                    {
                        float bearing = Mathf.Atan2(toT.x, toT.z) * Mathf.Rad2Deg;
                        float relDeg = Mathf.Clamp(Mathf.DeltaAngle(heading, bearing), -45f, 45f);
                        if (!targetMarker.gameObject.activeSelf) targetMarker.gameObject.SetActive(true);
                        targetMarker.anchoredPosition = new Vector2(relDeg * pixelsPerDegree, targetMarker.anchoredPosition.y);
                    }
                }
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
