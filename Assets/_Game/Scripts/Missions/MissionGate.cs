using UnityEngine;

namespace JetCombat.Missions
{
    public enum MissionGateState
    {
        Hidden = 0,
        Upcoming = 1,
        Active = 2,
        Passed = 3
    }

    /// <summary>
    /// Sky ring gate for Timed Path missions, rendered with a collider-free LineRenderer loop.
    /// </summary>
    public class MissionGate : MonoBehaviour
    {
        private const int Segments = 32;

        private LineRenderer lineRenderer;
        private Material runtimeMat;

        private void Awake()
        {
            BuildRing();
        }

        private void BuildRing()
        {
            if (lineRenderer != null) return;
            lineRenderer = gameObject.AddComponent<LineRenderer>();
            lineRenderer.useWorldSpace = false;
            lineRenderer.loop = true;
            lineRenderer.positionCount = Segments;
            lineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lineRenderer.receiveShadows = false;
            lineRenderer.startWidth = 2.6f;
            lineRenderer.endWidth = 2.6f;

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            runtimeMat = new Material(unlit) { name = "Runtime_MissionGate_URP" };
            runtimeMat.SetColor("_BaseColor", Color.white);
            if (runtimeMat.HasProperty("_Surface")) runtimeMat.SetFloat("_Surface", 1f);
            lineRenderer.sharedMaterial = runtimeMat;
        }

        public void Configure(Vector3 worldPos, Quaternion worldRot, float radius)
        {
            BuildRing();
            transform.SetPositionAndRotation(worldPos, worldRot);
            for (int i = 0; i < Segments; i++)
            {
                float a = (i / (float)Segments) * Mathf.PI * 2f;
                lineRenderer.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f));
            }
        }

        public void SetState(MissionGateState state)
        {
            BuildRing();
            if (state == MissionGateState.Hidden || state == MissionGateState.Passed)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
            Color c = state == MissionGateState.Active
                ? new Color(0.20f, 1.00f, 0.35f, 0.95f)
                : new Color(0.45f, 0.80f, 1.00f, 0.35f);
            lineRenderer.startWidth = state == MissionGateState.Active ? 3.2f : 1.8f;
            lineRenderer.endWidth = lineRenderer.startWidth;
            lineRenderer.startColor = c;
            lineRenderer.endColor = c;
            if (runtimeMat != null)
            {
                runtimeMat.SetColor("_BaseColor", c);
                runtimeMat.SetColor("_Color", c);
            }
        }
    }
}
