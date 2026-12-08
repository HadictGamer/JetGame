using UnityEngine;

namespace JetCombat.Camera
{
    /// <summary>
    /// Tuning parameters for aircraft Cinemachine cameras.
    /// </summary>
    [CreateAssetMenu(fileName = "JetCameraData", menuName = "Jet Combat/Jet Camera Data")]
    public class JetCameraData : ScriptableObject
    {
        [Header("Chase Camera (Local Space Offset)")]
        public Vector3 chaseLocalOffset = new Vector3(0f, 4.2f, -15f);
        public float chasePitchOffsetDeg = 7f;
        [Min(1f)] public float chaseRotationSmoothSpeed = 10f;

        [Header("Chase FOV Scaling")]
        [Range(40f, 90f)] public float chaseBaseFov = 60f;
        [Range(50f, 120f)] public float chaseMaxFov = 85f;
        [Min(10f)] public float speedForMaxFov = 220f;
        [Min(0.5f)] public float fovSmoothSpeed = 6f;

        [Header("External Orbit (Hold RMB)")]
        [Min(0.01f)] public float orbitSensitivity = 0.2f;
        [Min(1f)] public float orbitRotationSmoothSpeed = 16f;
        [Min(0.5f)] public float orbitReturnSpeed = 5f;
        [Range(10f, 89f)] public float orbitMaxPitch = 80f;

        [Header("Scroll Zoom (War Thunder Style)")]
        [Range(15f, 55f)] public float zoomMinFov = 25f;
        [Range(0f, 8f)] public float zoomDistancePullIn = 2.5f;
        [Min(4f)] public float minOrbitDistance = 8f;
        [Range(0.02f, 0.5f)] public float zoomStepPerNotch = 0.15f;
        [Min(1f)] public float zoomSmoothSpeed = 24f;

        [Header("Manual Targeting Camera")]
        public Vector3 targetingLocalOffset = new Vector3(0f, 1.0f, 11.0f);
        [Range(55f, 75f)] public float targetingBaseFov = 65f;
        [Range(30f, 60f)] public float targetingZoomMinFov = 42f;
        [Range(60f, 80f)] public float targetingZoomMaxFov = 70f;
        [Range(0.05f, 0.5f)] public float targetingZoomStepPerNotch = 0.2f;
        [Min(1f)] public float targetingZoomSmoothSpeed = 14f;
        [Min(1f)] public float targetingRotationSmoothSpeed = 18f;
        [Min(0.1f)] public float targetingNearClip = 0.3f;
        public bool targetingHideOwnJetRenderers = true;

        [Header("HUD Warnings")]
        [Min(0f)] public float lowAltitudeThreshold = 50f;
        [Min(0f)] public float lowAltitudeMinAirspeed = 25f;
    }
}
