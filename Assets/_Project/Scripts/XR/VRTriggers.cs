using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace EduGallery
{
    /// <summary>
    /// The trigger of each VR controller, read in one place. The XRI rig uses the grip to select; the game also
    /// lets the trigger press buttons, read artworks and hold on a detail, because children press the trigger first.
    /// Without controllers, a pinch of the hand already selects like the grip: here it only counts as "held".
    /// </summary>
    public static class VRTriggers
    {
        private static InputAction left, right, leftPinch, rightPinch;

        private static void Create()
        {
            if (left != null) return;
            left = new InputAction("TriggerLeft", InputActionType.Button, "<XRController>{LeftHand}/{TriggerButton}");
            right = new InputAction("TriggerRight", InputActionType.Button, "<XRController>{RightHand}/{TriggerButton}");
            leftPinch = new InputAction("PinchLeft", InputActionType.Button, "<MetaAimHand>{LeftHand}/indexPressed");
            rightPinch = new InputAction("PinchRight", InputActionType.Button, "<MetaAimHand>{RightHand}/indexPressed");
            left.Enable();
            right.Enable();
            leftPinch.Enable();
            rightPinch.Enable();
        }

        private static InputAction Of(InteractorHandedness hand)
        {
            Create();
            return hand == InteractorHandedness.Left ? left : right;
        }

        public static bool WasPressedThisFrame(InteractorHandedness hand) => Of(hand).WasPressedThisFrame();

        public static bool IsPressed(InteractorHandedness hand) =>
            Of(hand).IsPressed() || (hand == InteractorHandedness.Left ? leftPinch : rightPinch).IsPressed();
    }
}
