using System.Collections.Generic;
using UnityEngine;

namespace JetCombat.Weapons
{
    /// <summary>
    /// Simple enemy radar threat emitter that locks onto nearby RadarTargets (such as the player jet)
    /// when within range and clear terrain horizon, driving the RWR warning HUD & tone.
    /// </summary>
    public class RadarThreatEmitter : MonoBehaviour
    {
        public static readonly List<RadarThreatEmitter> ActiveEmitters = new List<RadarThreatEmitter>(16);

        [SerializeField, Min(500f)] private float lockRange = 9000f;
        [SerializeField] private bool emitterEnabled = true;

        private RadarTarget lockedTarget;

        public RadarTarget LockedTarget => emitterEnabled ? lockedTarget : null;

        private void OnEnable()
        {
            if (!ActiveEmitters.Contains(this)) ActiveEmitters.Add(this);
        }

        private void OnDisable()
        {
            ActiveEmitters.Remove(this);
            lockedTarget = null;
        }

        private void FixedUpdate()
        {
            if (!emitterEnabled)
            {
                lockedTarget = null;
                return;
            }

            var targets = RadarTarget.ActiveTargets;
            Vector3 origin = transform.position;
            float maxSq = lockRange * lockRange;
            RadarTarget best = null;
            float bestDistSq = maxSq;

            for (int i = 0; i < targets.Count; i++)
            {
                RadarTarget tgt = targets[i];
                if (tgt == null || !tgt.gameObject.activeInHierarchy) continue;
                if (tgt.transform.IsChildOf(transform)) continue;

                float dSq = (tgt.WorldPosition - origin).sqrMagnitude;
                if (dSq > bestDistSq || dSq < 4f) continue;

                if (Physics.Linecast(origin, tgt.WorldPosition, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
                {
                    Transform hitRoot = hit.transform != null ? hit.transform.root : null;
                    if (hitRoot != transform.root && hitRoot != tgt.transform.root) continue;
                }

                bestDistSq = dSq;
                best = tgt;
            }

            lockedTarget = best;
        }
    }
}
