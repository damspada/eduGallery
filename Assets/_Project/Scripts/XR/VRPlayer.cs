using UnityEngine;

namespace EduGallery
{
    /// <summary>The VR player. Put it on the XR Origin.</summary>
    public class VRPlayer : PlayerRig
    {
        [SerializeField] private Transform headCamera;

        private Transform cameraOffset;
        private float lastOffsetY = float.NaN;
        private float baseOffsetY;

        public override Transform Head => headCamera;

        // Lets the controllers grab, press and select the game objects (made for the mouse).
        private void Start()
        {
            XRInteractionBridge.ConnectScene();
            // The headset and the controllers are children of the "Camera Offset" of the rig.
            cameraOffset = headCamera.parent;
        }

        /// <summary>
        /// Adds the height chosen in the options. The rig sets the offset itself (0 when the headset tracks the
        /// floor), and can set it again when tracking changes: the boost is always added to the rig's own value.
        /// </summary>
        private void LateUpdate()
        {
            if (cameraOffset == null || cameraOffset == transform) return;
            Vector3 local = cameraOffset.localPosition;
            if (!Mathf.Approximately(local.y, lastOffsetY)) baseOffsetY = local.y;
            local.y = baseOffsetY + GameSettings.HeightBoost / 100f;
            cameraOffset.localPosition = local;
            lastOffsetY = local.y;
        }

        public override void TeleportTo(Vector3 position, Quaternion rotation)
        {
            // Turn the rig so the player faces the wanted direction...
            float turn = rotation.eulerAngles.y - headCamera.eulerAngles.y;
            transform.RotateAround(headCamera.position, Vector3.up, turn);

            // ...then move it so the headset (not the rig centre) is above the target.
            Vector3 headOffset = headCamera.position - transform.position;
            headOffset.y = 0f;
            transform.position = position - headOffset;
        }
    }
}
