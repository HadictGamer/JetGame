using UnityEngine;
using UnityEngine.InputSystem;

namespace JetCombat.Damage
{
    /// <summary>
    /// Debug helper on LocalPlayerRig: pressing K damages the Hit_* part under the aim ray or cycles through parts.
    /// </summary>
    public class DamageDebugController : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActions;

        private DamageReceiver boundReceiver;
        private UnityEngine.Camera aimCamera;
        private InputAction debugDamageAction;
        private int cycleIndex;

        private void Awake()
        {
            if (inputActions != null)
            {
                var map = inputActions.FindActionMap("Flight", false);
                debugDamageAction = map != null ? map.FindAction("DebugDamage", false) : null;
            }
        }

        private void OnEnable()
        {
            if (debugDamageAction != null)
            {
                debugDamageAction.performed += HandleDebugDamage;
            }
        }

        private void OnDisable()
        {
            if (debugDamageAction != null)
            {
                debugDamageAction.performed -= HandleDebugDamage;
            }
        }

        public void Bind(DamageReceiver receiver, UnityEngine.Camera cam)
        {
            boundReceiver = receiver;
            aimCamera = cam;
            cycleIndex = 0;
        }

        public void Unbind()
        {
            boundReceiver = null;
            aimCamera = null;
        }

        private void HandleDebugDamage(InputAction.CallbackContext ctx)
        {
            TriggerDebugDamage();
        }

        public void TriggerDebugDamage()
        {
            if (boundReceiver == null || boundReceiver.Data == null) return;

            float energy = boundReceiver.Data.debugTestEnergy;

            // 1. Try raycasting under the aim point (pointer or screen center) against Hit_* colliders
            if (aimCamera != null)
            {
                Vector2 screenPt = Mouse.current != null
                    ? Mouse.current.position.ReadValue()
                    : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                Ray ray = aimCamera.ScreenPointToRay(screenPt);
                if (Physics.Raycast(ray, out RaycastHit hit, 5000f, ~0, QueryTriggerInteraction.Collide))
                {
                    var hitbox = hit.collider.GetComponent<JetPartHitbox>();
                    if (hitbox != null && hitbox.Receiver == boundReceiver)
                    {
                        boundReceiver.ApplyHitDamage(hitbox.PartType, hit.point, energy);
                        return;
                    }
                }
            }

            // 2. Fallback: cycle through parts
            JetPartType part = (JetPartType)cycleIndex;
            cycleIndex = (cycleIndex + 1) % (int)JetPartType.Count;
            boundReceiver.ApplyDamage(part, energy);
        }
    }
}
