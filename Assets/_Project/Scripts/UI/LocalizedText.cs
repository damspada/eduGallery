using UnityEngine;
using UnityEngine.UI;

namespace EduGallery
{
    /// <summary>
    /// A fixed text of the scene (a title, a sign, a label) shown in the language of the player.
    /// Texts written by the code (scores, hints, plaques) are translated by the code itself.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public class LocalizedText : MonoBehaviour
    {
        private Text label;
        private string english;

        private void Awake()
        {
            label = GetComponent<Text>();
            english = label.text;
        }

        private void OnEnable()
        {
            GameSettings.Changed += Apply;
            Apply();
        }

        private void OnDisable() => GameSettings.Changed -= Apply;

        private void Apply() => label.text = Localization.T(english);
    }
}
