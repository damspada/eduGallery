using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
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
