using UnityEngine;

namespace JetCombat.Weapons
{
    /// <summary>
    /// Simple static ground target box with health for cannon testing.
    /// </summary>
    public class GroundTarget : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField] private Color intactColor = new Color(0.85f, 0.35f, 0.15f, 1f);
        [SerializeField] private Color destroyedColor = new Color(0.18f, 0.18f, 0.19f, 1f);

        private float currentHealth;
        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock propBlock;

        public float Health => currentHealth;
        public bool IsDestroyed => currentHealth <= 0f;

        private void Awake()
        {
            currentHealth = maxHealth;
            meshRenderer = GetComponent<MeshRenderer>();
            propBlock = new MaterialPropertyBlock();
            UpdateVisual();
        }

        public void ApplyDamage(float energy)
        {
            if (IsDestroyed || energy <= 0f) return;

            currentHealth = Mathf.Max(0f, currentHealth - energy);
            UpdateVisual();
            Debug.Log($"[GroundTarget] {name} hit! energy={energy:0.0}, hp={currentHealth:0.0}/{maxHealth:0}");
        }

        public void ResetTarget()
        {
            currentHealth = maxHealth;
            UpdateVisual();
        }

        private void UpdateVisual()
        {
            if (meshRenderer == null || propBlock == null) return;
            float t = Mathf.Clamp01(currentHealth / Mathf.Max(maxHealth, 1f));
            Color c = Color.Lerp(destroyedColor, intactColor, t);
            meshRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor("_BaseColor", c);
            propBlock.SetColor("_Color", c);
            meshRenderer.SetPropertyBlock(propBlock);
        }
    }
}
