using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace EduGallery
{
    /// <summary>The final screen: score, time, medals, records, how each puzzle went and one piece of advice.</summary>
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

        /// <summary>A medal for each puzzle: gold without hints and with at most one mistake.</summary>
        public enum Medal { Bronze, Silver, Gold }

        public static Medal MedalFor(PuzzleRecord puzzle)
        {
            if (!puzzle.hintUsed && puzzle.attempts <= 1) return Medal.Gold;
            if (puzzle.attempts <= 3) return Medal.Silver;
            return Medal.Bronze;
        }

        private void ShowResults()
        {
            RunRecord run = SessionTracker.Instance.CurrentRun;
            SaveData save = SessionTracker.Instance.LastSave;
            bool newRecord = run.score > SessionTracker.Instance.PreviousBestScore;

            var puzzles = new Dictionary<string, PuzzleBase>();
            foreach (PuzzleBase puzzle in FindObjectsByType<PuzzleBase>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                puzzles[puzzle.puzzleId] = puzzle;

            int[] medals = new int[3];
            PuzzleRecord hardest = null;
            var details = new StringBuilder(Localization.T("How it went") + "\n\n");
            foreach (PuzzleRecord record in run.puzzles)
            {
                Medal medal = MedalFor(record);
                medals[(int)medal]++;
                if (medal != Medal.Gold && (hardest == null || Difficulty(record) > Difficulty(hardest))) hardest = record;
                string title = puzzles.TryGetValue(record.puzzleId, out PuzzleBase found) && !string.IsNullOrEmpty(found.title)
                    ? found.title : record.puzzleId;
                details.Append($"{Localization.T(medal.ToString())}  -  {Localization.T(title)} ({Localization.T(record.room)})  " +
                               TimeFormat.Clock(record.seconds));
                if (record.attempts > 0) details.Append(", " + Localization.F("{0} wrong", record.attempts));
                if (record.hintUsed) details.Append(", " + Localization.T("hint"));
                details.AppendLine();
            }
            detailsLabel.text = details.ToString();

            summaryLabel.text =
                Localization.T("You escaped the museum!") + "\n\n" +
                Localization.F("Score: {0}", run.score) + (newRecord ? "  " + Localization.T("(new record!)") : "") + "\n" +
                Localization.F("Time: {0}", TimeFormat.Clock(run.seconds)) + "\n" +
                Localization.F("Artworks read: {0} / {1}", run.artworksRead, ArtworksOnShow()) + "\n" +
                Localization.F("Medals: {0} gold, {1} silver, {2} bronze",
                    medals[(int)Medal.Gold], medals[(int)Medal.Silver], medals[(int)Medal.Bronze]) + "\n" +
                Localization.F("Best score: {0}", Mathf.Max(save.bestScore, run.score)) + "\n\n" +
                (run.puzzles.Count == 0 ? "" : Advice(hardest, puzzles));
        }

        private static int Difficulty(PuzzleRecord record) => record.attempts + (record.hintUsed ? 3 : 0);

        /// <summary>One sentence for the player, from the puzzle that was hardest for them.</summary>
        private static string Advice(PuzzleRecord hardest, Dictionary<string, PuzzleBase> puzzles)
        {
            if (hardest == null) return Localization.T("A perfect visit: every puzzle solved without help!");
            ArtworkData artwork = puzzles.TryGetValue(hardest.puzzleId, out PuzzleBase puzzle) ? puzzle.artwork : null;
            string room = Localization.T(hardest.room);
            return artwork != null
                ? Localization.F("Next time, look again at \"{0}\" in {1}: it was your hardest puzzle.",
                    Localization.T(artwork.title), room)
                : Localization.F("Next time, take your time in {0}: it had your hardest puzzle.", room);
        }

        /// <summary>How many different artworks have a plaque in the museum.</summary>
        private static int ArtworksOnShow()
        {
            var artworks = new HashSet<ArtworkData>();
            foreach (ArtworkDisplay display in FindObjectsByType<ArtworkDisplay>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (display.artwork != null) artworks.Add(display.artwork);
            return artworks.Count;
        }
    }
}
