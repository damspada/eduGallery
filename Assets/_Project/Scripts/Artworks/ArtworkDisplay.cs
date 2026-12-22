using UnityEngine;
using UnityEngine.UI;

namespace EduGallery
{
    /// <summary>An artwork on show. When the player selects it, its information panel opens.</summary>
    public class ArtworkDisplay : MonoBehaviour, IInteractable
    {
        public ArtworkData artwork;
        [Tooltip("The panel with the description. Hidden until the artwork is selected.")]
        public GameObject infoPanel;
        public Text infoLabel;

        public string Prompt => infoPanel.activeSelf
            ? Localization.T("Close")
            : Localization.F("Read about \"{0}\"", Localization.T(artwork.title));

        private void Start()
        {
            ShowText();
            infoPanel.SetActive(false);
        }

        private void OnEnable() => GameSettings.Changed += ShowText;

        private void OnDisable() => GameSettings.Changed -= ShowText;

        private void ShowText()
        {
            infoLabel.text = $"<b>{Localization.T(artwork.title)}</b>\n{Localization.T(artwork.artist)}, {Localization.T(artwork.year)}\n\n" +
                             Localization.T(artwork.description);
        }

        public void Interact()
        {
            infoPanel.SetActive(!infoPanel.activeSelf);
            GameEvents.RaiseSound(Sounds.Page, infoPanel.transform.position);
            if (infoPanel.activeSelf) GameEvents.RaiseArtworkInspected(artwork);
            else GameEvents.RaiseArtworkClosed(artwork);
        }
    }
}
