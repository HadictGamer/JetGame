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
        private RectTransform missileMarker;
        private UnityEngine.UI.Image missileMarkerImage;
        private bool hasMissileMarker;
        private Vector3 missileWorldPos;

        public bool IsMissileMarkerActive => missileMarker != null && missileMarker.gameObject.activeSelf;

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

            if (missileMarker == null && tapeContent != null && tapeContent.parent != null)
            {
                var mGo = new GameObject("CompassMissileMarker");
                mGo.transform.SetParent(tapeContent.parent, false);
                missileMarker = mGo.AddComponent<RectTransform>();
                missileMarker.sizeDelta = new Vector2(14f, 14f);
                missileMarker.anchoredPosition = new Vector2(0f, 14f);
                missileMarkerImage = mGo.AddComponent<UnityEngine.UI.Image>();
                missileMarkerImage.color = new Color(1f, 0.14f, 0.12f, 0.95f);
                missileMarkerImage.raycastTarget = false;
                mGo.SetActive(false);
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

        public void SetMissileMarker(bool active, Vector3 worldPos)
        {
            hasMissileMarker = active;
            missileWorldPos = worldPos;
            if (!active && missileMarker != null && missileMarker.gameObject.activeSelf)
            {
                missileMarker.gameObject.SetActive(false);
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

            if (missileMarker != null)
            {
                if (!hasMissileMarker)
                {
                    if (missileMarker.gameObject.activeSelf) missileMarker.gameObject.SetActive(false);
                }
                else
                {
                    Vector3 toM = missileWorldPos - flightController.transform.position;
                    toM.y = 0f;
                    float relDeg = 0f;
                    if (toM.sqrMagnitude > 1f)
                    {
                        float bearing = Mathf.Atan2(toM.x, toM.z) * Mathf.Rad2Deg;
                        relDeg = Mathf.Clamp(Mathf.DeltaAngle(heading, bearing), -45f, 45f);
                    }
                    if (!missileMarker.gameObject.activeSelf) missileMarker.gameObject.SetActive(true);
                    missileMarker.anchoredPosition = new Vector2(relDeg * pixelsPerDegree, missileMarker.anchoredPosition.y);
                    if (missileMarkerImage != null)
                    {
                        float a = 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f));
                        missileMarkerImage.color = new Color(1f, 0.14f, 0.12f, a);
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
