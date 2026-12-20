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
        public static void UseTemporaryFolder()
        {
            string folder = Path.Combine(Path.GetTempPath(), "EduGalleryTests");
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            SaveSystem.Folder = folder;
        }

        public static void RemoveTemporaryFolder()
        {
            string folder = SaveSystem.Folder;
            SaveSystem.Folder = null;   // back to Application.persistentDataPath
            if (folder != Application.persistentDataPath && Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }
}
