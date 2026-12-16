using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace EduGallery
{
    /// <summary>The final screen: score, time, records and how each puzzle went.</summary>
    public class ResultsBoard : MonoBehaviour
    {
        public Text summaryLabel;
        public Text detailsLabel;
        public Clickable playAgainButton;
        public Clickable quitButton;
        [Tooltip("The boards and buttons of the results: hidden until the game is finished.")]
        public GameObject resultsRoot;
        [Tooltip("What the results replace on the wall.")]
        public GameObject hideWhenFinished;

        private void Start()
        {
            if (resultsRoot != null) resultsRoot.SetActive(false);
        }

        private void OnEnable()
        {
            playAgainButton.Clicked += OnPlayAgain;
            quitButton.Clicked += OnQuit;
            GameEvents.GameStateChanged += OnGameStateChanged;
        }

        private void OnDisable()
        {
            playAgainButton.Clicked -= OnPlayAgain;
            quitButton.Clicked -= OnQuit;
            GameEvents.GameStateChanged -= OnGameStateChanged;
        }

        private void OnPlayAgain(Clickable button) => GameManager.Instance.RestartGame();

        private void OnQuit(Clickable button) => GameManager.Instance.QuitGame();

        private void OnGameStateChanged(GameState state)
        {
            // Wait a moment so the session tracker has saved the run before we read it.
            if (state != GameState.Finished) return;
            if (resultsRoot != null) resultsRoot.SetActive(true);
            if (hideWhenFinished != null) hideWhenFinished.SetActive(false);
            Invoke(nameof(ShowResults), 0.2f);
        }

        private void ShowResults()
        {
            RunRecord run = SessionTracker.Instance.CurrentRun;
            SaveData save = SessionTracker.Instance.LastSave;
            bool newRecord = run.score >= save.bestScore;

            summaryLabel.text =
                $"You escaped the museum!\n\n" +
                $"Score: {run.score}{(newRecord ? "  (new record!)" : "")}\n" +
                $"Time: {TimeFormat.Clock(run.seconds)}\n" +
                $"Artworks read: {run.artworksRead}\n" +
                $"Best score: {save.bestScore}";

            var details = new StringBuilder("How it went\n\n");
            foreach (PuzzleRecord puzzle in run.puzzles)
            {
                details.AppendLine($"{puzzle.puzzleId} - {TimeFormat.Clock(puzzle.seconds)}, " +
                                   $"{puzzle.attempts} wrong{(puzzle.hintUsed ? ", hint used" : "")}");
            }
            detailsLabel.text = details.ToString();
        }
    }
}
