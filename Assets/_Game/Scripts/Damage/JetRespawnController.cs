using JetCombat.Flight;
using JetCombat.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JetCombat.Damage
{
    /// <summary>
    /// Handles destruction input lock and Respawn (R) for the bound local jet.
    /// </summary>
    public class JetRespawnController : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActions;

        private FlightController boundJet;
        private Rigidbody boundRb;
        private DamageReceiver boundDamage;
        private PlayerJetInput boundInput;
        private InputAction respawnAction;
        private Vector3 spawnPosition;
        private Quaternion spawnRotation = Quaternion.identity;

        private void Awake()
        {
            if (inputActions != null)
            {
                var map = inputActions.FindActionMap("Flight", false);
                respawnAction = map != null ? map.FindAction("Respawn", false) : null;
            }
        }

        private void OnEnable()
        {
            if (respawnAction != null)
            {
                respawnAction.performed += HandleRespawnPerformed;
            }
        }

        private void OnDisable()
        {
            if (respawnAction != null)
            {
                respawnAction.performed -= HandleRespawnPerformed;
            }
            if (boundDamage != null)
            {
                boundDamage.OnJetDestroyed -= HandleJetDestroyed;
            }
        }

        public void Bind(FlightController jet, PlayerJetInput input)
        {
            if (boundDamage != null)
            {
                boundDamage.OnJetDestroyed -= HandleJetDestroyed;
            }

            boundJet = jet;
            boundInput = input;
            boundRb = jet != null ? jet.GetComponent<Rigidbody>() : null;
            boundDamage = jet != null ? jet.GetComponent<DamageReceiver>() : null;

            if (boundDamage != null)
            {
                boundDamage.OnJetDestroyed += HandleJetDestroyed;
            }

            if (jet != null)
            {
                spawnPosition = jet.transform.position;
                spawnRotation = jet.transform.rotation;
            }
        }

        public void Unbind()
        {
            Bind(null, null);
        }

        private void HandleJetDestroyed(JetDestructionCause cause)
        {
            float spd = boundRb != null ? boundRb.linearVelocity.magnitude : 0f;
            Debug.LogError($"[CrashDiag] reason=InputBlocked:{cause}, obj={(boundJet != null ? boundJet.name : "None")}, speed={spd:0.0}");
            if (boundInput != null)
            {
                boundInput.SetInputBlocked(true);
            }
        }

        private void HandleRespawnPerformed(InputAction.CallbackContext ctx)
        {
            RespawnJet();
        }

        public void RespawnJet()
        {
            if (boundJet == null) return;

            if (boundRb != null)
            {
                boundRb.linearVelocity = Vector3.zero;
                boundRb.angularVelocity = Vector3.zero;
            }

            boundJet.transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            boundJet.SetGear(true);

            if (boundDamage != null)
            {
                boundDamage.ResetAllParts();
            }

            if (boundInput != null)
            {
                boundInput.SetInputBlocked(false);
            }
        }
    }
}
