using UnityEngine;
using UnityEngine.UI;

namespace EduGallery
{
    /// <summary>
    /// Shared logic of every puzzle: state, attempts, time spent and the hint timer.
    /// A new puzzle only has to call <see cref="Solve"/> and <see cref="Fail"/>.
    /// </summary>
    public abstract class PuzzleBase : MonoBehaviour
    {
        [Header("Description")]
        public string puzzleId;
        public string title;
        [TextArea(2, 5)] public string instructions;
        [TextArea(2, 5)] public string hint;
        [TextArea(2, 5)] public string solvedText;
        [Tooltip("Instructions for VR players, when they differ from the desktop ones. Empty: same text.")]
        [TextArea(2, 5)] public string vrInstructions;
        [Tooltip("Hint for VR players, when it differs from the desktop one. Empty: same text.")]
        [TextArea(2, 5)] public string vrHint;
        public ArtworkData artwork;

        [Header("Hint rules")]
        [Tooltip("Seconds without a solution before the hint appears.")]
        public float hintDelay = 45f;
        [Tooltip("Wrong attempts before the hint appears.")]
        public int wrongAttemptsForHint = 3;

        [Header("Scene references")]
        [Tooltip("Text near the puzzle that shows instructions, hint and result.")]
        public Text statusLabel;
        [Tooltip("Tutorial puzzles do not change the score.")]
        public bool countsForScore = true;

        public bool IsActive { get; private set; }
        public bool IsSolved { get; private set; }
        public bool HintWasShown { get; private set; }
        public int Attempts { get; private set; }
        /// <summary>Time since the player started working on this puzzle (not since entering the room).</summary>
        public float SecondsSpent { get; private set; }
        /// <summary>True when the hint appeared before the player touched the puzzle: it costs no points.</summary>
        public bool HintIsFree { get; private set; }

        /// <summary>True when the player is in VR and this puzzle has a VR hint: Marcus says its own recording.</summary>
        public bool UsesVRHint => IsVR && !string.IsNullOrWhiteSpace(vrHint);

        /// <summary>The hint for the platform of the player.</summary>
        public string Hint => UsesVRHint ? vrHint : hint;

        /// <summary>The instructions for the platform of the player.</summary>
        protected string Instructions => IsVR && !string.IsNullOrWhiteSpace(vrInstructions) ? vrInstructions : instructions;

        /// <summary>What the label shows before the hint. Puzzles with steps show the current step.</summary>
        protected virtual string CurrentInstructions => Instructions;

        protected static bool IsVR => PlayerRig.Current is VRPlayer;

        private bool started;
        private float idleSeconds;

        /// <summary>Called by the room when the player enters it.</summary>
        public void Activate()
        {
            if (IsSolved) return;
            IsActive = true;
            OnActivated();
            SetStatus(CurrentInstructions);
        }

        protected virtual void OnActivated() { }

        /// <summary>Runs every frame while the puzzle is active and not solved.</summary>
        protected virtual void Tick() { }

        private void Update()
        {
            if (!IsActive || IsSolved) return;
            // A room has several puzzles: the clock of a puzzle runs only once the player works on it.
            if (started) SecondsSpent += Time.deltaTime;
            else idleSeconds += Time.deltaTime;
            Tick();
            if (HintWasShown) return;
            if (SecondsSpent >= hintDelay || Attempts >= wrongAttemptsForHint) ShowHint();
            else if (!started && idleSeconds >= hintDelay * 2f)
            {
                // The player has not found how to begin: help for free.
                HintIsFree = true;
                ShowHint();
            }
        }

        /// <summary>Puzzles call this at the first action of the player on them.</summary>
        protected void MarkStarted() => started = true;

        protected void Solve()
        {
            if (IsSolved) return;
            IsSolved = true;
            SetStatus(string.IsNullOrEmpty(solvedText) ? "Solved!" : solvedText);
            GameEvents.RaisePuzzleSolved(this);
        }

        protected void Fail()
        {
            if (IsSolved) return;
            MarkStarted();
            Attempts++;
            GameEvents.RaiseWrongAnswer(this);
        }

        private void ShowHint()
        {
            HintWasShown = true;
            SetStatus($"{CurrentInstructions}\n\nHint: {Hint}");
            GameEvents.RaiseHintShown(this);
        }

        protected void SetStatus(string text)
        {
            if (statusLabel != null) statusLabel.text = text;
        }
    }
}
