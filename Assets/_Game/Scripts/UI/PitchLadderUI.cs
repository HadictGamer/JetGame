using JetCombat.Flight;
using UnityEngine;

namespace JetCombat.UI
{
    /// <summary>
    /// Rotates and translates a pitch ladder inside a masked HUD viewport based on aircraft pitch and roll.
    /// </summary>
    public class PitchLadderUI : MonoBehaviour
    {
        [SerializeField] private RectTransform ladderContainer;
        [SerializeField] private float pixelsPerDegree = 6f;

        private FlightController flightController;

        public void Bind(FlightController jet)
        {
            flightController = jet;
        }

        private void Update()
        {
            if (flightController == null || ladderContainer == null) return;

            Transform aircraft = flightController.transform;
            float pitchDeg = Mathf.Asin(Mathf.Clamp(aircraft.forward.y, -1f, 1f)) * Mathf.Rad2Deg;

            Vector3 flatRight = Vector3.Cross(Vector3.up, aircraft.forward);
            float rollDeg = 0f;
            if (flatRight.sqrMagnitude > 0.001f)
            {
                rollDeg = Vector3.SignedAngle(flatRight.normalized, aircraft.right, aircraft.forward);
            }

            ladderContainer.localRotation = Quaternion.Euler(0f, 0f, rollDeg);
            Vector2 pitchOffset = Quaternion.Euler(0f, 0f, rollDeg) * new Vector2(0f, -pitchDeg * pixelsPerDegree);
            ladderContainer.anchoredPosition = pitchOffset;
        }
    }
}
