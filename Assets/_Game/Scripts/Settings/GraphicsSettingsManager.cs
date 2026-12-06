using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace JetCombat.Settings
{
    /// <summary>
    /// Applies GraphicsSettingsData presets (Low, Medium, High, Ultra) to Terrains and URP shadow distance.
    /// </summary>
    public class GraphicsSettingsManager : MonoBehaviour
    {
        [SerializeField] private GraphicsSettingsData settingsData;
        [SerializeField] private GraphicsQualityLevel currentLevel = GraphicsQualityLevel.Medium;

        public GraphicsQualityLevel CurrentLevel => currentLevel;
        public GraphicsPreset CurrentPreset => settingsData != null ? settingsData.GetPreset(currentLevel) : default;
        public event Action<GraphicsQualityLevel, GraphicsPreset> OnQualityChanged;

        private void Start()
        {
            ApplyQualityLevel(currentLevel);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame)
            {
                CycleQualityLevel();
            }
        }

        public void CycleQualityLevel()
        {
            GraphicsQualityLevel next = (GraphicsQualityLevel)(((int)currentLevel + 1) % 4);
            ApplyQualityLevel(next);
        }

        public void ApplyQualityLevel(GraphicsQualityLevel level)
        {
            currentLevel = level;
            if (settingsData == null) return;

            GraphicsPreset preset = settingsData.GetPreset(level);
            Terrain[] terrains = Terrain.activeTerrains;
            for (int i = 0; i < terrains.Length; i++)
            {
                Terrain t = terrains[i];
                if (t == null) continue;
                t.treeDistance = preset.treeDistance;
                t.detailObjectDistance = preset.detailObjectDistance;
                t.detailObjectDensity = preset.detailObjectDensity;
                t.treeBillboardDistance = preset.treeBillboardDistance;
                t.heightmapPixelError = preset.terrainPixelError;
            }

            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.shadowDistance = preset.shadowDistance;
            }

            OnQualityChanged?.Invoke(currentLevel, preset);
        }
    }
}
