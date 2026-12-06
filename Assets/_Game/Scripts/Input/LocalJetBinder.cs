using JetCombat.Camera;
using JetCombat.Flight;
using JetCombat.UI;
using UnityEngine;

namespace JetCombat.Input
{
    /// <summary>
    /// Binds local input, camera rig, and HUD to a specific local player jet.
    /// In future Netcode for GameObjects, OnNetworkSpawn (when IsOwner) calls BindJet.
    /// </summary>
    public class LocalJetBinder : MonoBehaviour
    {
        [Header("Local Client Systems")]
        [SerializeField] private PlayerJetInput playerInput;
        [SerializeField] private JetCameraController cameraController;
        [SerializeField] private FighterHUDController hudController;
        [SerializeField] private UnityEngine.Camera mainCamera;

        [Header("Initial Local Jet (Single-Player / Offline Test)")]
        [SerializeField] private FlightController initialJet;
        [SerializeField] private Transform initialCockpitAnchor;

        private void Start()
        {
            if (initialJet != null)
            {
                BindJet(initialJet, initialCockpitAnchor);
            }
        }

        public void BindJet(FlightController jet, Transform cockpitAnchor)
        {
            if (jet == null)
            {
                UnbindJet();
                return;
            }

            if (cockpitAnchor == null)
            {
                cockpitAnchor = jet.transform.Find("CockpitAnchor") ?? jet.transform;
            }

            if (playerInput != null)
            {
                playerInput.Bind(jet, mainCamera);
            }

            if (cameraController != null)
            {
                cameraController.Bind(jet, cockpitAnchor, playerInput);
            }

            if (hudController != null)
            {
                hudController.Bind(jet, jet.GetComponent<Rigidbody>(), playerInput, cameraController, mainCamera);
            }
        }

        public void UnbindJet()
        {
            if (playerInput != null) playerInput.Unbind();
            if (cameraController != null) cameraController.Unbind();
            if (hudController != null) hudController.Unbind();
        }
    }
}
