using JetCombat.Flight;
using JetCombat.Input;
using Unity.Cinemachine;
using UnityEngine;

namespace JetCombat.Camera
{
    public enum CameraMode
    {
        Chase = 0,
        Cockpit = 1,
        FreeLook = 2
    }

    /// <summary>
    /// Cycles between Chase, Cockpit, and Free Look Cinemachine cameras and scales Chase FOV with airspeed.
    /// </summary>
    public class JetCameraController : MonoBehaviour
    {
        [SerializeField] private JetCameraData cameraData;
        [SerializeField] private FlightController flightController;
        [SerializeField] private PlayerJetInput playerInput;
        [SerializeField] private CinemachineCamera chaseCamera;
        [SerializeField] private CinemachineCamera cockpitCamera;
        [SerializeField] private CinemachineCamera freeLookCamera;
        [SerializeField] private CinemachineInputAxisController freeLookInputAxis;
        [SerializeField] private int activePriority = 20;
        [SerializeField] private int inactivePriority = 10;

        private CameraMode currentMode = CameraMode.Chase;
        private float currentChaseFov;

        public CameraMode CurrentMode => currentMode;
        public bool IsFreeLookActive => currentMode == CameraMode.FreeLook;

        private void Awake()
        {
            currentChaseFov = cameraData != null ? cameraData.chaseBaseFov : 60f;
            if (freeLookInputAxis == null && freeLookCamera != null)
            {
                freeLookInputAxis = freeLookCamera.GetComponent<CinemachineInputAxisController>();
            }
        }

        private void OnEnable()
        {
            if (playerInput != null)
            {
                playerInput.OnCameraToggleRequested += CycleCamera;
            }
            ApplyCameraMode();
        }

        private void OnDisable()
        {
            if (playerInput != null)
            {
                playerInput.OnCameraToggleRequested -= CycleCamera;
            }
        }

        private void Update()
        {
            UpdateChaseFov();
        }

        public void CycleCamera()
        {
            currentMode = (CameraMode)(((int)currentMode + 1) % 3);
            ApplyCameraMode();
        }

        public void SetCameraMode(CameraMode mode)
        {
            currentMode = mode;
            ApplyCameraMode();
        }

        private void ApplyCameraMode()
        {
            if (chaseCamera != null)
            {
                chaseCamera.Priority = currentMode == CameraMode.Chase ? activePriority : inactivePriority;
            }

            if (cockpitCamera != null)
            {
                cockpitCamera.Priority = currentMode == CameraMode.Cockpit ? activePriority : inactivePriority;
            }

            if (freeLookCamera != null)
            {
                freeLookCamera.Priority = currentMode == CameraMode.FreeLook ? activePriority : inactivePriority;
            }

            if (freeLookInputAxis != null)
            {
                freeLookInputAxis.enabled = currentMode == CameraMode.FreeLook;
            }

            if (playerInput != null)
            {
                playerInput.SetSuppressMouseAim(currentMode == CameraMode.FreeLook);
            }
        }

        private void UpdateChaseFov()
        {
            if (chaseCamera == null || cameraData == null || flightController == null) return;

            float speedRatio = Mathf.Clamp01(flightController.Speed / cameraData.speedForMaxFov);
            float targetFov = Mathf.Lerp(cameraData.chaseBaseFov, cameraData.chaseMaxFov, speedRatio);
            currentChaseFov = Mathf.Lerp(currentChaseFov, targetFov, Time.deltaTime * cameraData.fovSmoothSpeed);

            var lens = chaseCamera.Lens;
            lens.FieldOfView = currentChaseFov;
            chaseCamera.Lens = lens;
        }
    }
}
