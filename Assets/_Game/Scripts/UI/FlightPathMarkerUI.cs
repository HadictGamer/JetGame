using JetCombat.Flight;
using UnityEngine;

namespace JetCombat.UI
{
    /// <summary>
    /// Projects the bound aircraft velocity vector onto the HUD as a Flight Path Marker (FPM).
    /// </summary>
    public class FlightPathMarkerUI : MonoBehaviour
    {
        [SerializeField] private RectTransform markerRect;
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private float projectionDistance = 1000f;

        private FlightController flightController;
        private Rigidbody aircraftRigidbody;
        private UnityEngine.Camera targetCamera;

        public void Bind(FlightController jet, Rigidbody rb, UnityEngine.Camera cam)
        {
            flightController = jet;
            aircraftRigidbody = rb;
            targetCamera = cam;
        }

        private void Update()
        {
            if (flightController == null || markerRect == null || canvasRect == null || targetCamera == null)
            {
                if (markerRect != null && markerRect.gameObject.activeSelf)
                {
                    markerRect.gameObject.SetActive(false);
                }
                return;
            }

            Vector3 dir = flightController.Speed > 2f && aircraftRigidbody != null
                ? aircraftRigidbody.linearVelocity.normalized
                : flightController.transform.forward;

            Vector3 worldPoint = flightController.transform.position + dir * projectionDistance;
            Vector3 screenPoint = targetCamera.WorldToScreenPoint(worldPoint);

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
