using System;
using System.Collections.Generic;
using UnityEngine;

namespace EduGallery
{
    public enum Language { English, French }

    /// <summary>
    /// English and French. The game is written in English; the French texts are in a table
    /// (Resources/Localization/fr.json) where every English sentence has its French translation.
    /// <see cref="T"/> gives the text in the language of the player; a sentence missing from the table stays in English.
    /// Marcus has a French voice too: its files are in Resources/Voice/fr.
    /// </summary>
    public static class Localization
    {
        [Serializable]
        private class Entry
        {
            public string en;
            public string fr;
        }

        [Serializable]
        private class Table
        {
            public List<Entry> entries = new List<Entry>();
        }

        private static Dictionary<string, string> french;

        public static Language Current => GameSettings.Language;

        public static bool IsFrench => Current == Language.French;

        /// <summary>The text in the language of the player.</summary>
        public static string T(string english)
        {
            english = TouchTexts.For(english);   // only changes something on a phone
            if (!IsFrench || string.IsNullOrWhiteSpace(english)) return english;
            LoadFrench();
            return french.TryGetValue(Key(english), out string translated) && !string.IsNullOrEmpty(translated)
                ? translated
                : english;
        }

        /// <summary>A sentence with values in it: <c>F("Score: {0}", score)</c>.</summary>
        public static string F(string englishFormat, params object[] values) => string.Format(T(englishFormat), values);

        /// <summary>Where Marcus's voice files are, for the language of the player.</summary>
        public static string VoiceFolder => IsFrench ? "Voice/fr" : "Voice";

        /// <summary>The name of a language in that language, for the options.</summary>
        public static string NameOf(Language language) => language == Language.French ? "Français" : "English";

        /// <summary>True when the French table has this sentence (used by the tests).</summary>
        public static bool HasFrench(string english)
        {
            LoadFrench();
            return string.IsNullOrWhiteSpace(english) || french.ContainsKey(Key(english));
        }

        private static void LoadFrench()
        {
            if (french != null) return;
            french = new Dictionary<string, string>();
            var file = Resources.Load<TextAsset>("Localization/fr");
            if (file == null) return;
            foreach (Entry entry in JsonUtility.FromJson<Table>(file.text).entries)
                if (!string.IsNullOrEmpty(entry.en)) french[Key(entry.en)] = entry.fr;
        }

        // The same sentence typed in the Inspector on Windows or macOS must find its translation.
        private static string Key(string text) => text.Replace("\r\n", "\n").Trim();
    }
}
