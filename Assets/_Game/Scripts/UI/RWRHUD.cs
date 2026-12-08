using JetCombat.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JetCombat.UI
{
    /// <summary>
    /// Radar Warning Receiver (RWR) HUD indicator and warning tone placeholder.
    /// Alerts when an enemy radar emitter or active radar missile is locked onto the bound aircraft.
    /// Zero per-frame allocations.
    /// </summary>
    public class RWRHUD : MonoBehaviour
    {
        [SerializeField] private GameObject rwrIndicatorRoot;
        [SerializeField] private Image rwrIconImage;
        [SerializeField] private TMP_Text rwrLabelText;
        [SerializeField] private AudioSource rwrToneSource;
        [SerializeField, Min(1f)] private float pulseSpeed = 6f;

        private RadarTarget boundTarget;
        private bool currentlyLocked;

        private void Awake()
        {
            if (rwrToneSource == null)
            {
                rwrToneSource = gameObject.AddComponent<AudioSource>();
            }
            rwrToneSource.playOnAwake = false;
            rwrToneSource.loop = true;
            rwrToneSource.spatialBlend = 0f;
            rwrToneSource.volume = 0.08f;
            rwrToneSource.clip = CreateWarningClip();

            if (rwrIndicatorRoot != null)
            {
                rwrIndicatorRoot.SetActive(false);
            }
        }

        public void Bind(RadarTarget target)
        {
            boundTarget = target;
            SetAlert(false);
        }

        public void Unbind()
        {
            Bind(null);
        }

        private void LateUpdate()
        {
            bool locked = IsTargetRadarLocked(boundTarget);
            SetAlert(locked);

            if (locked && rwrIconImage != null)
            {
                float alpha = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed));
                Color c = rwrIconImage.color;
                c.a = alpha;
                rwrIconImage.color = c;
            }
        }

        private static bool IsTargetRadarLocked(RadarTarget target)
        {
            if (target == null || !target.gameObject.activeInHierarchy) return false;

            var emitters = RadarThreatEmitter.ActiveEmitters;
            for (int i = 0; i < emitters.Count; i++)
            {
                var e = emitters[i];
                if (e != null && e.LockedTarget == target) return true;
            }

            var missiles = OrdnanceProjectile.ActiveRadarMissiles;
            for (int i = 0; i < missiles.Count; i++)
            {
                var m = missiles[i];
                if (m != null && m.LockedRadarTarget == target) return true;
            }

            return false;
        }

        private void SetAlert(bool locked)
        {
            if (currentlyLocked == locked) return;
            currentlyLocked = locked;

            if (rwrIndicatorRoot != null)
            {
                rwrIndicatorRoot.SetActive(locked);
            }
            if (rwrLabelText != null)
            {
                rwrLabelText.text = locked ? "RWR LOCK" : string.Empty;
            }
            if (rwrToneSource != null)
            {
                if (locked)
                {
                    if (!rwrToneSource.isPlaying) rwrToneSource.Play();
                }
                else
                {
                    if (rwrToneSource.isPlaying) rwrToneSource.Stop();
                }
            }
        }

        private static AudioClip CreateWarningClip()
        {
            int sampleRate = 22050;
            int length = sampleRate / 4;
            float[] samples = new float[length];
            for (int i = 0; i < length; i++)
            {
                // Pulsed 1420 Hz RWR tone placeholder
                float env = i < length / 2 ? 1f : 0.1f;
                samples[i] = Mathf.Sin(2f * Mathf.PI * 1420f * i / sampleRate) * 0.35f * env;
            }
            AudioClip clip = AudioClip.Create("RWRWarningTonePlaceholder", length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
