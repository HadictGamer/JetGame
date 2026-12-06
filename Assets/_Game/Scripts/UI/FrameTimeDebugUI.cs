using System.Text;
using JetCombat.Camera;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JetCombat.UI
{
    /// <summary>
    /// Debug overlay toggled with F1 that displays smoothed frame time (ms), FPS, VSync, and camera smoothing state.
    /// Zero per-frame allocations.
    /// </summary>
    public class FrameTimeDebugUI : MonoBehaviour
    {
        [SerializeField] private JetCameraController cameraController;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text frameTimeText;
        [SerializeField] private bool startVisible;

        private readonly StringBuilder sb = new StringBuilder(96);
        private float smoothedDeltaTime = 0.0166f;
        private float refreshTimer;
        private bool isVisible;

        private void Awake()
        {
            isVisible = startVisible;
            if (panelRoot != null)
            {
                panelRoot.SetActive(isVisible);
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            {
                Toggle();
            }

            if (!isVisible || frameTimeText == null) return;

            float dt = Time.unscaledDeltaTime;
            smoothedDeltaTime = Mathf.Lerp(smoothedDeltaTime, dt, 0.1f);

            refreshTimer -= dt;
            if (refreshTimer > 0f) return;
            refreshTimer = 0.1f;

            float ms = smoothedDeltaTime * 1000f;
            float fps = smoothedDeltaTime > 0.0001f ? 1f / smoothedDeltaTime : 0f;

            sb.Clear();
            sb.Append("FRAME: ").Append(ms.ToString("0.00")).Append(" ms (")
              .Append(Mathf.RoundToInt(fps)).Append(" FPS) | VSYNC: ")
              .Append(QualitySettings.vSyncCount).Append(" | CamSmooth [F2]: ")
              .Append(cameraController != null ? (cameraController.CameraSmoothingEnabled ? "ON" : "OFF") : "N/A");
            frameTimeText.SetText(sb);
        }

        public void Toggle()
        {
            isVisible = !isVisible;
            refreshTimer = 0f;
            if (panelRoot != null)
            {
                panelRoot.SetActive(isVisible);
            }
        }
    }
}
