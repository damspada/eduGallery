using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace EduGallery
{
    /// <summary>
    /// Lets the VR controllers "click" any <see cref="IInteractable"/> (buttons, artworks, tiles):
    /// point at it and press the trigger, or the grip (the "select" button of the XRI rig).
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class XRClickBridge : MonoBehaviour
    {
        private XRSimpleInteractable interactable;
        private IInteractable target;
        private Highlightable highlight;

        private void Awake()
        {
            interactable = GetComponent<XRSimpleInteractable>();
            target = GetComponent<IInteractable>();
            highlight = GetComponent<Highlightable>();
        }

        private void OnEnable()
        {
            interactable.selectEntered.AddListener(OnSelectEntered);
            interactable.hoverEntered.AddListener(OnHoverEntered);
            interactable.hoverExited.AddListener(OnHoverExited);
        }

        private void OnDisable()
        {
            interactable.selectEntered.RemoveListener(OnSelectEntered);
            interactable.hoverEntered.RemoveListener(OnHoverEntered);
            interactable.hoverExited.RemoveListener(OnHoverExited);
        }

        private void OnHoverEntered(HoverEnterEventArgs args)
        {
            if (highlight != null) highlight.SetHighlighted(true);
        }

        private void OnHoverExited(HoverExitEventArgs args)
        {
            if (highlight != null && !interactable.isHovered) highlight.SetHighlighted(false);
        }

        private void OnSelectEntered(SelectEnterEventArgs args) => target?.Interact();

        private void Update()
        {
            if (target == null || !interactable.isHovered) return;
            foreach (var hovering in interactable.interactorsHovering)
            {
                // Grip and trigger together: the grip already pressed it.
                if (hovering is IXRSelectInteractor selector && interactable.IsSelected(selector)) continue;
                if (!VRTriggers.WasPressedThisFrame(hovering.handedness)) continue;
                target.Interact();
                return;
            }
        }
    }
}
