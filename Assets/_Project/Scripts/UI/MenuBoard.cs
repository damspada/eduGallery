using UnityEngine;
using UnityEngine.UI;

namespace EduGallery
{
    /// <summary>The start menu, shown on a board in the lobby.</summary>
    public class MenuBoard : MonoBehaviour
    {
        public Text infoLabel;
        public Clickable startButton;
        public Clickable continueButton;
        public Clickable quitButton;
        [Tooltip("Everything that disappears when the game starts.")]
        public GameObject menuRoot;

        private void OnEnable()
        {
            startButton.Clicked += OnStart;
            continueButton.Clicked += OnContinue;
            quitButton.Clicked += OnQuit;
            GameEvents.GameStateChanged += OnGameStateChanged;
        }

        private void OnDisable()
        {
            startButton.Clicked -= OnStart;
            continueButton.Clicked -= OnContinue;
            quitButton.Clicked -= OnQuit;
            GameEvents.GameStateChanged -= OnGameStateChanged;
        }

        private void Start()
        {
            SaveData save = SaveSystem.Load();
            continueButton.gameObject.SetActive(save.hasCheckpoint);
            infoLabel.text = save.runs.Count == 0
                ? "Explore four art eras.\nSolve the puzzles to open each door."
                : $"Best score: {save.bestScore}\nBest time: {TimeFormat.Clock(save.bestSeconds)}\nGames played: {save.runs.Count}";
        }

        private void OnStart(Clickable button) => GameManager.Instance.StartNewGame();

        private void OnContinue(Clickable button) => GameManager.Instance.ContinueGame();

        private void OnQuit(Clickable button) => GameManager.Instance.QuitGame();

        private void OnGameStateChanged(GameState state) => menuRoot.SetActive(state == GameState.MainMenu);
    }
}
