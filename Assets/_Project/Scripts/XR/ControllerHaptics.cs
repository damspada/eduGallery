using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

namespace EduGallery
{
    /// <summary>
    /// Feedback in the hands: the controllers vibrate when a piece clicks into place, when an answer is wrong
    /// (two short pulses) and when a puzzle is solved (one long pulse). Added by <see cref="VRPlayer"/>.
    /// </summary>
    public class ControllerHaptics : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float snapStrength = 0.35f;
        [SerializeField] private float snapSeconds = 0.06f;
        [SerializeField, Range(0f, 1f)] private float wrongStrength = 0.5f;
        [SerializeField] private float wrongSeconds = 0.07f;
        [SerializeField, Range(0f, 1f)] private float solvedStrength = 0.6f;
        [SerializeField] private float solvedSeconds = 0.3f;

        private HapticImpulsePlayer[] hands;

        private void Start() => hands = GetComponentsInChildren<HapticImpulsePlayer>(true);

        private void OnEnable()
        {
            GameEvents.ObjectSnapped += OnObjectSnapped;
            GameEvents.WrongAnswer += OnWrongAnswer;
            GameEvents.PuzzleSolved += OnPuzzleSolved;
        }

        private void OnDisable()
        {
            GameEvents.ObjectSnapped -= OnObjectSnapped;
            GameEvents.WrongAnswer -= OnWrongAnswer;
            GameEvents.PuzzleSolved -= OnPuzzleSolved;
        }

        private void OnObjectSnapped(Grabbable grabbable) => Pulse(snapStrength, snapSeconds);

        private void OnWrongAnswer(PuzzleBase puzzle) => StartCoroutine(DoublePulse());

        private void OnPuzzleSolved(PuzzleBase puzzle) => Pulse(solvedStrength, solvedSeconds);

        private IEnumerator DoublePulse()
        {
            Pulse(wrongStrength, wrongSeconds);
            yield return new WaitForSeconds(wrongSeconds + 0.08f);
            Pulse(wrongStrength, wrongSeconds);
        }

        private void Pulse(float strength, float seconds)
        {
            if (hands == null) return;
            foreach (HapticImpulsePlayer hand in hands)
                if (hand != null && hand.isActiveAndEnabled) hand.SendHapticImpulse(strength, seconds);
        }
    }
}
