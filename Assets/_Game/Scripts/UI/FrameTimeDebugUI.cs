using JetCombat.Camera;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JetCombat.UI
{
    /// <summary>
    /// Debug overlay toggled with F1 that displays smoothed frame time (ms), FPS, VSync, and camera smoothing state.
    /// </summary>
    public class FrameTimeDebugUI : MonoBehaviour
    {
        [SerializeField] private JetCameraController cameraController;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text frameTimeText;
        [SerializeField] private bool startVisible;

        private float smoothedDeltaTime = 0.0166f;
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
            float ms = smoothedDeltaTime * 1000f;
            float fps = smoothedDeltaTime > 0.0001f ? 1f / smoothedDeltaTime : 0f;
            string camSmooth = cameraController != null ? (cameraController.CameraSmoothingEnabled ? "ON" : "OFF") : "N/A";

            frameTimeText.text = $"FRAME: {ms:0.00} ms ({fps:0} FPS) | VSYNC: {QualitySettings.vSyncCount} | CamSmooth [F2]: {camSmooth}";
        }

        public void Toggle()
        {
            isVisible = !isVisible;
            if (panelRoot != null)
            {
                panelRoot.SetActive(isVisible);
            }
        }
    }
}
