using UnityEngine;

namespace JetCombat.Weapons
{
    public enum SeekerState
    {
        Idle = 0,
        Searching = 1,
        Locked = 2
    }

    /// <summary>
    /// Scans HeatSource.ActiveSources inside MissileData's seeker cone and range (zero per-frame allocations)
    /// and drives a placeholder AudioSource lock tone when locked.
    /// </summary>
    public class MissileSeeker : MonoBehaviour
    {
        [SerializeField] private MissileData missileData;
        [SerializeField] private AudioSource lockToneSource;

        private bool seekerActive;
        private SeekerState currentState = SeekerState.Idle;
        private HeatSource lockedTarget;

        public MissileData Data => missileData;
        public SeekerState State => currentState;
        public HeatSource LockedTarget => lockedTarget;
        public bool HasLock => currentState == SeekerState.Locked && lockedTarget != null && lockedTarget.gameObject.activeInHierarchy;

        private void Awake()
        {
            if (lockToneSource == null)
            {
                lockToneSource = gameObject.AddComponent<AudioSource>();
            }
            lockToneSource.playOnAwake = false;
            lockToneSource.loop = true;
            lockToneSource.spatialBlend = 0f;
            lockToneSource.volume = missileData != null ? missileData.lockToneVolume : 0.08f;
            lockToneSource.clip = CreateToneClip(missileData != null ? missileData.lockToneFreqHz : 880f);
        }

        private void OnDisable()
        {
            SetSeekerActive(false);
        }

        public void SetMissileData(MissileData data)
        {
            if (data != null) missileData = data;
        }

        public void SetSeekerActive(bool active)
        {
            seekerActive = active;
            if (!seekerActive)
            {
                lockedTarget = null;
                SetState(SeekerState.Idle);
            }
        }

        private void Update()
        {
            if (!seekerActive || missileData == null)
            {
                if (currentState != SeekerState.Idle) SetState(SeekerState.Idle);
                return;
            }

            lockedTarget = FindBestTarget();
            SetState(lockedTarget != null ? SeekerState.Locked : SeekerState.Searching);
        }

        private HeatSource FindBestTarget()
        {
            var sources = HeatSource.ActiveSources;
            float maxRange = missileData.seekerMaxRange;
            float maxRangeSq = maxRange * maxRange;
            float maxConeDeg = missileData.seekerConeHalfAngleDeg;
            float minHeat = missileData.minLockHeat;

            Vector3 origin = transform.position;
            Vector3 fwd = transform.forward;
            HeatSource best = null;
            float bestScore = float.MinValue;

            for (int i = 0; i < sources.Count; i++)
            {
                HeatSource src = sources[i];
                if (src == null || src.IsFlare || src.HeatValue < minHeat) continue;
                if (src.transform.IsChildOf(transform)) continue;

                Vector3 toTarget = src.WorldPosition - origin;
                float distSq = toTarget.sqrMagnitude;
                if (distSq > maxRangeSq || distSq < 1f) continue;

                float angle = Vector3.Angle(fwd, toTarget);
                if (angle > maxConeDeg) continue;

                float score = src.HeatValue / (1f + angle * 0.08f + Mathf.Sqrt(distSq) * 0.001f);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = src;
                }
            }

            return best;
        }

        private void SetState(SeekerState next)
        {
            if (currentState == next) return;
            currentState = next;

            if (lockToneSource != null)
            {
                if (next == SeekerState.Locked)
                {
                    if (!lockToneSource.isPlaying) lockToneSource.Play();
                }
                else
                {
                    if (lockToneSource.isPlaying) lockToneSource.Stop();
                }
            }
        }

        private static AudioClip CreateToneClip(float freqHz)
        {
            int sampleRate = 22050;
            int length = sampleRate / 4;
            float[] samples = new float[length];
            for (int i = 0; i < length; i++)
            {
                samples[i] = Mathf.Sin(2f * Mathf.PI * freqHz * i / sampleRate) * 0.35f;
            }
            AudioClip clip = AudioClip.Create("SeekerLockTonePlaceholder", length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
