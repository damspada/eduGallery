using TMPro;
using UnityEngine;

namespace EduGallery
{
    /// <summary>
    /// A fixed text of the scene (a title, a sign, a label) shown in the language of the player.
    /// Texts written by the code (scores, hints, plaques) are translated by the code itself.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class LocalizedText : MonoBehaviour
    {
        private TMP_Text label;
        private string english;

        private void Awake()
        {
            label = GetComponent<TMP_Text>();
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
