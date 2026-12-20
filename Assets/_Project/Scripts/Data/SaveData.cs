using System;
using System.Collections.Generic;

namespace EduGallery
{
    /// <summary>What the player did on one puzzle.</summary>
    [Serializable]
    public class PuzzleRecord
    {
        public string puzzleId;
        public string room;
        public int attempts;
        public bool hintUsed;
        public float seconds;
    }

    /// <summary>One complete play session.</summary>
    [Serializable]
    public class RunRecord
    {
        public string date;
        public int score;
        public float seconds;
        public int artworksRead;
        /// <summary>Which artworks were read (names of their data assets), so a continued game does not count them twice.</summary>
        public List<string> artworkIds = new List<string>();
        public List<PuzzleRecord> puzzles = new List<PuzzleRecord>();
    }

    /// <summary>Everything that is written to the save file.</summary>
    [Serializable]
    public class SaveData
    {
        public int bestScore;
        public float bestSeconds;
        public List<RunRecord> runs = new List<RunRecord>();

        // Checkpoint of an unfinished game.
        public bool hasCheckpoint;
        public int checkpointRoom;
        public int checkpointScore;
        public float checkpointSeconds;
        // What the player did before the checkpoint, so a continued game ends with complete results.
        public RunRecord checkpointRun = new RunRecord();
    }
}
