using System.Collections.Generic;
using UnityEngine;

namespace EduGallery
{
    /// <summary>
    /// Tracks how the player performs (attempts, hints, time per puzzle, artworks read)
    /// and saves the session when the game is finished.
    /// </summary>
    public class SessionTracker : MonoBehaviour
    {
        public static SessionTracker Instance { get; private set; }

        public RunRecord CurrentRun { get; private set; } = new RunRecord();
        public SaveData LastSave { get; private set; }
        /// <summary>The best score before this game was saved: beating it is a new record.</summary>
        public int PreviousBestScore { get; private set; }

        private readonly HashSet<string> artworksRead = new HashSet<string>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            LastSave = SaveSystem.Load();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>The run so far, to store in a checkpoint.</summary>
        public RunRecord Snapshot()
        {
            CurrentRun.artworkIds = new List<string>(artworksRead);
            CurrentRun.artworksRead = artworksRead.Count;
            return CurrentRun;
        }

        /// <summary>Continues the run stored in a checkpoint.</summary>
        public void Restore(RunRecord run)
        {
            CurrentRun = run ?? new RunRecord();
            artworksRead.Clear();
            if (CurrentRun.artworkIds != null) artworksRead.UnionWith(CurrentRun.artworkIds);
        }

        private void OnEnable()
        {
            GameEvents.PuzzleSolved += OnPuzzleSolved;
            GameEvents.ArtworkInspected += OnArtworkInspected;
            GameEvents.GameStateChanged += OnGameStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.PuzzleSolved -= OnPuzzleSolved;
            GameEvents.ArtworkInspected -= OnArtworkInspected;
            GameEvents.GameStateChanged -= OnGameStateChanged;
        }

        private void OnPuzzleSolved(PuzzleBase puzzle)
        {
            if (!puzzle.countsForScore) return;
            CurrentRun.puzzles.Add(new PuzzleRecord
            {
                puzzleId = puzzle.puzzleId,
                room = GameManager.Instance.CurrentRoom.roomName,
                attempts = puzzle.Attempts,
                hintUsed = puzzle.HintWasShown,
                seconds = puzzle.SecondsSpent
            });
        }

        private void OnArtworkInspected(ArtworkData artwork)
        {
            if (artwork != null) artworksRead.Add(artwork.name);
        }

        private void OnGameStateChanged(GameState state)
        {
            if (state != GameState.Finished) return;
            CurrentRun.date = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            CurrentRun.score = ScoreManager.Instance.Score;
            CurrentRun.seconds = GameManager.Instance.ElapsedSeconds;
            Snapshot();
            PreviousBestScore = SaveSystem.Load().bestScore;
            LastSave = SaveSystem.SaveRun(CurrentRun);
        }
    }
}
