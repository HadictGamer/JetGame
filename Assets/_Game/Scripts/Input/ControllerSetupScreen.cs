using System;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace JetCombat.Input
{
    /// <summary>Runtime controller calibration and axis binding screen.</summary>
    public sealed class ControllerSetupScreen : MonoBehaviour
    {
        private sealed class AxisRow
        {
            public FlightAxisAction action;
            public TMP_Text bindText;
            public TMP_Text valueText;
            public RectTransform valueFill;
            public Toggle invertToggle;
        }

        private static readonly FlightAxisAction[] Actions =
        {
            FlightAxisAction.Pitch, FlightAxisAction.Roll, FlightAxisAction.Yaw,
            FlightAxisAction.Throttle, FlightAxisAction.PointerX, FlightAxisAction.PointerY
        };

        private readonly AxisRow[] rows = new AxisRow[6];
        private CombinedFlightInput input;
        private Action closeAction;
        private TMP_Text deviceText;
        private TMP_Text statusText;
        private int bindingIndex = -1;
        private float[] bindBaseline;
        private float refreshTimer;
        private int bindingDeviceId = -1;
        private GameObject firstBindButton;
        public GameObject FirstSelectedObject => firstBindButton;

        public void Initialize(CombinedFlightInput combinedInput, Action onClose)
        {
            input = combinedInput;
            closeAction = onClose;
            Build();
            RefreshRows();
        }

        private void Build()
        {
            Image backdrop = gameObject.GetComponent<Image>();
            if (backdrop == null) backdrop = gameObject.AddComponent<Image>();
            backdrop.color = new Color(0.025f, 0.045f, 0.075f, 0.97f);
            backdrop.raycastTarget = true;

            AddLabel("ControllerSetupTitle", "CONTROLLER SETUP", 52f, new Vector2(0f, 430f), new Vector2(1000f, 80f), FontStyles.Bold);
            deviceText = AddLabel("DetectedDevice", "DEVICE: NONE", 22f, new Vector2(0f, 355f), new Vector2(1000f, 42f), FontStyles.Normal);
            AddLabel("ControllerSetupHint", "Select Bind, then move the control you want to assign.", 20f,
                new Vector2(0f, 305f), new Vector2(1100f, 40f), FontStyles.Normal, new Color(0.67f, 0.76f, 0.86f));

            for (int i = 0; i < Actions.Length; i++) CreateRow(i);

            statusText = AddLabel("SetupStatus", "Move a control to bind it.", 20f,
                new Vector2(0f, -310f), new Vector2(1100f, 42f), FontStyles.Normal, new Color(0.75f, 0.86f, 0.94f));
            CreateButton("ResetCalibrationButton", "Reset Calibration", new Vector2(-150f, -390f), new Vector2(280f, 60f),
                () => input?.ResetCalibration());
            CreateButton("CalibrateButton", "Calibrate", new Vector2(-430f, -390f), new Vector2(240f, 60f),
                BeginCalibration);
            CreateButton("CloseSetupButton", "Back", new Vector2(180f, -390f), new Vector2(240f, 60f),
                () => closeAction?.Invoke());
        }

        private void CreateRow(int index)
        {
            FlightAxisAction action = Actions[index];
            float y = 220f - index * 78f;
            GameObject rowObject = new GameObject(action + "Row", typeof(RectTransform), typeof(Image));
            rowObject.transform.SetParent(transform, false);
            RectTransform rowRect = (RectTransform)rowObject.transform;
            rowRect.anchorMin = rowRect.anchorMax = new Vector2(0.5f, 0.5f);
            rowRect.pivot = new Vector2(0.5f, 0.5f);
            rowRect.anchoredPosition = new Vector2(0f, y);
            rowRect.sizeDelta = new Vector2(1160f, 66f);
            rowObject.GetComponent<Image>().color = index % 2 == 0
                ? new Color(0.08f, 0.13f, 0.19f, 0.95f)
                : new Color(0.06f, 0.10f, 0.16f, 0.95f);

            AddLabel(action + "Label", action.ToString().ToUpperInvariant(), 20f,
                new Vector2(-430f, y), new Vector2(210f, 44f), FontStyles.Bold);

            GameObject bar = new GameObject(action + "ValueBar", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(transform, false);
            RectTransform barRect = (RectTransform)bar.transform;
            barRect.anchorMin = barRect.anchorMax = new Vector2(0.5f, 0.5f);
            barRect.sizeDelta = new Vector2(360f, 18f);
            barRect.anchoredPosition = new Vector2(20f, y);
            bar.GetComponent<Image>().color = new Color(0.02f, 0.035f, 0.05f, 1f);
            GameObject fill = new GameObject(action + "ValueFill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(bar.transform, false);
            RectTransform fillRect = (RectTransform)fill.transform;
            fillRect.anchorMin = fillRect.anchorMax = new Vector2(0.5f, 0.5f);
            fillRect.sizeDelta = new Vector2(0f, 18f);
            fill.GetComponent<Image>().color = new Color(0.12f, 0.78f, 0.9f, 1f);
            GameObject center = new GameObject("CenterMark", typeof(RectTransform), typeof(Image));
            center.transform.SetParent(bar.transform, false);
            RectTransform centerRect = (RectTransform)center.transform;
            centerRect.anchorMin = centerRect.anchorMax = new Vector2(0.5f, 0.5f);
            centerRect.sizeDelta = new Vector2(2f, 24f);
            center.GetComponent<Image>().color = new Color(0.82f, 0.91f, 0.96f, 0.8f);

            TMP_Text valueText = AddLabel(action + "ValueText", "0.00", 18f,
                new Vector2(255f, y), new Vector2(80f, 36f), FontStyles.Bold);
            GameObject bindButton = CreateButton(action + "BindButton", "BIND", new Vector2(370f, y),
                new Vector2(170f, 52f), () => BeginBinding(index));
            if (index == 0) firstBindButton = bindButton;
            TMP_Text bindText = bindButton.GetComponentInChildren<TMP_Text>();
            Toggle invert = CreateInvertToggle(action + "Invert", new Vector2(520f, y), action);

            rows[index] = new AxisRow
            {
                action = action,
                bindText = bindText,
                valueText = valueText,
                valueFill = fillRect,
                invertToggle = invert
            };
        }

        private Toggle CreateInvertToggle(string name, Vector2 position, FlightAxisAction action)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(Toggle));
            root.transform.SetParent(transform, false);
            RectTransform rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.sizeDelta = new Vector2(145f, 42f);
            rootRect.anchoredPosition = position;

            GameObject background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(root.transform, false);
            RectTransform bgRect = (RectTransform)background.transform;
            bgRect.anchorMin = new Vector2(0f, 0.5f);
            bgRect.anchorMax = new Vector2(0f, 0.5f);
            bgRect.sizeDelta = new Vector2(24f, 24f);
            bgRect.anchoredPosition = new Vector2(12f, 0f);
            Image bgImage = background.GetComponent<Image>();
            bgImage.color = new Color(0.14f, 0.22f, 0.31f, 1f);

            GameObject check = new GameObject("Checkmark", typeof(RectTransform), typeof(Image));
            check.transform.SetParent(background.transform, false);
            RectTransform checkRect = (RectTransform)check.transform;
            checkRect.anchorMin = Vector2.zero;
            checkRect.anchorMax = Vector2.one;
            checkRect.offsetMin = new Vector2(5f, 5f);
            checkRect.offsetMax = new Vector2(-5f, -5f);
            check.GetComponent<Image>().color = new Color(0.2f, 0.85f, 0.95f, 1f);

            TMP_Text label = AddLabel(name + "Label", "INVERT", 17f,
                position + new Vector2(54f, 0f), new Vector2(100f, 34f), FontStyles.Bold);
            label.alignment = TextAlignmentOptions.MidlineLeft;

            Toggle toggle = root.GetComponent<Toggle>();
            toggle.targetGraphic = bgImage;
            toggle.graphic = check.GetComponent<Image>();
            JoystickAxisMapping mapping = GetMapping(action);
            toggle.isOn = mapping != null && mapping.invert;
            toggle.onValueChanged.AddListener(value => input?.SetInvert(action, value));
            return toggle;
        }

        private JoystickAxisMapping GetMapping(FlightAxisAction action)
        {
            if (input == null || input.Settings == null) return null;
            return action switch
            {
                FlightAxisAction.Pitch => input.Settings.pitch,
                FlightAxisAction.Roll => input.Settings.roll,
                FlightAxisAction.Yaw => input.Settings.yaw,
                FlightAxisAction.Throttle => input.Settings.throttle,
                FlightAxisAction.PointerX => input.Settings.pointerX,
                FlightAxisAction.PointerY => input.Settings.pointerY,
                _ => null
            };
        }

        private void BeginBinding(int rowIndex)
        {
            if (input == null || input.AxisControlCount == 0)
            {
                if (statusText != null) statusText.text = "Connect a joystick or Arduino controller first.";
                return;
            }
            bindingIndex = rowIndex;
            bindingDeviceId = input.DetectedDeviceId;
            bindBaseline = new float[input.AxisControlCount];
            for (int i = 0; i < bindBaseline.Length; i++) bindBaseline[i] = input.GetAxisRawValue(i);
            rows[rowIndex].bindText.text = "MOVE AXIS";
            statusText.text = "Move one axis now; the strongest movement will bind.";
        }

        private void Update()
        {
            if (input == null) return;
            if (input.IsGuidedCalibrating)
            {
                if (input.IsGuidedCalibrationCentrePending)
                {
                    if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
                    {
                        input.ConfirmGuidedCalibrationCentre();
                        statusText.text = "Move the stick through every extreme for 5 seconds.";
                    }
                }
                else
                {
                    statusText.text = "Move through all extremes: " + input.GuidedCalibrationSecondsRemaining.ToString("0.0") + "s";
                }
            }
            if (bindingIndex >= 0)
            {
                if (bindBaseline == null || bindBaseline.Length != input.AxisControlCount || bindingDeviceId != input.DetectedDeviceId)
                {
                    CancelBinding("Controller changed. Press Bind again.");
                }
                else
                {
                    int bestIndex = -1;
                    float bestDelta = 0f;
                    for (int i = 0; i < bindBaseline.Length; i++)
                    {
                        float delta = Mathf.Abs(input.GetAxisRawValue(i) - bindBaseline[i]);
                        if (delta > bestDelta) { bestDelta = delta; bestIndex = i; }
                    }
                    if (bestIndex >= 0 && bestDelta >= input.GetBindMovementThreshold(bestIndex))
                    {
                        FlightAxisAction action = Actions[bindingIndex];
                        if (input.TryBindAxis(action, bestIndex))
                        {
                            rows[bindingIndex].bindText.text = "BOUND";
                            statusText.text = action + " bound to " + input.GetAxisDisplayName(bestIndex) + ".";
                            bindingIndex = -1;
                            bindingDeviceId = -1;
                            bindBaseline = null;
                            RefreshRows();
                        }
                    }
                }
            }

            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer > 0f) return;
            refreshTimer = 0.05f;
            if (deviceText != null) deviceText.text = "DEVICE: " + input.DetectedDeviceName;
            for (int i = 0; i < rows.Length; i++)
            {
                AxisRow row = rows[i];
                if (row == null) continue;
                float value = input.GetMappedValue(row.action);
                float half = 180f;
                row.valueFill.sizeDelta = new Vector2(Mathf.Abs(value) * half, 18f);
                row.valueFill.anchoredPosition = new Vector2(value * half * 0.5f, 0f);
                float raw = input.GetMappedRawValue(row.action);
                row.valueText.text = "N " + value.ToString("+0.00;-0.00;0.00") + "  R " + raw.ToString("0.000");
            }
        }

        private void BeginCalibration()
        {
            if (input == null) return;
            CancelBinding("Calibration started.");
            input.BeginGuidedCalibration();
            statusText.text = "Centre the stick, then press Enter.";
        }

        private void CancelBinding(string message)
        {
            if (bindingIndex >= 0 && rows[bindingIndex] != null) rows[bindingIndex].bindText.text = "BIND";
            bindingIndex = -1;
            bindingDeviceId = -1;
            bindBaseline = null;
            if (statusText != null) statusText.text = message;
        }

        private void RefreshRows()
        {
            if (input == null) return;
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] == null) continue;
                JoystickAxisMapping mapping = GetMapping(rows[i].action);
                rows[i].invertToggle.SetIsOnWithoutNotify(mapping != null && mapping.invert);
                rows[i].bindText.text = mapping != null && !string.IsNullOrEmpty(mapping.controlPath) ? "REBIND" : "BIND";
            }
        }

        private TMP_Text AddLabel(string name, string text, float fontSize, Vector2 position, Vector2 size,
            FontStyles style, Color? color = null)
        {
            GameObject labelObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(transform, false);
            RectTransform rect = (RectTransform)labelObject.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            TMP_Text label = labelObject.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = fontSize;
            label.fontStyle = style;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color ?? Color.white;
            label.raycastTarget = false;
            return label;
        }

        private GameObject CreateButton(string name, string label, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction callback)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(transform, false);
            RectTransform rect = (RectTransform)buttonObject.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.12f, 0.24f, 0.37f, 1f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(0.68f, 0.9f, 1f, 1f),
                pressedColor = new Color(0.6f, 0.8f, 0.92f, 1f),
                selectedColor = new Color(0.75f, 0.91f, 1f, 1f),
                disabledColor = new Color(0.3f, 0.35f, 0.4f, 0.6f),
                colorMultiplier = 1f,
                fadeDuration = 0.1f
            };
            button.onClick.AddListener(callback);
            TMP_Text buttonLabel = AddLabel(name + "Text", label, 18f, Vector2.zero, size, FontStyles.Bold);
            buttonLabel.transform.SetParent(buttonObject.transform, false);
            RectTransform textRect = (RectTransform)buttonLabel.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            return buttonObject;
        }
    }
}
