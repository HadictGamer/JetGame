using System;
using JetCombat.Flight;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JetCombat.Input
{
    /// <summary>
    /// Reads local player input from the Input System and forwards flight commands to the bound FlightController.
    /// Lives on the local client rig rather than the jet prefab so remote/AI jets never read local input.
    /// </summary>
    public class PlayerJetInput : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private MouseAimController mouseAimController;
        [SerializeField] private bool invertPitch;
        [SerializeField] private bool mouseAimEnabled;
        [Tooltip("Time in seconds to ramp stick inputs (pitch, roll, yaw) from 0 to 1 so torque never steps.")]
        [SerializeField, Min(0f)] private float stickInputRampTime = 0.1f;

        private FlightController boundJet;
        private UnityEngine.Camera aimCamera;
        private InputActionMap flightMap;
        private InputAction pitchAction;
        private InputAction rollAction;
        private InputAction yawAction;
        private InputAction throttleAction;
        private InputAction afterburnerAction;
        private InputAction pitchTrimAction;
        private InputAction airbrakeAction;
        private InputAction dragChuteAction;
        private InputAction flapsUpAction;
        private InputAction flapsDownAction;
        private InputAction gearAction;
        private InputAction cameraAction;
        private InputAction fireAction;
        private InputAction missileAction;
        private InputAction pointerPositionAction;
        private InputAction toggleMouseAimAction;

        private FlapSetting requestedFlaps = FlapSetting.Up;
        private bool afterburnerToggled;
        private bool suppressMouseAim;
        private bool inputBlocked;
        private float smoothedPitch;
        private float smoothedRoll;
        private float smoothedYaw;

        public bool MouseAimEnabled => mouseAimEnabled;
        public Vector2 MouseAimScreenPosition => mouseAimController != null
            ? mouseAimController.AimScreenPosition
            : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        public event Action OnCameraToggleRequested;
        public event Action OnFirePressed;
        public event Action OnMissilePressed;
        public event Action<bool> OnMouseAimChanged;

        private void Awake()
        {
            if (mouseAimController == null)
            {
                mouseAimController = GetComponent<MouseAimController>();
            }

            if (inputActions == null)
            {
                Debug.LogWarning($"{nameof(PlayerJetInput)} on {name} has no InputActionAsset assigned.", this);
                return;
            }

            flightMap = inputActions.FindActionMap("Flight", true);
            pitchAction = flightMap.FindAction("Pitch", true);
            rollAction = flightMap.FindAction("Roll", true);
            yawAction = flightMap.FindAction("Yaw", true);
            throttleAction = flightMap.FindAction("Throttle", true);
            afterburnerAction = flightMap.FindAction("Afterburner", false);
            pitchTrimAction = flightMap.FindAction("PitchTrim", false);
            airbrakeAction = flightMap.FindAction("Airbrake", true);
            dragChuteAction = flightMap.FindAction("DragChute", false);
            flapsUpAction = flightMap.FindAction("FlapsUp", false);
            flapsDownAction = flightMap.FindAction("FlapsDown", false);
            gearAction = flightMap.FindAction("Gear", true);
            cameraAction = flightMap.FindAction("Camera", true);
            fireAction = flightMap.FindAction("Fire", true);
            missileAction = flightMap.FindAction("Missile", true);
            pointerPositionAction = flightMap.FindAction("PointerPosition", false);
            toggleMouseAimAction = flightMap.FindAction("ToggleMouseAim", false);
        }

        private void OnEnable()
        {
            if (flightMap == null) return;

            if (flapsUpAction != null) flapsUpAction.performed += HandleFlapsUpPerformed;
            if (flapsDownAction != null) flapsDownAction.performed += HandleFlapsDownPerformed;
            if (afterburnerAction != null) afterburnerAction.performed += HandleAfterburnerPerformed;
            if (dragChuteAction != null) dragChuteAction.performed += HandleDragChutePerformed;
            gearAction.performed += HandleGearPerformed;
            cameraAction.performed += HandleCameraPerformed;
            fireAction.performed += HandleFirePerformed;
            missileAction.performed += HandleMissilePerformed;
            if (toggleMouseAimAction != null)
            {
                toggleMouseAimAction.performed += HandleToggleMouseAim;
            }

            flightMap.Enable();
        }

        private void OnDisable()
        {
            if (flightMap == null) return;

            if (flapsUpAction != null) flapsUpAction.performed -= HandleFlapsUpPerformed;
            if (flapsDownAction != null) flapsDownAction.performed -= HandleFlapsDownPerformed;
            if (afterburnerAction != null) afterburnerAction.performed -= HandleAfterburnerPerformed;
            if (dragChuteAction != null) dragChuteAction.performed -= HandleDragChutePerformed;
            gearAction.performed -= HandleGearPerformed;
            cameraAction.performed -= HandleCameraPerformed;
            fireAction.performed -= HandleFirePerformed;
            missileAction.performed -= HandleMissilePerformed;
            if (toggleMouseAimAction != null)
            {
                toggleMouseAimAction.performed -= HandleToggleMouseAim;
            }

            flightMap.Disable();
        }

        public void Bind(FlightController jet, UnityEngine.Camera cameraForAim)
        {
            if (boundJet != null)
            {
                boundJet.OnFlapChangeRefused -= HandleFlapRefused;
            }

            boundJet = jet;
            aimCamera = cameraForAim;
            requestedFlaps = jet != null ? jet.CurrentFlapSetting : FlapSetting.Up;

            if (boundJet != null)
            {
                boundJet.OnFlapChangeRefused += HandleFlapRefused;
            }
        }

        public void Unbind()
        {
            if (boundJet != null)
            {
                boundJet.OnFlapChangeRefused -= HandleFlapRefused;
            }
            boundJet = null;
            aimCamera = null;
        }

        private void HandleFlapRefused(string _)
        {
            if (boundJet != null)
            {
                requestedFlaps = boundJet.CurrentFlapSetting;
            }
        }

        public void SetSuppressMouseAim(bool suppress)
        {
            suppressMouseAim = suppress;
        }

        public void SetInputBlocked(bool blocked)
        {
            inputBlocked = blocked;
            if (blocked && boundJet != null)
            {
                smoothedPitch = 0f;
                smoothedRoll = 0f;
                smoothedYaw = 0f;
                afterburnerToggled = false;
                boundJet.SetControlInput(new FlightControlInput { Flaps = requestedFlaps });
            }
        }

        public void SetMouseAimEnabled(bool enabled)
        {
            if (mouseAimEnabled == enabled) return;
            mouseAimEnabled = enabled;
            OnMouseAimChanged?.Invoke(mouseAimEnabled);
        }

        private void Update()
        {
            if (flightMap == null || boundJet == null || inputBlocked) return;

            float pitch = pitchAction.ReadValue<float>();
            if (invertPitch) pitch = -pitch;
            float roll = rollAction.ReadValue<float>();
            float yaw = yawAction.ReadValue<float>();

            if (mouseAimEnabled && !suppressMouseAim && mouseAimController != null && pointerPositionAction != null && aimCamera != null)
            {
                Vector2 pointerPos = pointerPositionAction.ReadValue<Vector2>();
                mouseAimController.ComputeSteering(boundJet.transform, pointerPos, aimCamera, out float mPitch, out float mRoll, out float mYaw);

                if (Mathf.Abs(pitch) < 0.05f) pitch = mPitch;
                if (Mathf.Abs(roll) < 0.05f) roll = mRoll;
                if (Mathf.Abs(yaw) < 0.05f) yaw = mYaw;
            }

            float rampRate = stickInputRampTime > 0.001f ? Time.deltaTime / stickInputRampTime : 100f;
            smoothedPitch = Mathf.MoveTowards(smoothedPitch, pitch, rampRate);
            smoothedRoll = Mathf.MoveTowards(smoothedRoll, roll, rampRate);
            smoothedYaw = Mathf.MoveTowards(smoothedYaw, yaw, rampRate);

            FlightControlInput controlInput = new FlightControlInput
            {
                Pitch = smoothedPitch,
                Roll = smoothedRoll,
                Yaw = smoothedYaw,
                ThrottleDelta = throttleAction.ReadValue<float>(),
                Afterburner = afterburnerToggled,
                TrimDelta = pitchTrimAction != null ? pitchTrimAction.ReadValue<float>() : 0f,
                Airbrake = airbrakeAction.IsPressed(),
                Flaps = requestedFlaps
            };

            boundJet.SetControlInput(controlInput);
        }

        private void HandleAfterburnerPerformed(InputAction.CallbackContext ctx)
        {
            afterburnerToggled = !afterburnerToggled;
        }

        private void HandleDragChutePerformed(InputAction.CallbackContext ctx)
        {
            if (boundJet != null)
            {
                boundJet.ToggleDragChute();
            }
        }

        private void HandleFlapsUpPerformed(InputAction.CallbackContext ctx)
        {
            if (boundJet == null) return;
            int current = (int)boundJet.CurrentFlapSetting;
            requestedFlaps = (FlapSetting)((current + 3) % 4);
            SendImmediateFlapInput();
        }

        private void HandleFlapsDownPerformed(InputAction.CallbackContext ctx)
        {
            if (boundJet == null) return;
            int current = (int)boundJet.CurrentFlapSetting;
            requestedFlaps = (FlapSetting)((current + 1) % 4);
            SendImmediateFlapInput();
        }

        private void SendImmediateFlapInput()
        {
            FlightControlInput immediate = new FlightControlInput
            {
                Pitch = smoothedPitch,
                Roll = smoothedRoll,
                Yaw = smoothedYaw,
                ThrottleDelta = throttleAction.ReadValue<float>(),
                Afterburner = afterburnerToggled,
                TrimDelta = pitchTrimAction != null ? pitchTrimAction.ReadValue<float>() : 0f,
                Airbrake = airbrakeAction.IsPressed(),
                Flaps = requestedFlaps
            };
            boundJet.SetControlInput(immediate);
        }

        private void HandleGearPerformed(InputAction.CallbackContext ctx)
        {
            if (boundJet != null)
            {
                boundJet.ToggleGear();
            }
        }

        private void HandleCameraPerformed(InputAction.CallbackContext ctx)
        {
            OnCameraToggleRequested?.Invoke();
        }

        private void HandleFirePerformed(InputAction.CallbackContext ctx)
        {
            OnFirePressed?.Invoke();
        }

        private void HandleMissilePerformed(InputAction.CallbackContext ctx)
        {
            OnMissilePressed?.Invoke();
        }

        private void HandleToggleMouseAim(InputAction.CallbackContext ctx)
        {
            SetMouseAimEnabled(!mouseAimEnabled);
        }
    }
}
