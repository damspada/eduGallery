using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace EduGallery.Tests
{
    /// <summary>The French table: complete for the artworks and the puzzles, and with the same values in it.</summary>
    public class LocalizationTest
    {
        [System.Serializable]
        private class Entry
        {
            public string en;
            public string fr;
        }

        [System.Serializable]
        private class Table
        {
            public Entry[] entries;
        }

        private static Entry[] Entries() =>
            JsonUtility.FromJson<Table>(Resources.Load<TextAsset>("Localization/fr").text).entries;

        [Test]
        public void EveryTranslation_KeepsValuesTagsAndLines()
        {
            foreach (Entry entry in Entries())
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.fr), $"No French for \"{entry.en}\"");
                foreach (string pattern in new[] { @"\{\d\}", "<b>", "</b>", "\n", "____" })
                    Assert.AreEqual(Regex.Matches(entry.en, pattern).Count, Regex.Matches(entry.fr, pattern).Count,
                        $"\"{pattern}\" differs in \"{entry.en}\"");
            }
        }

        /// <summary>The fonts hold a fixed set of letters: a letter outside it would be shown as an empty box.</summary>
        [Test]
        public void EveryLetter_IsInTheFonts()
        {
            string letters = new string(Entries().SelectMany(e => e.en + e.fr).Distinct().Where(c => c != '\n').ToArray());
            var fonts = AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { "Assets/_Project/Art/Fonts" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid))).ToList();
            Assert.IsNotEmpty(fonts);
            foreach (TMP_FontAsset font in fonts)
            {
                string missing = new string(letters.Where(c => !font.HasCharacter(c)).ToArray());
                Assert.IsEmpty(missing, $"{font.name} does not have: {missing}");
            }
        }

        /// <summary>On a phone there is no mouse and no keyboard: no text may ask for them.</summary>
        [Test]
        public void TextsForMouseAndKeyboard_HaveATouchVersion()
        {
            const string desktopWords = @"\b(click|mouse|wheel|esc|escape|arrows)\b";
            var desktopTexts = Entries().Select(e => e.en).Where(t => Regex.IsMatch(t, desktopWords, RegexOptions.IgnoreCase)).ToList();
            Assert.IsNotEmpty(desktopTexts);
            foreach (string text in desktopTexts)
                Assert.AreEqual(text, TouchTexts.For(text), "On a PC and on the Quest the text stays the same.");

            var player = new GameObject("Player").AddComponent<DesktopPlayer>();
            try
            {
                typeof(PlayerRig).GetProperty(nameof(PlayerRig.Current)).SetValue(null, player);
                TouchControls.Simulated = true;
                foreach (string text in desktopTexts)
                {
                    string touch = TouchTexts.For(text);
                    StringAssert.DoesNotMatch("(?i)" + desktopWords, touch);
                    Assert.IsTrue(Localization.HasFrench(touch), $"No French for \"{touch}\"");
                }
            }
            finally
            {
                TouchControls.Simulated = false;
                typeof(PlayerRig).GetProperty(nameof(PlayerRig.Current)).SetValue(null, null);
                Object.DestroyImmediate(player.gameObject);
            }
        }

        [Test]
        public void EveryArtworkAndPuzzle_HasFrench()
        {
            var missing = AssetDatabase.FindAssets("t:ArtworkData")
                .Select(guid => AssetDatabase.LoadAssetAtPath<ArtworkData>(AssetDatabase.GUIDToAssetPath(guid)))
                .SelectMany(a => new[] { a.title, a.description, a.year })
                // A plain year ("1485") is the same in every language.
                .Where(text => Regex.IsMatch(text ?? "", "[A-Za-z]") && !Localization.HasFrench(text))
                .ToList();
            foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" }).Select(AssetDatabase.GUIDToAssetPath))
            foreach (PuzzleBase puzzle in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<PuzzleBase>(true))
                missing.AddRange(new[] { puzzle.title, puzzle.instructions, puzzle.hint, puzzle.vrHint, puzzle.solvedText }
                    .Where(text => !Localization.HasFrench(text)));
            Assert.IsEmpty(missing, "Missing French: " + string.Join(" | ", missing));
        }
    }
}
