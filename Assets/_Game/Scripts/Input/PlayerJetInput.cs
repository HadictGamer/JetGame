using System;
using JetCombat.Flight;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JetCombat.Input
{
    /// <summary>
    /// Reads player input from the Input System and forwards flight commands to FlightController.
    /// Supports both direct Keyboard/Gamepad control and optional Mouse-Aim steering.
    /// </summary>
    [RequireComponent(typeof(FlightController))]
    public class PlayerJetInput : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private MouseAimController mouseAimController;
        [SerializeField] private bool invertPitch;
        [SerializeField] private bool mouseAimEnabled;

        private FlightController flightController;
        private InputActionMap flightMap;
        private InputAction pitchAction;
        private InputAction rollAction;
        private InputAction yawAction;
        private InputAction throttleAction;
        private InputAction airbrakeAction;
        private InputAction flapsAction;
        private InputAction gearAction;
        private InputAction cameraAction;
        private InputAction fireAction;
        private InputAction missileAction;
        private InputAction pointerPositionAction;
        private InputAction toggleMouseAimAction;

        private bool flapsDeployed;
        private bool suppressMouseAim;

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
            flightController = GetComponent<FlightController>();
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
            airbrakeAction = flightMap.FindAction("Airbrake", true);
            flapsAction = flightMap.FindAction("Flaps", true);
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

            flapsAction.performed += HandleFlapsPerformed;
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

            flapsAction.performed -= HandleFlapsPerformed;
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

        public void SetSuppressMouseAim(bool suppress)
        {
            suppressMouseAim = suppress;
        }

        public void SetMouseAimEnabled(bool enabled)
        {
            if (mouseAimEnabled == enabled) return;
            mouseAimEnabled = enabled;
            OnMouseAimChanged?.Invoke(mouseAimEnabled);
        }

        private void Update()
        {
            if (flightMap == null) return;

            float pitch = pitchAction.ReadValue<float>();
            if (invertPitch) pitch = -pitch;
            float roll = rollAction.ReadValue<float>();
            float yaw = yawAction.ReadValue<float>();

            if (mouseAimEnabled && !suppressMouseAim && mouseAimController != null && pointerPositionAction != null)
            {
                Vector2 pointerPos = pointerPositionAction.ReadValue<Vector2>();
                mouseAimController.ComputeSteering(pointerPos, UnityEngine.Camera.main, out float mPitch, out float mRoll, out float mYaw);

                // Allow keyboard/gamepad stick inputs to override mouse-aim when pressed.
                if (Mathf.Abs(pitch) < 0.05f) pitch = mPitch;
                if (Mathf.Abs(roll) < 0.05f) roll = mRoll;
                if (Mathf.Abs(yaw) < 0.05f) yaw = mYaw;
            }

            FlightControlInput controlInput = new FlightControlInput
            {
                Pitch = pitch,
                Roll = roll,
                Yaw = yaw,
                ThrottleDelta = throttleAction.ReadValue<float>(),
                Airbrake = airbrakeAction.IsPressed(),
                Flaps = flapsDeployed
            };

            flightController.SetControlInput(controlInput);
        }

        private void HandleFlapsPerformed(InputAction.CallbackContext ctx)
        {
            flapsDeployed = !flapsDeployed;
        }

        private void HandleGearPerformed(InputAction.CallbackContext ctx)
        {
            flightController.ToggleGear();
        }

        private void HandleCameraPerformed(InputAction.CallbackContext ctx)
        {
            OnCameraToggleRequested?.Invoke();
        }

        private void HandleFirePerformed(InputAction.CallbackContext ctx)
        {
            OnFirePressed?.Invoke();
            Debug.Log("[Weapon Input] Primary Fire (Space / Gamepad South)");
        }

        private void HandleMissilePerformed(InputAction.CallbackContext ctx)
        {
            OnMissilePressed?.Invoke();
            Debug.Log("[Weapon Input] Missile Launch (F / Gamepad East)");
        }

        private void HandleToggleMouseAim(InputAction.CallbackContext ctx)
        {
            SetMouseAimEnabled(!mouseAimEnabled);
        }
    }
}
