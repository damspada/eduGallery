using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace EduGallery
{
    /// <summary>
    /// Connects a VR grab to our <see cref="Grabbable"/>, so puzzles and sockets
    /// work the same way on desktop and in VR. Adds the hover glow and a short
    /// vibration of the controller when the object is taken.
    /// </summary>
    [RequireComponent(typeof(Grabbable), typeof(XRGrabInteractable))]
    public class XRGrabBridge : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float grabVibration = 0.4f;
        [SerializeField] private float vibrationSeconds = 0.08f;

        private Grabbable grabbable;
        private XRGrabInteractable interactable;
        private Highlightable highlight;

        private void Awake()
        {
            grabbable = GetComponent<Grabbable>();
            interactable = GetComponent<XRGrabInteractable>();
            highlight = GetComponent<Highlightable>();
        }

        private void OnEnable()
        {
            interactable.selectEntered.AddListener(OnSelectEntered);
            interactable.selectExited.AddListener(OnSelectExited);
            interactable.hoverEntered.AddListener(OnHoverEntered);
            interactable.hoverExited.AddListener(OnHoverExited);
            grabbable.GrabAllowedChanged += OnGrabAllowedChanged;
        }

        private void OnDisable()
        {
            interactable.selectEntered.RemoveListener(OnSelectEntered);
            interactable.selectExited.RemoveListener(OnSelectExited);
            interactable.hoverEntered.RemoveListener(OnHoverEntered);
            interactable.hoverExited.RemoveListener(OnHoverExited);
            grabbable.GrabAllowedChanged -= OnGrabAllowedChanged;
        }

        // A piece fixed in a solved puzzle cannot be taken by the controllers any more.
        private void OnGrabAllowedChanged(Grabbable changed) => interactable.enabled = changed.CanBeGrabbed;

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            grabbable.NotifyGrabbed();
            var haptics = args.interactorObject.transform.GetComponentInParent<HapticImpulsePlayer>();
            if (haptics != null) haptics.SendHapticImpulse(grabVibration, vibrationSeconds);
        }

        private void OnSelectExited(SelectExitEventArgs args)
        {
            // The toolkit gives back the state the object had when it was taken. An object taken out of a
            // socket (or from a wall) was frozen: without this line it would stay frozen in the air.
            grabbable.Body.isKinematic = false;
            grabbable.NotifyReleased();
        }

        private void OnHoverEntered(HoverEnterEventArgs args)
        {
            if (highlight != null) highlight.SetHighlighted(true);
        }

        private void OnHoverExited(HoverExitEventArgs args)
        {
            if (highlight != null && !interactable.isHovered) highlight.SetHighlighted(false);
        }
    }
}
