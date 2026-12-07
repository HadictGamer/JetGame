using UnityEngine;

namespace JetCombat.Damage
{
    /// <summary>
    /// Identifies a Hit_* collider on an aircraft and links it to its DamageReceiver.
    /// </summary>
    public class JetPartHitbox : MonoBehaviour
    {
        [SerializeField] private JetPartType partType;
        [SerializeField] private DamageReceiver damageReceiver;
        [SerializeField] private Collider partCollider;

        public JetPartType PartType => partType;
        public DamageReceiver Receiver => damageReceiver;
        public Collider PartCollider => partCollider;

        private void Awake()
        {
            if (damageReceiver == null)
            {
                damageReceiver = GetComponentInParent<DamageReceiver>();
            }
            if (partCollider == null)
            {
                partCollider = GetComponent<Collider>();
            }
        }

        public void Configure(JetPartType type, DamageReceiver receiver, Collider col)
        {
            partType = type;
            damageReceiver = receiver;
            partCollider = col;
        }
    }
}
