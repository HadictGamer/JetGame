using JetCombat.Input;
using JetCombat.Weapons;
using UnityEngine;

namespace JetCombat.UI
{
    /// <summary>
    /// Projects a flat red blast-radius circle onto the ground at the predicted ballistic bomb
    /// landing point (jet velocity, gravity, drag, altitude above ground) when Bomb is selected.
    /// Zero per-frame allocations.
    /// </summary>
    public class BombImpactMarker : MonoBehaviour
    {
        [SerializeField] private Color ringColor = new Color(1f, 0.16f, 0.14f, 0.90f);
        [SerializeField, Min(5f)] private float defaultBlastRadius = 35f;
        [SerializeField, Min(0.1f)] private float bombLinearDamping = 0.01f;
        [SerializeField, Range(8, 48)] private int trajectorySteps = 32;
        [SerializeField, Min(0.1f)] private float stepDeltaTime = 0.45f;
        [SerializeField, Min(1f)] private float fadeSpeed = 8f;

        private PlayerJetInput boundInput;
        private HardpointController[] hardpoints;
        private Transform markerPivot;
        private Transform ringQuad;
        private MeshRenderer ringRenderer;
        private MaterialPropertyBlock propBlock;
        private float currentAlpha;

        public bool IsMarkerVisible => markerPivot != null && markerPivot.gameObject.activeSelf && currentAlpha > 0.02f;
        public Vector3 MarkerWorldPosition => markerPivot != null ? markerPivot.position : Vector3.zero;
        public float MarkerRadius => ringQuad != null ? ringQuad.localScale.x * 0.5f : defaultBlastRadius;

        private void Awake()
        {
            BuildRingVisual();
        }

        private void BuildRingVisual()
        {
            var pivotGo = new GameObject("BombImpactRingPivot");
            markerPivot = pivotGo.transform;

            var quadGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quadGo.name = "BombImpactRingQuad";
            Destroy(quadGo.GetComponent<Collider>());
            ringQuad = quadGo.transform;
            ringQuad.SetParent(markerPivot, false);
            ringQuad.localRotation = Quaternion.Euler(90f, 0f, 0f);

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var mat = new Material(unlit) { name = "Runtime_BombImpactRing_URP" };
            mat.mainTexture = CreateRingTexture(128);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = 3000;

            ringRenderer = quadGo.GetComponent<MeshRenderer>();
            ringRenderer.sharedMaterial = mat;
            ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ringRenderer.receiveShadows = false;
            propBlock = new MaterialPropertyBlock();

            markerPivot.gameObject.SetActive(false);
        }

        public void Bind(PlayerJetInput input, Transform jetTransform)
        {
            boundInput = input;
            hardpoints = jetTransform != null ? jetTransform.GetComponentsInChildren<HardpointController>(true) : null;
            currentAlpha = 0f;
            if (markerPivot != null) markerPivot.gameObject.SetActive(false);
        }

        public void Unbind()
        {
            Bind(null, null);
        }

        private void LateUpdate()
        {
            if (markerPivot == null || boundInput == null || boundInput.BoundJet == null)
            {
                if (markerPivot != null && markerPivot.gameObject.activeSelf) markerPivot.gameObject.SetActive(false);
                return;
            }

            if (boundInput.SelectedCategory != SecondaryWeaponCategory.Bomb)
            {
                currentAlpha = 0f;
                if (markerPivot.gameObject.activeSelf) markerPivot.gameObject.SetActive(false);
                return;
            }

            Transform jetT = boundInput.BoundJet.transform;
            Vector3 startVel = boundInput.BoundRigidbody != null
                ? boundInput.BoundRigidbody.linearVelocity
                : jetT.forward * 120f;

            bool hasHit = TryPredictImpact(jetT, startVel, out Vector3 hitPoint, out Vector3 hitNormal);
            float targetAlpha = hasHit ? ringColor.a : 0f;
            currentAlpha = Mathf.MoveTowards(currentAlpha, targetAlpha, Time.deltaTime * fadeSpeed);

            if (currentAlpha <= 0.01f)
            {
                if (markerPivot.gameObject.activeSelf) markerPivot.gameObject.SetActive(false);
                return;
            }

            if (!markerPivot.gameObject.activeSelf) markerPivot.gameObject.SetActive(true);
            if (hasHit)
            {
                markerPivot.SetPositionAndRotation(
                    hitPoint + hitNormal * 0.18f,
                    Quaternion.FromToRotation(Vector3.up, hitNormal));
            }

            float radius = GetActiveBombRadius();
            ringQuad.localScale = new Vector3(radius * 2f, radius * 2f, 1f);

            Color c = ringColor;
            c.a = currentAlpha;
            ringRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor("_BaseColor", c);
            propBlock.SetColor("_Color", c);
            ringRenderer.SetPropertyBlock(propBlock);
        }

        private float GetActiveBombRadius()
        {
            if (hardpoints != null)
            {
                for (int i = 0; i < hardpoints.Length; i++)
                {
                    var hp = hardpoints[i];
                    if (hp != null && hp.WeaponType == HardpointWeaponType.Bomb && hp.RemainingOrdnance > 0)
                    {
                        if (hp.SlotMissileData != null) return hp.SlotMissileData.explosionRadius;
                        break;
                    }
                }
            }
            return defaultBlastRadius;
        }

        private bool TryPredictImpact(Transform jetT, Vector3 jetVelocity, out Vector3 hitPoint, out Vector3 hitNormal)
        {
            Vector3 pos = jetT.position - jetT.up * 1.2f;
            Vector3 vel = jetVelocity + jetT.forward * 2f + Vector3.down * 4f;
            Transform jetRoot = jetT.root;

            for (int i = 0; i < trajectorySteps; i++)
            {
                vel *= Mathf.Max(0f, 1f - bombLinearDamping * stepDeltaTime);
                Vector3 nextPos = pos + vel * stepDeltaTime + 0.5f * Physics.gravity * (stepDeltaTime * stepDeltaTime);
                vel += Physics.gravity * stepDeltaTime;

                if (Physics.Linecast(pos, nextPos, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.transform == null || hit.transform.root != jetRoot)
                    {
                        hitPoint = hit.point;
                        hitNormal = hit.normal.sqrMagnitude > 0.01f ? hit.normal.normalized : Vector3.up;
                        return true;
                    }
                }
                pos = nextPos;
            }

            hitPoint = Vector3.zero;
            hitNormal = Vector3.up;
            return false;
        }

        private static Texture2D CreateRingTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float center = (size - 1) * 0.5f;
            float outerR = size * 0.48f;
            float innerR = size * 0.41f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = 0f;
                    if (r >= innerR && r <= outerR) a = 1f;
                    else if (r < innerR) a = 0.08f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
