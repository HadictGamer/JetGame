using System.Text;
using TMPro;
using UnityEngine;

namespace JetCombat.Damage
{
    /// <summary>
    /// Displays per-component conditions (0 to 1, no overall health bar) every frame with zero per-frame allocations.
    /// </summary>
    public class DamageDebugHUD : MonoBehaviour
    {
        [SerializeField] private TMP_Text partsText;
        [SerializeField] private GameObject destroyedBanner;

        private DamageReceiver boundReceiver;
        private readonly StringBuilder sb = new StringBuilder(256);
        private float refreshTimer;

        public void Bind(DamageReceiver receiver)
        {
            boundReceiver = receiver;
            refreshTimer = 0f;
            Refresh();
        }

        public void Unbind()
        {
            Bind(null);
        }

        private void Update()
        {
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer > 0f) return;
            refreshTimer = 0.05f;
            Refresh();
        }

        private void Refresh()
        {
            if (destroyedBanner != null)
            {
                bool showDestroyed = boundReceiver != null && boundReceiver.IsDestroyed;
                if (destroyedBanner.activeSelf != showDestroyed)
                {
                    destroyedBanner.SetActive(showDestroyed);
                }
            }

            if (partsText == null) return;
            if (boundReceiver == null)
            {
                partsText.text = string.Empty;
                return;
            }

            sb.Clear();
            sb.Append("PARTS [K: DMG | R: RESET]");
            for (int i = 0; i < (int)JetPartType.Count; i++)
            {
                JetPartType part = (JetPartType)i;
                sb.Append('\n').Append(GetPartLabel(part)).Append(": ").AppendFormat("{0:0.00}", boundReceiver.GetCondition(part));
            }

            if (boundReceiver.IsDestroyed)
            {
                if (boundReceiver.DestructionCause == JetDestructionCause.Crash)
                {
                    sb.Append("\nCRASH");
                }
                else
                {
                    sb.Append("\nDESTROYED: ").Append(boundReceiver.DestructionCause.ToString().ToUpperInvariant());
                }
            }

            partsText.SetText(sb);
        }

        private static string GetPartLabel(JetPartType part)
        {
            return part switch
            {
                JetPartType.Fuselage => "FUSELAGE  ",
                JetPartType.Engine => "ENGINE    ",
                JetPartType.WingLeft => "WING LEFT ",
                JetPartType.WingRight => "WING RIGHT",
                JetPartType.Tail => "TAIL      ",
                JetPartType.GearNose => "NOSE GEAR ",
                JetPartType.GearLeft => "LEFT GEAR ",
                JetPartType.GearRight => "RIGHT GEAR",
                _ => part.ToString()
            };
        }
    }
}
