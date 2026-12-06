using JetCombat.Flight;
using UnityEngine;

namespace JetCombat.VFX
{
    /// <summary>
    /// Drives wingtip trails and wing-root vapour particles based on airspeed, G-force, and angle of attack.
    /// Zero per-frame allocations.
    /// </summary>
    public class WingVapourController : MonoBehaviour
    {
        [SerializeField] private FlightController flightController;
        [SerializeField] private JetEffectsData effectsData;
        [SerializeField] private TrailRenderer[] wingtipTrails;
        [SerializeField] private ParticleSystem[] wingRootParticles;

        private Color wingtipBaseColor = new Color(0.92f, 0.96f, 1f, 1f);

        private void Awake()
        {
            if (flightController == null)
            {
                flightController = GetComponentInParent<FlightController>();
            }
        }

        private void Update()
        {
            if (flightController == null || effectsData == null) return;

            float speedFactor = Mathf.InverseLerp(effectsData.vapourMinSpeed, effectsData.vapourFullSpeed, flightController.Speed);
            float aoaFactor = Mathf.InverseLerp(effectsData.vapourMinAoA, effectsData.vapourFullAoA, Mathf.Abs(flightController.AngleOfAttack));
            float gFactor = Mathf.InverseLerp(effectsData.vapourMinG, effectsData.vapourFullG, Mathf.Abs(flightController.GForce));

            float loadFactor = Mathf.Max(aoaFactor, gFactor);
            float intensity = Mathf.Clamp01(speedFactor * loadFactor);

            UpdateWingtipTrails(intensity);
            UpdateWingRootParticles(intensity);
        }

        private void UpdateWingtipTrails(float intensity)
        {
            if (wingtipTrails == null) return;

            float alpha = intensity * effectsData.maxWingtipAlpha;
            Color startCol = new Color(wingtipBaseColor.r, wingtipBaseColor.g, wingtipBaseColor.b, alpha);
            Color endCol = new Color(wingtipBaseColor.r, wingtipBaseColor.g, wingtipBaseColor.b, 0f);

            for (int i = 0; i < wingtipTrails.Length; i++)
            {
                TrailRenderer tr = wingtipTrails[i];
                if (tr == null) continue;
                tr.emitting = intensity > 0.05f;
                tr.startColor = startCol;
                tr.endColor = endCol;
            }
        }

        private void UpdateWingRootParticles(float intensity)
        {
            if (wingRootParticles == null) return;

            float rate = intensity * effectsData.maxWingRootEmission;
            for (int i = 0; i < wingRootParticles.Length; i++)
            {
                ParticleSystem ps = wingRootParticles[i];
                if (ps == null) continue;
                var emission = ps.emission;
                emission.rateOverTimeMultiplier = rate;
            }
        }
    }
}
