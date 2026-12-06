using System.Collections.Generic;
using UnityEngine;

namespace JetCombat.VFX
{
    /// <summary>
    /// Represents a listener (camera, ground object, or AI) that hears delayed Mach-cone sonic booms.
    /// </summary>
    public class SonicBoomListener : MonoBehaviour
    {
        public static readonly List<SonicBoomListener> ActiveListeners = new List<SonicBoomListener>(16);

        [SerializeField] private AudioSource boomAudioSource;
        [SerializeField] private AudioLowPassFilter lowPassFilter;
        [SerializeField] private bool isExternalListener = true;

        public bool IsExternalListener => isExternalListener;

        private void OnEnable()
        {
            if (!ActiveListeners.Contains(this))
            {
                ActiveListeners.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveListeners.Remove(this);
        }

        public void PlayDelayedBoom(AudioClip clip, float volume, float lowPassCutoffHz)
        {
            if (boomAudioSource == null || clip == null) return;

            if (lowPassFilter != null)
            {
                lowPassFilter.cutoffFrequency = lowPassCutoffHz;
            }
            boomAudioSource.PlayOneShot(clip, volume);
        }
    }
}
