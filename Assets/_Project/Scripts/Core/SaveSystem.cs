using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace EduGallery
{
    /// <summary>
    /// Saves and loads the player data as a JSON file, and exports the play sessions
    /// as a CSV file for analysis.
    /// </summary>
    public static class SaveSystem
    {
        /// <summary>Where the files are written. Tests point it to a temporary folder, so they never touch real data.</summary>
        public static string Folder
        {
            get => folder ??= Application.persistentDataPath;
            set => folder = value;
        }

        private static string folder;

        private static string SavePath => Path.Combine(Folder, "edugallery_save.json");
        public static string CsvPath => Path.Combine(Folder, "edugallery_sessions.csv");

        public static SaveData Load()
        {
            if (!File.Exists(SavePath)) return new SaveData();
            try
            {
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath)) ?? new SaveData();
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"Save file could not be read, starting fresh. {exception.Message}");
                return new SaveData();
            }
        }

        public static void Save(SaveData data) => File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));

        public static void SaveCheckpoint(int roomIndex, int score, float seconds, RunRecord runSoFar = null)
        {
            SaveData data = Load();
            data.hasCheckpoint = true;
            data.checkpointRoom = roomIndex;
            data.checkpointScore = score;
            data.checkpointSeconds = seconds;
            data.checkpointRun = runSoFar ?? new RunRecord();
            Save(data);
        }

        public static void ClearCheckpoint()
        {
            SaveData data = Load();
            data.hasCheckpoint = false;
            Save(data);
        }

        /// <summary>Stores a finished session, updates the records and adds it to the CSV file.</summary>
        public static SaveData SaveRun(RunRecord run)
        {
            SaveData data = Load();
            data.runs.Add(run);
            data.hasCheckpoint = false;
            if (run.score > data.bestScore) data.bestScore = run.score;
            if (data.bestSeconds <= 0f || run.seconds < data.bestSeconds) data.bestSeconds = run.seconds;
            Save(data);
            AppendToCsv(run);
            return data;
        }

        private static void AppendToCsv(RunRecord run)
        {
            var csv = new StringBuilder();
            if (!File.Exists(CsvPath)) csv.AppendLine("date,score,total_seconds,artworks_read,puzzle,room,attempts,hint_used,puzzle_seconds");
            foreach (PuzzleRecord puzzle in run.puzzles)
            {
                csv.AppendLine(string.Join(",",
                    run.date, run.score, Format(run.seconds), run.artworksRead,
                    puzzle.puzzleId, puzzle.room, puzzle.attempts, puzzle.hintUsed ? 1 : 0, Format(puzzle.seconds)));
            }
            File.AppendAllText(CsvPath, csv.ToString());
        }

        private static string Format(float value) => value.ToString("0.0", CultureInfo.InvariantCulture);
    }
}
