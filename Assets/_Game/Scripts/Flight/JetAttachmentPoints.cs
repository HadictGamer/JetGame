using UnityEngine;

namespace JetCombat.Flight
{
    /// <summary>
    /// Holds transform references for aircraft attachment points, canopy, camera, VFX, and hardpoints.
    /// </summary>
    public class JetAttachmentPoints : MonoBehaviour
    {
        [Header("Cockpit & Canopy")]
        public Transform canopy;
        public Transform cockpitCam;

        [Header("Weapons & VFX")]
        public Transform muzzle;
        public Transform exhaustLeft;
        public Transform exhaustRight;
        public Transform wingtipLeft;
        public Transform wingtipRight;
        public Transform dragChute;

        [Header("Hardpoints")]
        public Transform[] hardpoints = new Transform[8];
    }
}
