using System;
using JetCombat.Diagnostics;
using JetCombat.Flight;
using UnityEngine;

namespace JetCombat.VFX
{
    /// <summary>
    /// Handles realistic Mach 1 sonic boom (delayed N-wave for external listeners, soft filtered internal thump),
    /// expanding shock ring, and Prandtl-Glauert condensation cloud (Mach 0.95-1.05).
    /// Zero per-frame allocations.
    /// </summary>
    public class SonicBoomController : MonoBehaviour
    {
        private struct PendingBoom
        {
            public bool Active;
            public float TimeRemaining;
            public SonicBoomListener Listener;
            public float Volume;
            public float LowPassCutoff;
        }

        [SerializeField] private FlightController flightController;
        [SerializeField] private JetEffectsData effectsData;

        [Header("Audio")]
        [SerializeField] private AudioSource internalAudioSource;
        [SerializeField] private AudioClip internalThumpClip;
        [SerializeField] private AudioClip externalNWaveClip;

        [Header("Visuals (Pre-Attached / Pooled)")]
        [SerializeField] private Renderer condensationCloudRenderer;
        [SerializeField] private Renderer shockRingRenderer;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock cloudMpb;
        private MaterialPropertyBlock ringMpb;
        private Vector3 cloudBaseScale = Vector3.one;
        private Vector3 ringBaseScale = Vector3.one;

        private readonly PendingBoom[] pendingBooms = new PendingBoom[16];
        private bool wasSupersonic;
        private float condensationTimer;
        private float shockRingTimer;

        public event Action<float, float> OnSonicBoom;

        private void Awake()
        {
            if (flightController == null)
            {
                flightController = GetComponentInParent<FlightController>();
            }

            cloudMpb = new MaterialPropertyBlock();
            ringMpb = new MaterialPropertyBlock();

            if (condensationCloudRenderer != null)
            {
                cloudBaseScale = condensationCloudRenderer.transform.localScale;
                condensationCloudRenderer.enabled = false;
            }

            if (shockRingRenderer != null)
            {
                ringBaseScale = shockRingRenderer.transform.localScale;
                shockRingRenderer.enabled = false;
            }
        }

        private void Update()
        {
            if (flightController == null || effectsData == null) return;
            long tBoom = FrameSpikeLogger.Begin();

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

            UpdatePendingBooms();
            UpdateCondensationCloud(mach);
            UpdateShockRing();
            FrameSpikeLogger.End(SpikeSystemId.Boom, tBoom);
        }

        public void TriggerBoom()
        {
            if (effectsData == null) return;

            // Internal pilot thump (softer, low-pass-filtered)
            if (internalAudioSource != null && internalThumpClip != null)
            {
                long tAud = FrameSpikeLogger.Begin();
                internalAudioSource.PlayOneShot(internalThumpClip, 0.65f);
                FrameSpikeLogger.End(SpikeSystemId.Audio, tAud);
            }

            // Queue delayed N-wave for external listeners based on distance / speed of sound
            float speedOfSound = Mathf.Max(flightController != null ? flightController.SpeedOfSound : 340f, 100f);
            var listeners = SonicBoomListener.ActiveListeners;
            for (int i = 0; i < listeners.Count; i++)
            {
                SonicBoomListener listener = listeners[i];
                if (listener == null || !listener.IsExternalListener) continue;

                float dist = Vector3.Distance(transform.position, listener.transform.position);
                if (dist > effectsData.maxBoomAudibleDistance) continue;

                float delay = dist / speedOfSound;
                float prox = 1f - Mathf.Clamp01(dist / effectsData.maxBoomAudibleDistance);
                float vol = Mathf.Clamp01(0.25f + 0.75f * prox * prox);
                float cutoff = Mathf.Lerp(900f, 18000f, prox); // Stronger low-frequency rumble & crack when closer

                QueueBoom(listener, delay, vol, cutoff);
            }

            if (condensationCloudRenderer != null)
            {
                condensationTimer = effectsData.condensationDuration;
                condensationCloudRenderer.enabled = true;
            }

            if (shockRingRenderer != null)
            {
                shockRingTimer = effectsData.shockRingDuration;
                shockRingRenderer.enabled = true;
            }

            OnSonicBoom?.Invoke(effectsData.boomShakeIntensity, effectsData.boomShakeDuration);
        }

        private void QueueBoom(SonicBoomListener listener, float delay, float volume, float cutoff)
        {
            for (int i = 0; i < pendingBooms.Length; i++)
            {
                if (!pendingBooms[i].Active)
                {
                    pendingBooms[i] = new PendingBoom
                    {
                        Active = true,
                        TimeRemaining = delay,
                        Listener = listener,
                        Volume = volume,
                        LowPassCutoff = cutoff
                    };
                    return;
                }
            }
        }

        private void UpdatePendingBooms()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < pendingBooms.Length; i++)
            {
                if (!pendingBooms[i].Active) continue;

                pendingBooms[i].TimeRemaining -= dt;
                if (pendingBooms[i].TimeRemaining <= 0f)
                {
                    if (pendingBooms[i].Listener != null)
                    {
                        long tAud = FrameSpikeLogger.Begin();
                        pendingBooms[i].Listener.PlayDelayedBoom(
                            externalNWaveClip,
                            pendingBooms[i].Volume,
                            pendingBooms[i].LowPassCutoff);
                        FrameSpikeLogger.End(SpikeSystemId.Audio, tAud);
                    }
                    pendingBooms[i].Active = false;
                }
            }
        }

        private void UpdateCondensationCloud(float mach)
        {
            if (condensationCloudRenderer == null || effectsData == null) return;

            bool inTransonicBand = mach >= effectsData.condensationMinMach && mach <= effectsData.condensationMaxMach;
            if (inTransonicBand)
            {
                condensationTimer = Mathf.Max(condensationTimer, 0.25f);
            }
            else
            {
                condensationTimer = Mathf.Max(0f, condensationTimer - Time.deltaTime);
            }

            if (condensationTimer <= 0f)
            {
                if (condensationCloudRenderer.enabled) condensationCloudRenderer.enabled = false;
                return;
            }

            if (!condensationCloudRenderer.enabled) condensationCloudRenderer.enabled = true;

            float altFactor = Mathf.Exp(-Mathf.Max(0f, flightController.Altitude) / 8500f);
            float bandCenter = 0.5f * (effectsData.condensationMinMach + effectsData.condensationMaxMach);
            float bandHalf = Mathf.Max(0.01f, 0.5f * (effectsData.condensationMaxMach - effectsData.condensationMinMach));
            float machStrength = inTransonicBand
                ? 1f - Mathf.Clamp01(Mathf.Abs(mach - bandCenter) / bandHalf) * 0.5f
                : Mathf.Clamp01(condensationTimer / effectsData.condensationDuration);

            float alpha = Mathf.Clamp01(machStrength * effectsData.humidity * altFactor * 0.5f);
            condensationCloudRenderer.transform.localScale = cloudBaseScale * Mathf.Lerp(0.85f, effectsData.condensationMaxScale, machStrength);

            condensationCloudRenderer.GetPropertyBlock(cloudMpb);
            cloudMpb.SetColor(BaseColorId, new Color(0.94f, 0.97f, 1f, alpha));
            condensationCloudRenderer.SetPropertyBlock(cloudMpb);
        }

        private void UpdateShockRing()
        {
            if (shockRingRenderer == null || !shockRingRenderer.enabled || effectsData == null) return;

            shockRingTimer -= Time.deltaTime;
            if (shockRingTimer <= 0f)
            {
                shockRingRenderer.enabled = false;
                return;
            }

            float progress = 1f - (shockRingTimer / Mathf.Max(effectsData.shockRingDuration, 0.01f));
            float scale = Mathf.Lerp(1f, effectsData.shockRingMaxScale, progress);
            shockRingRenderer.transform.localScale = ringBaseScale * scale;

            float alpha = (1f - progress) * (1f - progress) * 0.55f;
            shockRingRenderer.GetPropertyBlock(ringMpb);
            ringMpb.SetColor(BaseColorId, new Color(0.95f, 0.98f, 1f, alpha));
            shockRingRenderer.SetPropertyBlock(ringMpb);
        }
    }
}
