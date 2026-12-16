using UnityEngine;

namespace EduGallery
{
    /// <summary>
    /// "Look closely": the player finds details of a painting by looking at them for a moment.
    /// It uses the head direction, so it works with the headset and with the mouse.
    /// </summary>
    public class GazeSearchPuzzle : PuzzleBase
    {
        [Header("Gaze search puzzle")]
        public Transform[] details;
        public string[] clues;
        [Tooltip("One marker per detail, shown when the detail is found.")]
        public GameObject[] markers;
        [SerializeField] private float dwellSeconds = 1.2f;
        [SerializeField] private float gazeAngle = 4f;
        [SerializeField] private float maxDistance = 6f;

        private int current;
        private float gazeTime;

        protected override void OnActivated() => ShowCurrentClue();

        protected override void Tick()
        {
            if (PlayerRig.Current == null) return;
            Transform head = PlayerRig.Current.Head;
            Vector3 toDetail = details[current].position - head.position;
            bool looking = toDetail.magnitude <= maxDistance
                           && Vector3.Angle(head.forward, toDetail) <= gazeAngle;

            if (looking) MarkStarted();
            gazeTime = looking ? gazeTime + Time.deltaTime : 0f;
            if (gazeTime >= dwellSeconds) DetailFound();
        }

        private void DetailFound()
        {
            markers[current].SetActive(true);
            gazeTime = 0f;
            current++;
            if (current >= details.Length) Solve();
            else ShowCurrentClue();
        }

        private void ShowCurrentClue()
        {
            instructions = $"Look at the painting and find ({current + 1}/{details.Length}):\n{clues[current]}";
            // A hint that was already shown stays visible for the next details.
            SetStatus(HintWasShown ? $"{instructions}\n\nHint: {hint}" : instructions);
        }
    }
}
