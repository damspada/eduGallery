using TMPro;
using UnityEngine;

namespace EduGallery
{
    /// <summary>
    /// The look of the pause menu: the fonts and the parchment of the museum boards, and its colours.
    /// The asset is Resources/UI/MenuStyle: change it there, the menu is built from it when the game starts.
    /// </summary>
    [CreateAssetMenu(menuName = "EduGallery/Menu Style", fileName = "MenuStyle")]
    public class MenuStyle : ScriptableObject
    {
        [Header("Fonts")]
        public TMP_FontAsset headingFont;
        public TMP_FontAsset bodyFont;
        public TMP_FontAsset buttonFont;

        [Header("Panel")]
        public Texture panelTexture;
        public Color panelTint = new Color(1f, 0.97f, 0.9f);
        public Color frameColor = new Color(0.62f, 0.47f, 0.2f);
        public Color textColor = new Color(0.2f, 0.14f, 0.09f);
        public Color accentColor = new Color(0.5f, 0.33f, 0.08f);
        [Range(0f, 1f)] public float dimBehind = 0.6f;

        [Header("Buttons")]
        public Color buttonColor = new Color(0.13f, 0.24f, 0.2f);
        public Color buttonHoverColor = new Color(0.22f, 0.38f, 0.31f);
        public Color buttonTextColor = new Color(0.98f, 0.93f, 0.8f);
        public Color buttonFrameColor = new Color(0.74f, 0.58f, 0.27f);
        public Color warningColor = new Color(0.55f, 0.16f, 0.12f);

        public static MenuStyle Load()
        {
            MenuStyle style = Resources.Load<MenuStyle>("UI/MenuStyle");
            if (style == null) style = CreateInstance<MenuStyle>();
            TMP_FontAsset fallback = TMP_Settings.defaultFontAsset;
            if (style.headingFont == null) style.headingFont = fallback;
            if (style.bodyFont == null) style.bodyFont = fallback;
            if (style.buttonFont == null) style.buttonFont = fallback;
            return style;
        }
    }
}
