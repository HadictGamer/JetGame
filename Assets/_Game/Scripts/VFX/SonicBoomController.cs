using System;
using JetCombat.Flight;
using UnityEngine;

namespace JetCombat.VFX
{
    /// <summary>
    /// Triggers a one-time sonic boom sound, vapour cone pulse, and event when crossing Mach 1.
    /// </summary>
    public class SonicBoomController : MonoBehaviour
    {
        [SerializeField] private FlightController flightController;
        [SerializeField] private JetEffectsData effectsData;
        [SerializeField] private AudioSource boomAudioSource;
        [SerializeField] private AudioClip boomClip;
        [SerializeField] private Renderer vapourConeRenderer;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock propertyBlock;
        private Vector3 coneBaseScale = Vector3.one;
        private bool wasSupersonic;
        private float coneTimer;

        public event Action<float, float> OnSonicBoom;

        private void Awake()
        {
            if (flightController == null)
            {
                flightController = GetComponentInParent<FlightController>();
            }

            propertyBlock = new MaterialPropertyBlock();
            if (vapourConeRenderer != null)
            {
                coneBaseScale = vapourConeRenderer.transform.localScale;
                vapourConeRenderer.enabled = false;
            }
        }

        private void Update()
        {
            if (flightController == null || effectsData == null) return;

            float mach = flightController.MachNumber;
            if (!wasSupersonic && mach >= 1.0f)
            {
                wasSupersonic = true;
                TriggerBoom();
            }
            else if (wasSupersonic && mach < effectsData.machResetThreshold)
            {
                wasSupersonic = false;
            }

            UpdateConeVisual();
        }

        public void TriggerBoom()
        {
            if (boomAudioSource != null && boomClip != null)
            {
                boomAudioSource.PlayOneShot(boomClip);
            }

            if (vapourConeRenderer != null && effectsData != null)
            {
                coneTimer = effectsData.coneDuration;
                vapourConeRenderer.enabled = true;
            }

            if (effectsData != null)
            {
                OnSonicBoom?.Invoke(effectsData.boomShakeIntensity, effectsData.boomShakeDuration);
            }
        }

        private void UpdateConeVisual()
        {
            if (vapourConeRenderer == null || !vapourConeRenderer.enabled || effectsData == null) return;

            coneTimer -= Time.deltaTime;
            if (coneTimer <= 0f)
            {
                vapourConeRenderer.enabled = false;
                return;
            }

            float progress = 1f - (coneTimer / Mathf.Max(effectsData.coneDuration, 0.01f));
            float pulse = Mathf.Sin(progress * Mathf.PI);
            float scaleMult = Mathf.Lerp(0.75f, effectsData.coneMaxScale, progress);
            vapourConeRenderer.transform.localScale = coneBaseScale * scaleMult;

            Color c = new Color(0.92f, 0.96f, 1f, pulse * 0.45f);
            vapourConeRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(BaseColorId, c);
            vapourConeRenderer.SetPropertyBlock(propertyBlock);
        }
    }
}
