using JetCombat.Flight;
using UnityEngine;

namespace JetCombat.UI
{
    /// <summary>
    /// Projects the aircraft velocity vector onto the HUD as a Flight Path Marker (FPM).
    /// </summary>
    public class FlightPathMarkerUI : MonoBehaviour
    {
        [SerializeField] private FlightController flightController;
        [SerializeField] private Rigidbody aircraftRigidbody;
        [SerializeField] private RectTransform markerRect;
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private float projectionDistance = 1000f;

        private void Update()
        {
            if (flightController == null || markerRect == null || canvasRect == null) return;

            UnityEngine.Camera cam = UnityEngine.Camera.main;
            if (cam == null) return;

            Vector3 dir = flightController.Speed > 2f && aircraftRigidbody != null
                ? aircraftRigidbody.linearVelocity.normalized
                : flightController.transform.forward;

            Vector3 worldPoint = flightController.transform.position + dir * projectionDistance;
            Vector3 screenPoint = cam.WorldToScreenPoint(worldPoint);

            if (screenPoint.z <= 0f)
            {
                if (markerRect.gameObject.activeSelf) markerRect.gameObject.SetActive(false);
                return;
            }

            if (!markerRect.gameObject.activeSelf) markerRect.gameObject.SetActive(true);

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out Vector2 localPos))
            {
                markerRect.anchoredPosition = localPos;
            }
        }
    }
}
