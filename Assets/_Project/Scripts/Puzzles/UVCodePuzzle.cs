using UnityEngine;
using UnityEngine.UI;

namespace EduGallery
{
    /// <summary>
    /// The digits of a code are hidden on the walls and appear under the UV flashlight.
    /// The player types the code on a keypad.
    /// </summary>
    public class UVCodePuzzle : PuzzleBase
    {
        [Header("UV code puzzle")]
        public string code = "1818";
        [Tooltip("Keys 0-9, in order.")]
        public Clickable[] digitKeys;
        public Clickable clearKey;
        public Text display;

        private string typed = "";

        private void OnEnable()
        {
            foreach (var key in digitKeys) key.Clicked += OnDigitPressed;
            clearKey.Clicked += OnClearPressed;
        }

        private void OnDisable()
        {
            foreach (var key in digitKeys) key.Clicked -= OnDigitPressed;
            clearKey.Clicked -= OnClearPressed;
        }

        private void Start() => RefreshDisplay();

        private void OnDigitPressed(Clickable key)
        {
            MarkStarted();
            if (!IsActive || IsSolved) return;
            typed += System.Array.IndexOf(digitKeys, key);
            RefreshDisplay();
            if (typed.Length < code.Length) return;

            if (typed == code)
            {
                display.text = Spaced(code);
                Solve();
            }
            else
            {
                Fail();
                typed = "";
                RefreshDisplay();
            }
        }

        private void OnClearPressed(Clickable key)
        {
            if (IsSolved) return;
            typed = "";
            RefreshDisplay();
        }

        /// <summary>Shows the typed digits with spaces between them, e.g. "1 8 _ _".</summary>
        private void RefreshDisplay() => display.text = Spaced(typed.PadRight(code.Length, '_'));

        private static string Spaced(string content) => string.Join(" ", content.ToCharArray());
    }
}
