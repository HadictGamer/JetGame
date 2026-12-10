using UnityEngine;

namespace JetCombat.Input
{
    public enum SerialAxis
    {
        Roll,
        Pitch,
        Yaw,
        Throttle
    }

    public enum SerialThrottleMode
    {
        AbsolutePot,
        IncrementalStick
    }

    public enum PointerStickPreference
    {
        SecondThumbStickOrHat,
        MainStick
    }

    public enum FlightAxisAction
    {
        Pitch,
        Roll,
        Yaw,
        Throttle,
        PointerX,
        PointerY
    }

    public enum JoystickButtonAction
    {
        Airbrake,
        FlapsUp,
        FlapsDown,
        Gear,
        Fire,
        SecondaryWeapon,
        Flare,
        Chaff
    }

    [System.Serializable]
    public sealed class JoystickAxisMapping
    {
        public string controlPath = string.Empty;
        public float min = -1f;
        public float max = 1f;
        public float center;
        public bool calibrated;
        public bool useSerial;
        public SerialAxis serialAxis;
        [Range(0f, 0.5f)] public float deadZone = 0.08f;
        [Min(0.01f)] public float sensitivity = 1f;
        [Range(0f, 1f)] public float expo;
        public bool invert;
        public AnimationCurve responseCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
    }

    [System.Serializable]
    public sealed class JoystickButtonMapping
    {
        public JoystickButtonAction action;
        public string controlPath = string.Empty;
    }

    [CreateAssetMenu(fileName = "JoystickFlightInputData", menuName = "Jet Combat/Joystick Flight Input")]
    public sealed class JoystickFlightInputData : ScriptableObject
    {
        [Header("Control paths appear in the F7 device panel")]
        public JoystickAxisMapping pitch = new JoystickAxisMapping { invert = true, useSerial = true, serialAxis = SerialAxis.Pitch };
        public JoystickAxisMapping roll = new JoystickAxisMapping { useSerial = true, serialAxis = SerialAxis.Roll };
        public JoystickAxisMapping yaw = new JoystickAxisMapping { useSerial = true, serialAxis = SerialAxis.Yaw };
        public JoystickAxisMapping throttle = new JoystickAxisMapping { useSerial = true, serialAxis = SerialAxis.Throttle };
        public JoystickAxisMapping pointerX = new JoystickAxisMapping();
        public JoystickAxisMapping pointerY = new JoystickAxisMapping();
        [Header("Manual targeting pointer")]
        public PointerStickPreference pointerStick = PointerStickPreference.SecondThumbStickOrHat;
        [Min(0f)] public float pointerSpeedPixelsPerSecond = 500f;
        [Range(0f, 0.5f)] public float pointerDeadZone = 0.08f;
        [Min(0f)] public float throttleRatePerSecond = 0.35f;
        [Header("Arduino Uno serial input")]
        public bool serialEnabled = true;
        public bool serialAutoDetectPort = true;
        public string serialPort = "COM3";
        [Min(1200)] public int serialBaudRate = 115200;
        [Min(0.25f)] public float serialReconnectSeconds = 2f;
        public SerialThrottleMode serialThrottleMode = SerialThrottleMode.IncrementalStick;
        [Min(0f)] public float serialThrottleRatePerSecond = 0.35f;
        public JoystickButtonMapping[] buttons =
        {
            new JoystickButtonMapping { action = JoystickButtonAction.Airbrake },
            new JoystickButtonMapping { action = JoystickButtonAction.FlapsUp },
            new JoystickButtonMapping { action = JoystickButtonAction.FlapsDown },
            new JoystickButtonMapping { action = JoystickButtonAction.Gear },
            new JoystickButtonMapping { action = JoystickButtonAction.Fire },
            new JoystickButtonMapping { action = JoystickButtonAction.SecondaryWeapon },
            new JoystickButtonMapping { action = JoystickButtonAction.Flare },
            new JoystickButtonMapping { action = JoystickButtonAction.Chaff }
        };
    }
}
