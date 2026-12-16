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

        private readonly HashSet<ArtworkData> artworksRead = new HashSet<ArtworkData>();
        private int artworksReadBefore;    // artworks read before the checkpoint of a continued game

        private void Awake()
        {
            Instance = this;
            LastSave = SaveSystem.Load();
        }

        /// <summary>The run so far, to store in a checkpoint.</summary>
        public RunRecord Snapshot()
        {
            CurrentRun.artworksRead = artworksReadBefore + artworksRead.Count;
            return CurrentRun;
        }

        /// <summary>Continues the run stored in a checkpoint.</summary>
        public void Restore(RunRecord run)
        {
            CurrentRun = run ?? new RunRecord();
            artworksReadBefore = CurrentRun.artworksRead;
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

        private void OnArtworkInspected(ArtworkData artwork) => artworksRead.Add(artwork);

        private void OnGameStateChanged(GameState state)
        {
            if (state != GameState.Finished) return;
            CurrentRun.date = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            CurrentRun.score = ScoreManager.Instance.Score;
            CurrentRun.seconds = GameManager.Instance.ElapsedSeconds;
            CurrentRun.artworksRead = artworksReadBefore + artworksRead.Count;
            LastSave = SaveSystem.SaveRun(CurrentRun);
        }
    }
}
