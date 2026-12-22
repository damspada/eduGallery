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
            continueButton.gameObject.SetActive(SaveSystem.Load().hasCheckpoint);
            ShowInfo();
            GameSettings.Changed += ShowInfo;
        }

        private void OnDestroy() => GameSettings.Changed -= ShowInfo;

        private void ShowInfo()
        {
            SaveData save = SaveSystem.Load();
            infoLabel.text = save.runs.Count == 0
                ? Localization.T("Explore four art eras.\nSolve the puzzles to open each door.")
                : Localization.F("Best score: {0}\nBest time: {1}\nGames played: {2}",
                    save.bestScore, TimeFormat.Clock(save.bestSeconds), save.runs.Count);
        }

        private void OnStart(Clickable button) => GameManager.Instance.StartNewGame();

        private void OnContinue(Clickable button) => GameManager.Instance.ContinueGame();

        private void OnQuit(Clickable button) => GameManager.Instance.QuitGame();

        private void OnGameStateChanged(GameState state) => menuRoot.SetActive(state == GameState.MainMenu);
    }
}
