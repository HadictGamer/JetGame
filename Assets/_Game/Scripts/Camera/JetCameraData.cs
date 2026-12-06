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

        [Header("Free Look Camera (Fixed-Radius Sphere)")]
        [Min(3f)] public float freeLookRadius = 18f;
        [Min(0.01f)] public float freeLookSensitivity = 0.2f;
        [Min(1f)] public float freeLookRotationSmoothSpeed = 16f;
        [Range(10f, 89f)] public float freeLookMaxPitch = 80f;

        [Header("HUD Warnings")]
        [Min(0f)] public float lowAltitudeThreshold = 50f;
        [Min(0f)] public float lowAltitudeMinAirspeed = 25f;
    }
}
