using System;
using JetCombat.Flight;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JetCombat.Input
{
    /// <summary>
    /// Reads player input from the Input System and forwards flight commands to FlightController.
    /// </summary>
    [RequireComponent(typeof(FlightController))]
    public class PlayerJetInput : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private bool invertPitch;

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

        private bool flapsDeployed;

        public event Action OnCameraToggleRequested;
        public event Action OnFirePressed;
        public event Action OnMissilePressed;

        private void Awake()
        {
            flightController = GetComponent<FlightController>();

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
        }

        private void OnEnable()
        {
            if (flightMap == null) return;

            flapsAction.performed += HandleFlapsPerformed;
            gearAction.performed += HandleGearPerformed;
            cameraAction.performed += HandleCameraPerformed;
            fireAction.performed += HandleFirePerformed;
            missileAction.performed += HandleMissilePerformed;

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

            flightMap.Disable();
        }

        private void Update()
        {
            if (flightMap == null) return;

            float pitch = pitchAction.ReadValue<float>();
            if (invertPitch) pitch = -pitch;

            FlightControlInput controlInput = new FlightControlInput
            {
                Pitch = pitch,
                Roll = rollAction.ReadValue<float>(),
                Yaw = yawAction.ReadValue<float>(),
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
    }
}
