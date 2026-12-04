using UnityEngine;

namespace JetCombat.Flight
{
    /// <summary>
    /// Animates primitive landing gear and toggles its colliders in response to FlightController gear state.
    /// </summary>
    public class LandingGearController : MonoBehaviour
    {
        [SerializeField] private FlightController flightController;
        [SerializeField] private Transform[] gearVisuals;
        [SerializeField] private Collider[] gearColliders;
        [SerializeField] private Vector3 retractedLocalScale = new Vector3(1f, 0.05f, 1f);

        private float deployProgress = 1f;
        private bool targetDeployed = true;

        private void Awake()
        {
            if (flightController == null)
            {
                flightController = GetComponentInParent<FlightController>();
            }
        }

        private void OnEnable()
        {
            if (flightController != null)
            {
                flightController.OnGearChanged += HandleGearChanged;
                targetDeployed = flightController.GearDeployed;
                deployProgress = targetDeployed ? 1f : 0f;
                ApplyState();
            }
        }

        private void OnDisable()
        {
            if (flightController != null)
            {
                flightController.OnGearChanged -= HandleGearChanged;
            }
        }

        private void HandleGearChanged(bool deployed)
        {
            targetDeployed = deployed;
        }

        private void Update()
        {
            float transitionTime = flightController != null && flightController.Data != null
                ? flightController.Data.gearTransitionTime
                : 0.5f;

            float target = targetDeployed ? 1f : 0f;
            if (!Mathf.Approximately(deployProgress, target))
            {
                deployProgress = Mathf.MoveTowards(deployProgress, target, Time.deltaTime / Mathf.Max(transitionTime, 0.05f));
                ApplyState();
            }
        }

        private void ApplyState()
        {
            bool collidersActive = deployProgress > 0.5f;

            if (gearColliders != null)
            {
                for (int i = 0; i < gearColliders.Length; i++)
                {
                    if (gearColliders[i] != null)
                    {
                        gearColliders[i].enabled = collidersActive;
                    }
                }
            }

            if (gearVisuals != null)
            {
                Vector3 scale = Vector3.Lerp(retractedLocalScale, Vector3.one, deployProgress);
                for (int i = 0; i < gearVisuals.Length; i++)
                {
                    if (gearVisuals[i] != null)
                    {
                        gearVisuals[i].localScale = scale;
                        gearVisuals[i].gameObject.SetActive(deployProgress > 0.02f);
                    }
                }
            }
        }
    }
}
