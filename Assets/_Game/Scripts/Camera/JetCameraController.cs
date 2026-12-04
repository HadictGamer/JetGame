using JetCombat.Input;
using Unity.Cinemachine;
using UnityEngine;

namespace JetCombat.Camera
{
    /// <summary>
    /// Toggles between chase and cockpit Cinemachine cameras on player camera input.
    /// </summary>
    public class JetCameraController : MonoBehaviour
    {
        [SerializeField] private PlayerJetInput playerInput;
        [SerializeField] private CinemachineCamera chaseCamera;
        [SerializeField] private CinemachineCamera cockpitCamera;
        [SerializeField] private int activePriority = 20;
        [SerializeField] private int inactivePriority = 10;

        private bool isCockpitView;

        private void OnEnable()
        {
            if (playerInput != null)
            {
                playerInput.OnCameraToggleRequested += ToggleCamera;
            }
            ApplyPriorities();
        }

        private void OnDisable()
        {
            if (playerInput != null)
            {
                playerInput.OnCameraToggleRequested -= ToggleCamera;
            }
        }

        public void ToggleCamera()
        {
            isCockpitView = !isCockpitView;
            ApplyPriorities();
        }

        private void ApplyPriorities()
        {
            if (chaseCamera != null)
            {
                chaseCamera.Priority = isCockpitView ? inactivePriority : activePriority;
            }

            if (cockpitCamera != null)
            {
                cockpitCamera.Priority = isCockpitView ? activePriority : inactivePriority;
            }
        }
    }
}
