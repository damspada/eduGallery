using UnityEngine;
using UnityEngine.UI;

namespace EduGallery
{
    /// <summary>
    /// A sentence about an artwork with a missing word.
    /// The player places the right word tile in the socket.
    /// </summary>
    public class WordTilePuzzle : PuzzleBase
    {
        [Header("Word tile puzzle")]
        [Tooltip("Use ____ where the word is missing.")]
        [TextArea(2, 4)] public string sentence;
        public string correctWord;
        public SnapSocket socket;
        public Text sentenceLabel;
        [SerializeField] private float ejectDelay = 0.8f;

        private const string Blank = "____";

        private void OnEnable() => socket.Snapped += OnTilePlaced;

        private void OnDisable() => socket.Snapped -= OnTilePlaced;

        private void Start()
        {
            ShowSentence();
            GameSettings.Changed += ShowSentence;
        }

        private void OnDestroy() => GameSettings.Changed -= ShowSentence;

        // The sentence and the word tiles are translated; the word goes in the blank once it is found.
        private void ShowSentence()
        {
            string text = Localization.T(sentence);
            sentenceLabel.text = IsSolved ? text.Replace(Blank, Localization.T(correctWord).ToUpper()) : text;
        }

        private void OnTilePlaced(SnapSocket placedSocket, Grabbable tile)
        {
            if (tile.id == correctWord)
            {
                socket.Locked = true;
                Solve();
                ShowSentence();
            }
            else
            {
                Fail();
                Invoke(nameof(EjectWrongTile), ejectDelay);
            }
        }

        private void EjectWrongTile()
        {
            if (!IsSolved) socket.Eject();
        }
    }
}
