using UnityEngine;
using UnityEngine.UI;

namespace EduGallery
{
    /// <summary>
    /// The "How to play" board of the lobby. It shows only the controls of the platform the player is using:
    /// a child with a headset does not need to read about the mouse.
    /// </summary>
    public class ControlsBoard : MonoBehaviour
    {
        public Text label;
        [TextArea(4, 10)] public string vrText;
        [TextArea(4, 10)] public string desktopText;

        private void Start()
        {
            if (label == null) label = GetComponent<Text>();
            label.text = PlayerRig.Current is VRPlayer ? vrText : desktopText;
        }
    }
}
