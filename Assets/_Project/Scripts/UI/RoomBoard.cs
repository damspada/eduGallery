using UnityEngine;
using UnityEngine.UI;

namespace EduGallery
{
    /// <summary>
    /// The information board of a room: introduction, progress, score and time.
    /// It is a board in the world, so it is readable on desktop and in VR.
    /// </summary>
    public class RoomBoard : MonoBehaviour
    {
        public RoomManager room;
        public Text titleLabel;
        public Text bodyLabel;
        public Text statsLabel;

        // What the board shows now: the text is built again only when one of these changes.
        private int shownSolved = -1, shownScore = -1, shownSecond = -1;

        private void Start()
        {
            titleLabel.text = room.roomName;
            bodyLabel.text = room.introduction;
        }

        private void Update()
        {
            if (GameManager.Instance == null || ScoreManager.Instance == null) return;
            int solved = room.SolvedCount;
            int score = ScoreManager.Instance.Score;
            int second = Mathf.FloorToInt(GameManager.Instance.ElapsedSeconds);
            if (solved == shownSolved && score == shownScore && second == shownSecond) return;
            shownSolved = solved;
            shownScore = score;
            shownSecond = second;

            string progress = room.puzzles.Length == 0
                ? ""
                : room.IsCompleted
                    ? "All puzzles solved! The door is open.\n"
                    : $"Puzzles solved: {solved}/{room.puzzles.Length}\n";
            statsLabel.text = $"{progress}Score: {score}   Time: {TimeFormat.Clock(GameManager.Instance.ElapsedSeconds)}";
        }
    }
}
