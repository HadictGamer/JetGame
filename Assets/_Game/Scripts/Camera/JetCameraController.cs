using JetCombat.Diagnostics;
using JetCombat.Flight;
using JetCombat.Input;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JetCombat.Camera
{
    public enum CameraMode
    {
        Chase = 0,
        Cockpit = 1,
        FreeLook = 2
    }

    /// <summary>
    /// Drives Chase, Cockpit, and Free Look cameras via a CameraPivot that copies the jet's
    /// interpolated transform position exactly every frame in LateUpdate (zero position damping).
    /// Only rotation is smoothed using exponential Slerp with Time.deltaTime.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class JetCameraController : MonoBehaviour
    {
        [SerializeField] private JetCameraData cameraData;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private CinemachineCamera chaseCamera;
        [SerializeField] private CinemachineCamera cockpitCamera;
        [SerializeField] private CinemachineCamera freeLookCamera;
        [SerializeField] private int activePriority = 20;
        [SerializeField] private int inactivePriority = 10;

        private FlightController flightController;
        private Transform cockpitAnchor;
        private PlayerJetInput playerInput;
        private InputAction lookAction;

        private CameraMode currentMode = CameraMode.Chase;
        private float currentChaseFov;
        private Quaternion smoothedChaseRotation = Quaternion.identity;
        private Quaternion smoothedFreeRotation = Quaternion.identity;
        private float freeYaw;
        private float freePitch = 15f;
        private bool cameraSmoothingEnabled = true;
        private float shakeTimer;
        private float shakeDuration;
        private float shakeIntensity;

        public CameraMode CurrentMode => currentMode;
        public bool IsFreeLookActive => currentMode == CameraMode.FreeLook;
        public bool CameraSmoothingEnabled => cameraSmoothingEnabled;

        private void Awake()
        {
            currentChaseFov = cameraData != null ? cameraData.chaseBaseFov : 60f;
            if (inputActions != null)
            {
                var flightMap = inputActions.FindActionMap("Flight", false);
                lookAction = flightMap != null ? flightMap.FindAction("Look", false) : null;
            }
        }

        private void OnDisable()
        {
            if (playerInput != null)
            {
                playerInput.OnCameraToggleRequested -= CycleCamera;
            }
        }

        public void Bind(FlightController jet, Transform anchor, PlayerJetInput input)
        {
            if (playerInput != null)
            {
                playerInput.OnCameraToggleRequested -= CycleCamera;
            }

            flightController = jet;
            cockpitAnchor = anchor;
            playerInput = input;

            if (playerInput != null)
            {
                playerInput.OnCameraToggleRequested += CycleCamera;
            }

            if (flightController != null)
            {
                smoothedChaseRotation = flightController.transform.rotation;
                Vector3 euler = flightController.transform.eulerAngles;
                freeYaw = euler.y;
                freePitch = 15f;
                smoothedFreeRotation = Quaternion.Euler(freePitch, freeYaw, 0f);
            }

            ApplyCameraMode();
        }

        public void Unbind()
        {
            Bind(null, null, null);
        }

        private void LateUpdate()
        {
            long tCam = FrameSpikeLogger.Begin();
            if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame)
            {
                ToggleCameraSmoothing();
            }

            if (flightController == null || cameraPivot == null)
            {
                FrameSpikeLogger.End(SpikeSystemId.Camera, tCam);
                return;
            }

            // Copy jet's interpolated transform position exactly with zero position damping.
            cameraPivot.position = flightController.transform.position;

            switch (currentMode)
            {
                case CameraMode.Chase:
                    UpdateChaseCamera();
                    UpdateChaseFov();
                    break;
                case CameraMode.Cockpit:
                    UpdateCockpitCamera();
                    break;
                case CameraMode.FreeLook:
                    UpdateFreeLookCamera();
                    break;
            }
            FrameSpikeLogger.End(SpikeSystemId.Camera, tCam);
        }

        public void ToggleCameraSmoothing()
        {
            cameraSmoothingEnabled = !cameraSmoothingEnabled;
        }

        public void TriggerShake(float intensity, float duration)
        {
            if (currentMode == CameraMode.Cockpit) return;
            shakeIntensity = Mathf.Max(shakeIntensity, intensity);
            shakeDuration = Mathf.Max(duration, 0.05f);
            shakeTimer = shakeDuration;
        }

        private Vector3 GetShakeOffset()
        {
            if (shakeTimer <= 0f || currentMode == CameraMode.Cockpit) return Vector3.zero;

            shakeTimer = Mathf.Max(0f, shakeTimer - Time.deltaTime);
            float falloff = shakeDuration > 0f ? shakeTimer / shakeDuration : 0f;
            return Random.insideUnitSphere * (shakeIntensity * falloff);
        }

        private void UpdateChaseCamera()
        {
            if (chaseCamera == null || cameraData == null) return;

            if (cameraSmoothingEnabled)
            {
                float t = 1f - Mathf.Exp(-cameraData.chaseRotationSmoothSpeed * Time.deltaTime);
                smoothedChaseRotation = Quaternion.Slerp(smoothedChaseRotation, flightController.transform.rotation, t);
            }
            else
            {
                smoothedChaseRotation = flightController.transform.rotation;
            }

            Vector3 localOffset = cameraData.chaseLocalOffset;
            Vector3 worldPos = cameraPivot.position + smoothedChaseRotation * localOffset + GetShakeOffset();
            Quaternion worldRot = smoothedChaseRotation * Quaternion.Euler(cameraData.chasePitchOffsetDeg, 0f, 0f);

            chaseCamera.transform.SetPositionAndRotation(worldPos, worldRot);
        }

        private void UpdateCockpitCamera()
        {
            if (cockpitCamera != null && cockpitAnchor != null)
            {
                cockpitCamera.transform.SetPositionAndRotation(cockpitAnchor.position, cockpitAnchor.rotation);
            }
        }

        private void UpdateFreeLookCamera()
        {
            if (freeLookCamera == null || cameraData == null) return;

            if (lookAction != null)
            {
                Vector2 lookDelta = lookAction.ReadValue<Vector2>();
                freeYaw += lookDelta.x * cameraData.freeLookSensitivity;
                freePitch = Mathf.Clamp(
                    freePitch - lookDelta.y * cameraData.freeLookSensitivity,
                    -cameraData.freeLookMaxPitch,
                    cameraData.freeLookMaxPitch);
            }

            Quaternion targetRot = Quaternion.Euler(freePitch, freeYaw, 0f);
            if (cameraSmoothingEnabled)
            {
                float t = 1f - Mathf.Exp(-cameraData.freeLookRotationSmoothSpeed * Time.deltaTime);
                smoothedFreeRotation = Quaternion.Slerp(smoothedFreeRotation, targetRot, t);
            }
            else
            {
                smoothedFreeRotation = targetRot;
            }

            Vector3 worldPos = cameraPivot.position - (smoothedFreeRotation * Vector3.forward) * cameraData.freeLookRadius + GetShakeOffset();
            freeLookCamera.transform.SetPositionAndRotation(worldPos, smoothedFreeRotation);
        }

        private void UpdateChaseFov()
        {
            if (chaseCamera == null || cameraData == null) return;

            float speedRatio = Mathf.Clamp01(flightController.Speed / cameraData.speedForMaxFov);
            float targetFov = Mathf.Lerp(cameraData.chaseBaseFov, cameraData.chaseMaxFov, speedRatio);
            float t = 1f - Mathf.Exp(-cameraData.fovSmoothSpeed * Time.deltaTime);
            currentChaseFov = Mathf.Lerp(currentChaseFov, targetFov, t);

            var lens = chaseCamera.Lens;
            lens.FieldOfView = currentChaseFov;
            chaseCamera.Lens = lens;
        }

        public void CycleCamera()
        {
            currentMode = (CameraMode)(((int)currentMode + 1) % 3);
            if (currentMode == CameraMode.FreeLook && flightController != null)
            {
                freeYaw = flightController.transform.eulerAngles.y;
                freePitch = 15f;
                smoothedFreeRotation = Quaternion.Euler(freePitch, freeYaw, 0f);
            }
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

            if (playerInput != null)
            {
                playerInput.SetSuppressMouseAim(currentMode == CameraMode.FreeLook);
            }
        }
    }
}
