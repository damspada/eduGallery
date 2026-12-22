using System.IO;
using UnityEngine;

namespace EduGallery.Tests
{
    /// <summary>
    /// The tests play whole games, and a finished game is saved. They save into a temporary folder, so the real
    /// save file and the CSV of the user tests are never changed.
    /// </summary>
    public static class TestData
    {
        private static Language languageBefore;

        public static void UseTemporaryFolder()
        {
            // The tests read English texts.
            languageBefore = GameSettings.Language;
            if (languageBefore != Language.English) GameSettings.Language = Language.English;

            string folder = Path.Combine(Path.GetTempPath(), "EduGalleryTests");
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            SaveSystem.Folder = folder;
        }

        public static void RemoveTemporaryFolder()
        {
            if (GameSettings.Language != languageBefore) GameSettings.Language = languageBefore;
            string folder = SaveSystem.Folder;
            SaveSystem.Folder = null;   // back to Application.persistentDataPath
            if (folder != Application.persistentDataPath && Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }
}
