using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace EduGallery
{
    /// <summary>
    /// The held object slips out of the hand when a wall (or any solid object) comes between them.
    /// Without this, pushing an object against a wall for a while makes it pass through,
    /// and it is lost on the other side. Added by <see cref="XRInteractionBridge"/>.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class XRHoldLimit : MonoBehaviour
    {
        private XRGrabInteractable grab;

        private void Awake() => grab = GetComponent<XRGrabInteractable>();

        private void Update()
        {
            if (!grab.isSelected) return;
            Vector3 hand = grab.firstInteractorSelecting.GetAttachTransform(grab).position;
            if (SolidBetween(transform.position, hand))
                grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
        }

        /// <summary>True if something solid, other than grabbable objects and the player, is on the line.</summary>
        private static bool SolidBetween(Vector3 from, Vector3 to)
        {
            Vector3 line = to - from;
            float length = line.magnitude;
            if (length < 0.01f) return false;
            foreach (RaycastHit hit in Physics.RaycastAll(from, line / length, length, Physics.DefaultRaycastLayers,
                         QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<Grabbable>() != null) continue;
                if (PlayerRig.Current != null && hit.collider.transform.IsChildOf(PlayerRig.Current.transform)) continue;
                return true;
            }
            return false;
        }
    }
}
