using System.Text;
using JetCombat.Weapons;
using TMPro;
using UnityEngine;

namespace JetCombat.UI
{
    /// <summary>
    /// Displays Muzzle cannon ammo count and gun crosshair with zero per-frame allocations.
    /// </summary>
    public class WeaponHUD : MonoBehaviour
    {
        [SerializeField] private TMP_Text ammoText;
        [SerializeField] private RectTransform crosshair;
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private float aimDistance = 500f;

        private CannonController boundCannon;
        private UnityEngine.Camera aimCamera;
        private readonly StringBuilder sb = new StringBuilder(32);
        private int lastAmmo = -1;
        private int lastMaxAmmo = -1;

        public void Bind(CannonController cannon, UnityEngine.Camera cam)
        {
            boundCannon = cannon;
            aimCamera = cam != null ? cam : UnityEngine.Camera.main;
            lastAmmo = -1;
            lastMaxAmmo = -1;
            RefreshAmmo();
        }

        public void Unbind()
        {
            Bind(null, null);
        }

        private void LateUpdate()
        {
            RefreshAmmo();
            UpdateCrosshair();
        }

        private void RefreshAmmo()
        {
            if (ammoText == null) return;
            if (boundCannon == null)
            {
                if (lastAmmo != -2)
                {
                    lastAmmo = -2;
                    ammoText.text = string.Empty;
                }
                return;
            }

            int ammo = boundCannon.Ammo;
            int maxAmmo = boundCannon.MaxAmmo;
            if (ammo == lastAmmo && maxAmmo == lastMaxAmmo) return;

            lastAmmo = ammo;
            lastMaxAmmo = maxAmmo;
            sb.Clear();
            sb.AppendFormat("GUN: {0} / {1}", ammo, maxAmmo);
            ammoText.SetText(sb);
        }

        private void UpdateCrosshair()
        {
            if (crosshair == null || canvasRect == null) return;
            if (boundCannon == null || boundCannon.MuzzleTransform == null)
            {
                if (crosshair.gameObject.activeSelf) crosshair.gameObject.SetActive(false);
                return;
            }

            if (aimCamera == null) aimCamera = UnityEngine.Camera.main;
            if (aimCamera == null) return;

            Transform muzzle = boundCannon.MuzzleTransform;
            Vector3 worldAim = muzzle.position + muzzle.forward * aimDistance;
            Vector3 screenPos = aimCamera.WorldToScreenPoint(worldAim);
            bool visible = screenPos.z > 0.1f;

            if (crosshair.gameObject.activeSelf != visible) crosshair.gameObject.SetActive(visible);
            if (!visible) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, null, out Vector2 localPos))
            {
                crosshair.anchoredPosition = localPos;
            }
        }
    }
}
