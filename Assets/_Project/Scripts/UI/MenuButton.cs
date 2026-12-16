using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace EduGallery
{
    /// <summary>
    /// A button of the pause menu. It is pressed like every other button of the game: on desktop by pointing and
    /// clicking, in VR by pointing with a controller and pressing the trigger or the grip.
    /// A button that cannot be undone (restart, quit) asks to be pressed a second time.
    /// </summary>
    public class MenuButton : MonoBehaviour, IInteractable
    {
        /// <summary>The button under the desktop pointer (set by the desktop player).</summary>
        public static MenuButton DesktopHovered { get; set; }

        public Image background;
        public Text label;
        public MenuStyle style;
        public Action Pressed;
        [Tooltip("Asks \"Sure?\" before doing it.")]
        public bool needsConfirmation;

        private XRSimpleInteractable xr;
        private string text;
        private float confirmUntil = -1f;
        private float hover;
        private bool wasHovered;

        public string Prompt => "Click: " + text;
        public bool IsHovered => DesktopHovered == this || (xr != null && xr.isHovered);

        public void SetText(string value)
        {
            text = value;
            if (Time.unscaledTime >= confirmUntil) label.text = value;
        }

        /// <summary>Makes the button usable with the VR controllers.</summary>
        public void EnableVR()
        {
            if (xr != null) return;
            xr = gameObject.AddComponent<XRSimpleInteractable>();
            xr.selectEntered.AddListener(_ => Interact());
        }

        /// <summary>True if a controller of this hand points at the button.</summary>
        public bool IsHoveredBy(UnityEngine.XR.Interaction.Toolkit.Interactors.InteractorHandedness hand)
        {
            if (xr == null) return false;
            foreach (var interactor in xr.interactorsHovering)
                if (interactor.handedness == hand) return true;
            return false;
        }

        public void Interact()
        {
            if (!isActiveAndEnabled) return;
            if (needsConfirmation && Time.unscaledTime >= confirmUntil)
            {
                confirmUntil = Time.unscaledTime + 3f;
                label.text = "Sure? Press again";
                GameEvents.RaiseSound(Sounds.UIClick, transform.position);
                return;
            }
            confirmUntil = -1f;
            label.text = text;
            GameEvents.RaiseSound(Sounds.UIClick, transform.position);
            Pressed?.Invoke();
        }

        private void OnDisable()
        {
            confirmUntil = -1f;
            if (label != null) label.text = text;
            hover = 0f;
            wasHovered = false;
            if (DesktopHovered == this) DesktopHovered = null;
        }

        private void Update()
        {
            bool hovered = IsHovered;
            if (hovered && !wasHovered) GameEvents.RaiseSound(Sounds.UIHover, transform.position);
            wasHovered = hovered;

            bool confirming = Time.unscaledTime < confirmUntil;
            if (!confirming && label.text != text) label.text = text;
            hover = Mathf.MoveTowards(hover, hovered ? 1f : 0f, Time.unscaledDeltaTime * 8f);
            Color idle = confirming ? style.warningColor : style.buttonColor;
            background.color = Color.Lerp(idle, confirming ? style.warningColor * 1.3f : style.buttonHoverColor, hover);
            transform.localScale = Vector3.one * (1f + 0.03f * hover);
        }
    }
}
