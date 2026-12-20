using UnityEngine;

namespace EduGallery
{
    /// <summary>
    /// A small burst of golden sparkles at a puzzle when it is solved: the reward is seen as well as heard.
    /// One particle system in the scene (see Prefabs/SolveSparkles) is moved to the solved puzzle.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class SolveEffect : MonoBehaviour
    {
        [Tooltip("How far in front of the puzzle text the sparkles appear (metres).")]
        [SerializeField] private float offset = 0.25f;

        private ParticleSystem sparkles;

        private void Awake() => sparkles = GetComponent<ParticleSystem>();

        private void OnEnable() => GameEvents.PuzzleSolved += OnPuzzleSolved;

        private void OnDisable() => GameEvents.PuzzleSolved -= OnPuzzleSolved;

        private void OnPuzzleSolved(PuzzleBase puzzle)
        {
            // The text of a puzzle hangs next to it, facing the player: the burst comes out of it.
            Transform place = puzzle.statusLabel != null ? puzzle.statusLabel.transform : puzzle.transform;
            Vector3 towardsPlayer = -place.forward;
            if (puzzle.statusLabel == null && PlayerRig.Current != null)
                towardsPlayer = (PlayerRig.Current.Head.position - place.position).normalized;
            transform.position = place.position + towardsPlayer * offset;
            sparkles.Play();
        }
    }
}
