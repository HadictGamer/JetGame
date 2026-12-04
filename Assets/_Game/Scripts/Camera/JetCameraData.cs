using UnityEngine;

namespace JetCombat.Camera
{
    /// <summary>
    /// Tuning parameters for aircraft Cinemachine cameras.
    /// </summary>
    [CreateAssetMenu(fileName = "JetCameraData", menuName = "Jet Combat/Jet Camera Data")]
    public class JetCameraData : ScriptableObject
    {
        [Header("Chase FOV Scaling")]
        [Range(40f, 90f)] public float chaseBaseFov = 60f;
        [Range(50f, 120f)] public float chaseMaxFov = 85f;
        [Min(10f)] public float speedForMaxFov = 220f;
        [Min(0.5f)] public float fovSmoothSpeed = 6f;

        [Header("HUD Warnings")]
        [Min(0f)] public float lowAltitudeThreshold = 50f;
        [Min(0f)] public float lowAltitudeMinAirspeed = 25f;
    }
}
