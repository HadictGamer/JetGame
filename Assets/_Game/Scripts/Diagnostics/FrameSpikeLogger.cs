using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using TMPro;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using Debug = UnityEngine.Debug;

namespace JetCombat.Diagnostics
{
    public enum SpikeSystemId
    {
        Flight = 0,
        Camera = 1,
        HUD = 2,
        Vapour = 3,
        Boom = 4,
        Audio = 5,
        Gear = 6,
        Flaps = 7,
        Afterburner = 8,
        Count = 9
    }

    /// <summary>
    /// Allocation-free spike logger toggled with F10. Logs frames > 40 ms to Application.persistentDataPath/spikes.txt.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class FrameSpikeLogger : MonoBehaviour
    {
        private struct KeyTrack
        {
            public Key Key;
            public string Label;
            public float LastPressedTime;
        }

        [SerializeField] private float spikeThresholdMs = 40f;
        [SerializeField] private float inputWindowSeconds = 0.5f;
        [SerializeField] private bool startEnabled = true;
        [SerializeField] private TMP_Text hudPathText;

        private static readonly long[] systemTicks = new long[(int)SpikeSystemId.Count];
        private static readonly string[] systemNames =
        {
            "Flight", "Camera", "HUD", "Vapour", "Boom", "Audio", "Gear", "Flaps", "Afterburner"
        };

        public static bool IsEnabled { get; private set; }

        private readonly StringBuilder sb = new StringBuilder(512);
        private readonly char[] charBuffer = new char[1024];
        private readonly KeyTrack[] trackedKeys =
        {
            new KeyTrack { Key = Key.W, Label = "W" },
            new KeyTrack { Key = Key.S, Label = "S" },
            new KeyTrack { Key = Key.A, Label = "A" },
            new KeyTrack { Key = Key.D, Label = "D" },
            new KeyTrack { Key = Key.Q, Label = "Q" },
            new KeyTrack { Key = Key.E, Label = "E" },
            new KeyTrack { Key = Key.LeftShift, Label = "Shift" },
            new KeyTrack { Key = Key.LeftCtrl, Label = "Ctrl" },
            new KeyTrack { Key = Key.Space, Label = "Space" },
            new KeyTrack { Key = Key.F, Label = "F" },
            new KeyTrack { Key = Key.G, Label = "G" },
            new KeyTrack { Key = Key.V, Label = "V" },
            new KeyTrack { Key = Key.T, Label = "T" },
            new KeyTrack { Key = Key.N, Label = "N" },
            new KeyTrack { Key = Key.C, Label = "C" },
            new KeyTrack { Key = Key.Z, Label = "Z" },
            new KeyTrack { Key = Key.LeftBracket, Label = "[" },
            new KeyTrack { Key = Key.RightBracket, Label = "]" },
            new KeyTrack { Key = Key.Tab, Label = "Tab" },
            new KeyTrack { Key = Key.M, Label = "M" }
        };

        private ProfilerRecorder physicsRecorder;
        private StreamWriter writer;
        private string logFilePath;
        private long prevGcMem;
        private int prevGcCount;
        private bool startupLogged;
        private readonly double ticksToMs = 1000.0 / Stopwatch.Frequency;

        public static long Begin()
        {
            return IsEnabled ? Stopwatch.GetTimestamp() : 0L;
        }

        public static void End(SpikeSystemId id, long startTicks)
        {
            if (!IsEnabled || startTicks == 0L) return;
            systemTicks[(int)id] += Stopwatch.GetTimestamp() - startTicks;
        }

        private void Awake()
        {
            IsEnabled = startEnabled;
            logFilePath = Path.Combine(Application.persistentDataPath, "spikes.txt");
            physicsRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Physics, "Physics.Processing", 1);
            prevGcMem = GC.GetTotalMemory(false);
            prevGcCount = GetTotalGcCount();

            for (int i = 0; i < trackedKeys.Length; i++)
            {
                trackedKeys[i].LastPressedTime = -999f;
            }

            if (IsEnabled)
            {
                OpenWriter();
            }
        }

        private void Start()
        {
            if (!startupLogged)
            {
                startupLogged = true;
                Debug.Log($"[FrameSpikeLogger] Spike log path: {logFilePath} (Toggle with F10, Enabled={IsEnabled})");
                UpdateHudPathText();
            }
        }

        private void UpdateHudPathText()
        {
            if (hudPathText == null) return;
            sb.Clear();
            sb.Append("SPIKE LOG [F10: ").Append(IsEnabled ? "ON" : "OFF").Append("]: ").Append(logFilePath);
            hudPathText.SetText(sb);
        }

        private void OnDestroy()
        {
            CloseWriter();
            if (physicsRecorder.Valid) physicsRecorder.Dispose();
        }

        private void OpenWriter()
        {
            if (writer != null) return;
            try
            {
                var fs = new FileStream(logFilePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                writer = new StreamWriter(fs, Encoding.UTF8, 4096);
            }
            catch (IOException)
            {
                writer = null;
            }
        }

        private void CloseWriter()
        {
            if (writer != null)
            {
                writer.Flush();
                writer.Close();
                writer.Dispose();
                writer = null;
            }
        }

        private static int GetTotalGcCount()
        {
            return GC.CollectionCount(0) + GC.CollectionCount(1) + GC.CollectionCount(2);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f10Key.wasPressedThisFrame)
            {
                IsEnabled = !IsEnabled;
                if (IsEnabled) OpenWriter();
                else CloseWriter();
                UpdateHudPathText();
            }

            if (!IsEnabled) return;

            float now = Time.unscaledTime;
            if (kb != null)
            {
                for (int i = 0; i < trackedKeys.Length; i++)
                {
                    if (kb[trackedKeys[i].Key].isPressed)
                    {
                        trackedKeys[i].LastPressedTime = now;
                    }
                }
            }
        }

        private void LateUpdate()
        {
            if (!IsEnabled)
            {
                ClearSystemTicks();
                return;
            }

            float frameMs = Time.unscaledDeltaTime * 1000f;
            long curGcMem = GC.GetTotalMemory(false);
            int curGcCount = GetTotalGcCount();
            long gcMemDelta = curGcMem - prevGcMem;
            int gcCountDelta = curGcCount - prevGcCount;
            prevGcMem = curGcMem;
            prevGcCount = curGcCount;

            if (frameMs > spikeThresholdMs && writer != null)
            {
                double physicsMs = physicsRecorder.Valid ? physicsRecorder.LastValue * 1e-6 : 0.0;
                WriteSpikeLine(frameMs, gcMemDelta, gcCountDelta, physicsMs);
            }

            ClearSystemTicks();
        }

        private void WriteSpikeLine(float frameMs, long gcMemDelta, int gcCountDelta, double physicsMs)
        {
            sb.Clear();
            sb.Append("t=").Append(Time.unscaledTime.ToString("0.00"))
              .Append("s | frame=").Append(frameMs.ToString("0.00")).Append("ms")
              .Append(" | gcMemDelta=").Append(gcMemDelta).Append("B")
              .Append(" | gcCountDelta=").Append(gcCountDelta)
              .Append(" | phys=").Append(physicsMs.ToString("0.00")).Append("ms | keys=[");

            float now = Time.unscaledTime;
            bool firstKey = true;
            for (int i = 0; i < trackedKeys.Length; i++)
            {
                if (now - trackedKeys[i].LastPressedTime <= inputWindowSeconds)
                {
                    if (!firstKey) sb.Append(',');
                    sb.Append(trackedKeys[i].Label);
                    firstKey = false;
                }
            }

            var gp = Gamepad.current;
            if (gp != null)
            {
                if (gp.buttonSouth.isPressed) AppendKey(ref firstKey, "GP_A");
                if (gp.buttonEast.isPressed) AppendKey(ref firstKey, "GP_B");
                if (gp.buttonWest.isPressed) AppendKey(ref firstKey, "GP_X");
                if (gp.buttonNorth.isPressed) AppendKey(ref firstKey, "GP_Y");
                if (gp.leftShoulder.isPressed) AppendKey(ref firstKey, "GP_LB");
                if (gp.rightShoulder.isPressed) AppendKey(ref firstKey, "GP_RB");
                if (gp.leftStick.ReadValue().sqrMagnitude > 0.04f) AppendKey(ref firstKey, "GP_LS");
                if (gp.rightTrigger.ReadValue() > 0.1f) AppendKey(ref firstKey, "GP_RT");
            }

            sb.Append("] | sysMs={");
            for (int i = 0; i < (int)SpikeSystemId.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                double ms = systemTicks[i] * ticksToMs;
                sb.Append(systemNames[i]).Append(':').Append(ms.ToString("0.000"));
            }
            sb.AppendLine("}");

            int len = Mathf.Min(sb.Length, charBuffer.Length);
            sb.CopyTo(0, charBuffer, 0, len);
            writer.Write(charBuffer, 0, len);
            writer.Flush();
        }

        private void AppendKey(ref bool firstKey, string label)
        {
            if (!firstKey) sb.Append(',');
            sb.Append(label);
            firstKey = false;
        }

        private static void ClearSystemTicks()
        {
            for (int i = 0; i < systemTicks.Length; i++)
            {
                systemTicks[i] = 0L;
            }
        }
    }
}
