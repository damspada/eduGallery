using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;

namespace EduGallery
{
    /// <summary>
    /// The VR player. Put it on the XR Origin. It applies the comfort options of the player (turning, walking or
    /// teleport, vignette, height) to the XRI rig, and makes the controllers vibrate on game events.
    /// </summary>
    public class VRPlayer : PlayerRig
    {
        [SerializeField] private Transform headCamera;

        private Transform cameraOffset;
        private float lastOffsetY = float.NaN;
        private float baseOffsetY;

        // The input managers of the two controllers (XRI starter assets). They are found by the name of their
        // type, so the game code does not depend on the sample code.
        private readonly List<(MonoBehaviour manager, bool left)> controllerManagers = new List<(MonoBehaviour, bool)>();
        private PropertyInfo smoothTurnProperty, smoothMotionProperty;
        private TunnelingVignetteController vignette;

        public override Transform Head => headCamera;

        private void Start()
        {
            // The headset and the controllers are children of the "Camera Offset" of the rig.
            cameraOffset = headCamera.parent;
            vignette = GetComponentInChildren<TunnelingVignetteController>(true);
            foreach (MonoBehaviour behaviour in GetComponentsInChildren<MonoBehaviour>(true))
            {
                System.Type type = behaviour.GetType();
                if (type.Name != "ControllerInputActionManager") continue;
                smoothTurnProperty ??= type.GetProperty("smoothTurnEnabled");
                smoothMotionProperty ??= type.GetProperty("smoothMotionEnabled");
                controllerManagers.Add((behaviour, behaviour.name.Contains("Left")));
            }
            if (GetComponent<ControllerHaptics>() == null) gameObject.AddComponent<ControllerHaptics>();
            ApplyComfortSettings();
            ApplyFoveation();
        }

        [Tooltip("Fixed foveated rendering on the Quest (0 = off, 1 = strongest): the edges of the view are drawn " +
                 "with fewer pixels, where the eye does not see the difference. It frees time for the GPU.")]
        [SerializeField, Range(0f, 1f)] private float foveation = 0.5f;

        private void ApplyFoveation()
        {
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            foreach (XRDisplaySubsystem display in displays) display.foveatedRenderingLevel = foveation;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            GameSettings.Changed += ApplyComfortSettings;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            GameSettings.Changed -= ApplyComfortSettings;
        }

        private void ApplyComfortSettings()
        {
            foreach ((MonoBehaviour manager, bool left) in controllerManagers)
            {
                if (manager == null) continue;
                smoothTurnProperty?.SetValue(manager, GameSettings.SmoothTurn);
                // Only the left hand walks: the right stick keeps teleport and turning.
                if (left) smoothMotionProperty?.SetValue(manager, GameSettings.SmoothMove);
            }
            if (vignette != null) vignette.gameObject.SetActive(GameSettings.ComfortVignette);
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

        /// <summary>
        /// Hand tracking: the menu gesture of the headset (left palm towards the face, pinch). The hand of the rig
        /// calls it (MetaSystemGestureDetector); with the controllers the menu button does the same.
        /// </summary>
        public void ToggleMenu()
        {
            if (PauseMenu.Instance != null) PauseMenu.Instance.Toggle();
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
