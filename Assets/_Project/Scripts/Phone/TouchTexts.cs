using System.Collections.Generic;

namespace EduGallery
{
    /// <summary>
    /// The texts of the game that talk about the mouse and the keyboard, written for a touch screen.
    /// <see cref="Localization.T"/> asks here first, so every text of the game is right on a phone.
    /// On a PC and on the Quest the texts are never changed.
    /// </summary>
    public static class TouchTexts
    {
        private const string ClickPrompt = "Click:", TapPrompt = "Tap:";

        private static readonly Dictionary<string, string> Table = new Dictionary<string, string>
        {
            {
                "<b>HOW TO PLAY</b>\n\nW A S D or arrows: walk      Mouse: look\nLeft click: take, press, read a plaque\n" +
                "Holding an object: point where it goes and click\nR + mouse: turn the object you hold\n" +
                "Esc: pause, options, restart",
                "<b>HOW TO PLAY</b>\n\nLeft thumb: walk      Right thumb: look\nTap: take, press, read a plaque\n" +
                "Holding an object: point the dot where it goes and tap\nDrag the Turn button: turn the object you hold\n" +
                "Button in the corner: pause, options, restart"
            },
            {
                "Walk with the W, A, S and D keys and look around with the mouse. Click to take things, press buttons " +
                "and open the plaques. Press Escape to pause the game.",
                "Walk with your left thumb and look around with your right thumb. Tap to take things, press buttons " +
                "and open the plaques. The button in the corner pauses the game."
            },
            {
                "Point at the key and click to take it. Then point at the red cushion and click again to put it down.",
                "Tap the key to take it. Then point the dot at the red cushion and tap to put it down."
            },
            {
                "Go closer to the canvas before you throw. Aim with the pointer and click to throw a ball.",
                "Go closer to the canvas before you throw. Aim with the pointer in the middle and tap to throw a ball."
            },
            { "Wheel: closer / farther    Hold R + mouse: turn", "Buttons on the right: farther, turn, closer" },
            { "Press Esc to go back to the game", "Tap the button in the corner to go back to the game" },
        };

        /// <summary>The text for the screen the player is using (both in English).</summary>
        public static string For(string english)
        {
            if (!TouchControls.Active || string.IsNullOrEmpty(english)) return english;
            if (english.StartsWith(ClickPrompt)) return TapPrompt + english.Substring(ClickPrompt.Length);
            return Table.TryGetValue(english.Replace("\r\n", "\n").Trim(), out string touch) ? touch : english;
        }
    }
}
