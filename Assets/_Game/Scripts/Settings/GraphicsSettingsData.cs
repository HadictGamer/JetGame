using System;
using UnityEngine;

namespace JetCombat.Settings
{
    public enum GraphicsQualityLevel
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Ultra = 3
    }

    [Serializable]
    public struct GraphicsPreset
    {
        [Min(100f)] public float treeDistance;
        [Min(20f)] public float detailObjectDistance;
        [Range(0f, 1f)] public float detailObjectDensity;
        [Min(20f)] public float treeBillboardDistance;
        [Range(1f, 50f)] public float terrainPixelError;
        [Min(20f)] public float shadowDistance;
        [Range(0f, 1.5f)] public float vfxEmissionMultiplier;
        public bool enableWingVapour;
    }

    /// <summary>
    /// Holds Low, Medium, High, and Ultra presets for terrain, trees, details, and view/shadow distances.
    /// </summary>
    [CreateAssetMenu(fileName = "GraphicsSettingsData", menuName = "Jet Combat/Graphics Settings Data")]
    public class GraphicsSettingsData : ScriptableObject
    {
        public GraphicsPreset low = new GraphicsPreset
        {
            treeDistance = 1500f,
            detailObjectDistance = 100f,
            detailObjectDensity = 0.35f,
            treeBillboardDistance = 90f,
            terrainPixelError = 14f,
            shadowDistance = 80f,
            vfxEmissionMultiplier = 0.4f,
            enableWingVapour = true
        };

        public GraphicsPreset medium = new GraphicsPreset
        {
            treeDistance = 2500f,
            detailObjectDistance = 250f,
            detailObjectDensity = 0.7f,
            treeBillboardDistance = 180f,
            terrainPixelError = 8f,
            shadowDistance = 150f,
            vfxEmissionMultiplier = 0.75f,
            enableWingVapour = true
        };

        public GraphicsPreset high = new GraphicsPreset
        {
            treeDistance = 3500f,
            detailObjectDistance = 400f,
            detailObjectDensity = 0.9f,
            treeBillboardDistance = 280f,
            terrainPixelError = 5f,
            shadowDistance = 250f,
            vfxEmissionMultiplier = 1.0f,
            enableWingVapour = true
        };

        public GraphicsPreset ultra = new GraphicsPreset
        {
            treeDistance = 5000f,
            detailObjectDistance = 600f,
            detailObjectDensity = 1f,
            treeBillboardDistance = 400f,
            terrainPixelError = 3f,
            shadowDistance = 400f,
            vfxEmissionMultiplier = 1.25f,
            enableWingVapour = true
        };

        public GraphicsPreset GetPreset(GraphicsQualityLevel level)
        {
            return level switch
            {
                GraphicsQualityLevel.Low => low,
                GraphicsQualityLevel.High => high,
                GraphicsQualityLevel.Ultra => ultra,
                _ => medium
            };
        }
    }
}
