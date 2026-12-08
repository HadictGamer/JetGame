using System;
using JetCombat.Flight;
using JetCombat.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JetCombat.Input
{
    /// <summary>
    /// Reads local player input from the Input System and forwards flight commands to the bound FlightController.
    /// Lives on the local client rig rather than the jet prefab so remote/AI jets never read local input.
    /// </summary>
    [DefaultExecutionOrder(-20)]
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
        private InputAction cycleSecondaryAction;
        private InputAction deployFlareAction;
        private InputAction lookAction;
        private InputAction pointerPositionAction;
        private InputAction toggleMouseAimAction;

        private FlapSetting requestedFlaps = FlapSetting.Up;
        private bool afterburnerToggled;
        private bool suppressMouseAim;
        private bool inputBlocked;
        private float smoothedPitch;
        private float smoothedRoll;
        private float smoothedYaw;
        private HardpointController[] hardpoints = Array.Empty<HardpointController>();
        private Rigidbody boundRb;
        private MissileSeeker boundSeeker;
        private FlareDispenser boundFlares;
        private HardpointWeaponType selectedSecondaryType = HardpointWeaponType.Empty;
        private int lastFiredHardpointIndex = -1;

        public HardpointWeaponType SelectedSecondaryType => selectedSecondaryType;

        public int GetRemainingSecondaryCount(HardpointWeaponType type)
        {
            int total = 0;
            for (int i = 0; i < hardpoints.Length; i++)
            {
                if (hardpoints[i] != null && hardpoints[i].WeaponType == type)
                {
                    total += hardpoints[i].RemainingOrdnance;
                }
            }
            return total;
        }

        public bool MouseAimEnabled => mouseAimEnabled;
        public bool IsFireHeld => !inputBlocked && fireAction != null && fireAction.IsPressed();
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
            cycleSecondaryAction = flightMap.FindAction("CycleSecondary", false);
            deployFlareAction = flightMap.FindAction("DeployFlare", false);
            lookAction = flightMap.FindAction("Look", false);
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
            if (cycleSecondaryAction != null) cycleSecondaryAction.performed += HandleCycleSecondaryPerformed;
            if (deployFlareAction != null) deployFlareAction.performed += HandleDeployFlarePerformed;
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
            if (cycleSecondaryAction != null) cycleSecondaryAction.performed -= HandleCycleSecondaryPerformed;
            if (deployFlareAction != null) deployFlareAction.performed -= HandleDeployFlarePerformed;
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
            boundRb = jet != null ? jet.GetComponent<Rigidbody>() : null;
            boundSeeker = jet != null ? jet.GetComponent<MissileSeeker>() : null;
            boundFlares = jet != null ? jet.GetComponent<FlareDispenser>() : null;
            aimCamera = cameraForAim;
            requestedFlaps = jet != null ? jet.CurrentFlapSetting : FlapSetting.Up;
            hardpoints = jet != null ? jet.GetComponentsInChildren<HardpointController>(true) : Array.Empty<HardpointController>();
            SelectFirstAvailableSecondary();
            UpdateSeekerActiveState();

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
            boundRb = null;
            if (boundSeeker != null) boundSeeker.SetSeekerActive(false);
            boundSeeker = null;
            boundFlares = null;
            aimCamera = null;
            hardpoints = Array.Empty<HardpointController>();
            selectedSecondaryType = HardpointWeaponType.Empty;
            lastFiredHardpointIndex = -1;
        }

        private void UpdateSeekerActiveState()
        {
            if (boundSeeker == null) return;
            HardpointController sample = FindNextHardpointForType(selectedSecondaryType);
            bool isMissile = sample != null && sample.IsHeatSeekingMissile;
            if (isMissile && sample.SlotMissileData != null)
            {
                boundSeeker.SetMissileData(sample.SlotMissileData);
            }
            boundSeeker.SetSeekerActive(isMissile);
        }

        private void SelectFirstAvailableSecondary()
        {
            selectedSecondaryType = HardpointWeaponType.Empty;
            lastFiredHardpointIndex = -1;
            for (int i = 0; i < hardpoints.Length; i++)
            {
                if (hardpoints[i] != null && hardpoints[i].CanFireSecondary)
                {
                    selectedSecondaryType = hardpoints[i].WeaponType;
                    return;
                }
            }
        }

        private HardpointController FindNextHardpointForType(HardpointWeaponType type)
        {
            if (type == HardpointWeaponType.Empty || hardpoints.Length == 0) return null;

            bool preferOppositeSide = lastFiredHardpointIndex >= 0;
            bool lastWasRight = preferOppositeSide && (lastFiredHardpointIndex % 2) == 0;

            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < hardpoints.Length; i++)
                {
                    var hp = hardpoints[i];
                    if (hp == null || hp.WeaponType != type || !hp.CanFireSecondary) continue;
                    bool isRight = (hp.HardpointIndex % 2) == 0;
                    if (pass == 0 && preferOppositeSide && isRight == lastWasRight) continue;
                    return hp;
                }
            }
            return null;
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
            if (mouseAimEnabled && mouseAimController != null)
            {
                mouseAimController.ResetAimMarker();
            }
            OnMouseAimChanged?.Invoke(mouseAimEnabled);
        }

        private Vector2 pendingMouseDelta;

        private void Update()
        {
            if (flightMap == null || boundJet == null || inputBlocked) return;

            if (mouseAimEnabled && !suppressMouseAim && lookAction != null)
            {
                pendingMouseDelta += lookAction.ReadValue<Vector2>();
            }
            else
            {
                pendingMouseDelta = Vector2.zero;
            }
        }

        private void FixedUpdate()
        {
            if (flightMap == null || boundJet == null || inputBlocked) return;

            float dt = Time.fixedDeltaTime;
            float keyPitch = pitchAction.ReadValue<float>();
            if (invertPitch) keyPitch = -keyPitch;
            float keyRoll = rollAction.ReadValue<float>();
            float keyYaw = yawAction.ReadValue<float>();

            float rampRate = stickInputRampTime > 0.001f ? dt / stickInputRampTime : 100f;
            smoothedPitch = Mathf.MoveTowards(smoothedPitch, keyPitch, rampRate);
            smoothedRoll = Mathf.MoveTowards(smoothedRoll, keyRoll, rampRate);
            smoothedYaw = Mathf.MoveTowards(smoothedYaw, keyYaw, rampRate);

            float outPitch = smoothedPitch;
            float outRoll = smoothedRoll;
            float outYaw = smoothedYaw;

            if (mouseAimEnabled && !suppressMouseAim && mouseAimController != null && aimCamera != null)
            {
                Vector2 delta = pendingMouseDelta;
                pendingMouseDelta = Vector2.zero;
                mouseAimController.ComputeSteering(boundJet, boundRb, delta, aimCamera, dt, out float mPitch, out float mRoll, out float mYaw);

                if (Mathf.Abs(keyPitch) < 0.05f) outPitch = mPitch;
                if (Mathf.Abs(keyRoll) < 0.05f) outRoll = mRoll;
                if (Mathf.Abs(keyYaw) < 0.05f) outYaw = mYaw;
            }

            FlightControlInput controlInput = new FlightControlInput
            {
                Pitch = outPitch,
                Roll = outRoll,
                Yaw = outYaw,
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
            if (inputBlocked || boundJet == null || hardpoints.Length == 0)
            {
                Debug.Log("Secondary: none");
                OnMissilePressed?.Invoke();
                return;
            }

            HardpointController hp = FindNextHardpointForType(selectedSecondaryType);
            if (hp == null)
            {
                SelectFirstAvailableSecondary();
                hp = FindNextHardpointForType(selectedSecondaryType);
            }

            if (hp == null)
            {
                UpdateSeekerActiveState();
                Debug.Log("Secondary: none");
                OnMissilePressed?.Invoke();
                return;
            }

            Vector3 jetVel = boundRb != null ? boundRb.linearVelocity : Vector3.zero;
            HeatSource locked = (hp.IsHeatSeekingMissile && boundSeeker != null && boundSeeker.HasLock)
                ? boundSeeker.LockedTarget
                : null;
            if (hp.TryFireOrdnance(jetVel, locked))
            {
                lastFiredHardpointIndex = hp.HardpointIndex;
                Debug.Log($"Secondary: fired {hp.WeaponType} from {hp.name} (locked={(locked != null ? locked.name : "unguided")})");
                if (FindNextHardpointForType(selectedSecondaryType) == null)
                {
                    SelectFirstAvailableSecondary();
                }
                UpdateSeekerActiveState();
            }
            OnMissilePressed?.Invoke();
        }

        private void HandleDeployFlarePerformed(InputAction.CallbackContext ctx)
        {
            if (inputBlocked || boundFlares == null) return;
            boundFlares.TryDeployFlare();
        }

        private static readonly HardpointWeaponType[] SecondaryTypeCycleOrder =
        {
            HardpointWeaponType.MissileShortRange,
            HardpointWeaponType.MissileLongRange,
            HardpointWeaponType.Bomb,
            HardpointWeaponType.RocketPod,
            HardpointWeaponType.MissilePlaceholder
        };

        private void HandleCycleSecondaryPerformed(InputAction.CallbackContext ctx)
        {
            if (hardpoints.Length == 0) return;

            int curIdx = Array.IndexOf(SecondaryTypeCycleOrder, selectedSecondaryType);
            for (int step = 1; step <= SecondaryTypeCycleOrder.Length; step++)
            {
                var candType = SecondaryTypeCycleOrder[(Mathf.Max(-1, curIdx) + step) % SecondaryTypeCycleOrder.Length];
                if (GetRemainingSecondaryCount(candType) > 0)
                {
                    selectedSecondaryType = candType;
                    lastFiredHardpointIndex = -1;
                    UpdateSeekerActiveState();
                    Debug.Log($"Secondary selected: {candType} (rem={GetRemainingSecondaryCount(candType)})");
                    return;
                }
            }
            selectedSecondaryType = HardpointWeaponType.Empty;
            UpdateSeekerActiveState();
            Debug.Log("Secondary: none");
        }

        private void HandleToggleMouseAim(InputAction.CallbackContext ctx)
        {
            SetMouseAimEnabled(!mouseAimEnabled);
        }
    }
}
