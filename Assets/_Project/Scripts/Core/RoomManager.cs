using System.Linq;
using UnityEngine;

namespace EduGallery
{
    /// <summary>One room of the museum: it owns its puzzles and opens its door when they are all solved.</summary>
    public class RoomManager : MonoBehaviour
    {
        public string roomName;
        [TextArea(2, 6)] public string introduction;
        [Tooltip("What the guide says when the player comes in: the story of the room.")]
        [TextArea(2, 6)] public string guideLine;
        [Tooltip("Where the guide floats in this room.")]
        public Transform guidePoint;
        public Transform spawnPoint;
        public PuzzleBase[] puzzles;
        public ExitDoor door;
        [Tooltip("Set when this is not a room of its own but a moment in another room (the finale, in the lobby).")]
        public RoomManager sameSpaceAs;

        /// <summary>The room that has the walls and the lamps.</summary>
        public RoomManager Space => sameSpaceAs != null ? sameSpaceAs : this;

        public int SolvedCount => puzzles.Count(p => p.IsSolved);
        public bool IsCompleted => puzzles.Length > 0 && SolvedCount == puzzles.Length;

        private void OnEnable() => GameEvents.PuzzleSolved += OnPuzzleSolved;

        private void OnDisable() => GameEvents.PuzzleSolved -= OnPuzzleSolved;

        private Light[] lights;

        /// <summary>
        /// Switches the lamps of the room on or off. Only the rooms around the player are lit:
        /// it is faster (important on the headset) and the shadows of all the rooms do not have to share one texture.
        /// </summary>
        public void SetLit(bool lit)
        {
            if (lights == null)
                lights = GetComponentsInChildren<Light>(true)
                    .Where(l => l.GetComponentInParent<UVFlashlight>() == null).ToArray();
            foreach (Light lamp in lights) lamp.enabled = lit;
        }

        /// <summary>Called by the GameManager when the player arrives in this room.</summary>
        public void Enter()
        {
            foreach (var puzzle in puzzles) puzzle.Activate();
            GameEvents.RaiseRoomEntered(this);
        }

        private void OnPuzzleSolved(PuzzleBase puzzle)
        {
            if (!puzzles.Contains(puzzle) || !IsCompleted) return;
            if (door != null) door.Open();
            GameEvents.RaiseRoomCompleted(this);
        }
    }
}
