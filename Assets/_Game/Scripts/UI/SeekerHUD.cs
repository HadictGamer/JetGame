using System.Text;
using JetCombat.Input;
using JetCombat.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JetCombat.UI
{
    /// <summary>
    /// Displays IR seeker lock state, translucent target lock box (2 px dark outline + corner brackets,
    /// pulsing while searching/locking and solid when locked), flare count, and secondary counts.
    /// Zero per-frame allocations.
    /// </summary>
    public class SeekerHUD : MonoBehaviour
    {
        [SerializeField] private TMP_Text seekerText;
        [SerializeField] private TMP_Text flareText;
        [SerializeField] private TMP_Text secondaryCountsText;
        [SerializeField] private RectTransform lockBox;
        [SerializeField] private Image lockBoxImage;
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private Color lockFillColor = new Color(1f, 0.16f, 0.14f, 0.22f);
        [SerializeField] private Color outlineColor = new Color(0.55f, 0.05f, 0.05f, 0.90f);
        [SerializeField] private Color bracketColor = new Color(1f, 0.22f, 0.18f, 0.95f);
        [SerializeField, Min(1f)] private float outlineThickness = 2f;
        [SerializeField, Min(4f)] private float bracketLength = 10f;
        [SerializeField, Min(0.5f)] private float pulseSpeed = 3.5f;

        private MissileSeeker boundSeeker;
        private FlareDispenser boundFlares;
        private PlayerJetInput boundInput;
        private UnityEngine.Camera aimCamera;
        private CanvasGroup lockBoxGroup;
        private readonly StringBuilder sb = new StringBuilder(96);

        private SeekerState lastState = (SeekerState)(-1);
        private int lastFlares = -1;
        private int lastMaxFlares = -1;
        private HardpointWeaponType lastSelectedType = (HardpointWeaponType)(-1);
        private int lastShortCount = -1;
        private int lastLongCount = -1;
        private int lastBombCount = -1;

        private void Awake()
        {
            EnsureLockBoxVisuals();
        }

        private void EnsureLockBoxVisuals()
        {
            if (lockBox == null) return;

            if (lockBoxImage == null) lockBoxImage = lockBox.GetComponent<Image>();
            if (lockBoxImage != null)
            {
                lockBoxImage.color = lockFillColor;
                lockBoxImage.raycastTarget = false;
            }

            lockBoxGroup = lockBox.GetComponent<CanvasGroup>();
            if (lockBoxGroup == null) lockBoxGroup = lockBox.gameObject.AddComponent<CanvasGroup>();
            lockBoxGroup.blocksRaycasts = false;
            lockBoxGroup.interactable = false;

            if (lockBox.Find("Outline_Top") != null) return;

            // 2 px darker red outline on all 4 edges
            CreateStrip("Outline_Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, outlineThickness), outlineColor);
            CreateStrip("Outline_Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, outlineThickness), outlineColor);
            CreateStrip("Outline_Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(outlineThickness, 0f), outlineColor);
            CreateStrip("Outline_Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(outlineThickness, 0f), outlineColor);

            // Thin corner brackets (8 strips, 2 px thick)
            float t = outlineThickness;
            float l = bracketLength;
            CreateStrip("Bracket_TL_H", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(l, t), bracketColor);
            CreateStrip("Bracket_TL_V", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(t, l), bracketColor);
            CreateStrip("Bracket_TR_H", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(l, t), bracketColor);
            CreateStrip("Bracket_TR_V", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(t, l), bracketColor);
            CreateStrip("Bracket_BL_H", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, new Vector2(l, t), bracketColor);
            CreateStrip("Bracket_BL_V", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, new Vector2(t, l), bracketColor);
            CreateStrip("Bracket_BR_H", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(l, t), bracketColor);
            CreateStrip("Bracket_BR_V", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(t, l), bracketColor);
        }

        private void CreateStrip(string stripName, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta, Color col)
        {
            var go = new GameObject(stripName);
            go.transform.SetParent(lockBox, false);
            var img = go.AddComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
        }

        public void Bind(MissileSeeker seeker, FlareDispenser flares, UnityEngine.Camera cam, PlayerJetInput input = null)
        {
            boundSeeker = seeker;
            boundFlares = flares;
            boundInput = input;
            aimCamera = cam != null ? cam : UnityEngine.Camera.main;
            lastState = (SeekerState)(-1);
            lastFlares = -1;
            lastMaxFlares = -1;
            lastSelectedType = (HardpointWeaponType)(-1);
            lastShortCount = -1;
            lastLongCount = -1;
            lastBombCount = -1;
        }

        public void Unbind()
        {
            Bind(null, null, null, null);
        }

        private void LateUpdate()
        {
            UpdateSeekerTextAndBox();
            UpdateFlareText();
            UpdateSecondaryCounts();
        }

        private void UpdateSeekerTextAndBox()
        {
            SeekerState state = boundSeeker != null ? boundSeeker.State : SeekerState.Idle;
            if (seekerText != null && state != lastState)
            {
                lastState = state;
                sb.Clear();
                sb.Append("SEEKER: ");
                sb.Append(state switch
                {
                    SeekerState.Locked => "LOCK",
                    SeekerState.Searching => "SEARCH",
                    _ => "OFF"
                });
                seekerText.SetText(sb);
            }

            if (lockBox == null || canvasRect == null) return;
            if (lockBoxImage != null && lockBoxImage.color != lockFillColor)
            {
                lockBoxImage.color = lockFillColor;
            }

            if (boundSeeker != null && boundSeeker.HasLock)
            {
                if (aimCamera == null) aimCamera = UnityEngine.Camera.main;
                if (aimCamera != null)
                {
                    Vector3 screenPos = aimCamera.WorldToScreenPoint(boundSeeker.LockedTarget.WorldPosition);
                    if (screenPos.z > 0.1f &&
                        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, null, out Vector2 localPos))
                    {
                        if (!lockBox.gameObject.activeSelf) lockBox.gameObject.SetActive(true);
                        lockBox.anchoredPosition = localPos;
                        if (lockBoxGroup != null) lockBoxGroup.alpha = 1f;
                        return;
                    }
                }
            }
            else if (state == SeekerState.Searching)
            {
                if (!lockBox.gameObject.activeSelf) lockBox.gameObject.SetActive(true);
                lockBox.anchoredPosition = Vector2.zero;
                if (lockBoxGroup != null)
                {
                    lockBoxGroup.alpha = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed));
                }
                return;
            }

            if (lockBox.gameObject.activeSelf) lockBox.gameObject.SetActive(false);
        }

        private void UpdateFlareText()
        {
            if (flareText == null) return;
            int rem = boundFlares != null ? boundFlares.FlaresRemaining : -1;
            int max = boundFlares != null ? boundFlares.MaxFlares : -1;
            if (rem == lastFlares && max == lastMaxFlares) return;

            lastFlares = rem;
            lastMaxFlares = max;
            if (rem < 0)
            {
                flareText.text = string.Empty;
                return;
            }

            sb.Clear();
            sb.AppendFormat("FLARES: {0} / {1}", rem, max);
            flareText.SetText(sb);
        }

        private void UpdateSecondaryCounts()
        {
            if (secondaryCountsText == null) return;
            if (boundInput == null)
            {
                if (lastShortCount != -2)
                {
                    lastShortCount = -2;
                    secondaryCountsText.text = string.Empty;
                }
                return;
            }

            HardpointWeaponType sel = boundInput.SelectedSecondaryType;
            int sCnt = boundInput.GetRemainingSecondaryCount(HardpointWeaponType.MissileShortRange);
            int lCnt = boundInput.GetRemainingSecondaryCount(HardpointWeaponType.MissileLongRange);
            int bCnt = boundInput.GetRemainingSecondaryCount(HardpointWeaponType.Bomb);

            if (sel == lastSelectedType && sCnt == lastShortCount && lCnt == lastLongCount && bCnt == lastBombCount) return;
            lastSelectedType = sel;
            lastShortCount = sCnt;
            lastLongCount = lCnt;
            lastBombCount = bCnt;

            sb.Clear();
            sb.Append(sel == HardpointWeaponType.MissileShortRange ? "[IR-S: " : "IR-S: ").Append(sCnt).Append(sel == HardpointWeaponType.MissileShortRange ? "]  " : "  ");
            sb.Append(sel == HardpointWeaponType.MissileLongRange ? "[IR-L: " : "IR-L: ").Append(lCnt).Append(sel == HardpointWeaponType.MissileLongRange ? "]  " : "  ");
            sb.Append(sel == HardpointWeaponType.Bomb ? "[BOMB: " : "BOMB: ").Append(bCnt).Append(sel == HardpointWeaponType.Bomb ? "]" : "");
            secondaryCountsText.SetText(sb);
        }
    }
}
