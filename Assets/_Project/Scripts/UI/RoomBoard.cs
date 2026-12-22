using TMPro;
using UnityEngine;

namespace EduGallery
{
    /// <summary>
    /// The information board of a room: introduction, progress, score and time.
    /// It is a board in the world, so it is readable on desktop and in VR.
    /// </summary>
    public class RoomBoard : MonoBehaviour
    {
        public RoomManager room;
        public TMP_Text titleLabel;
        public TMP_Text bodyLabel;
        public TMP_Text statsLabel;

        // What the board shows now: the text is built again only when one of these changes.
        private int shownSolved = -1, shownScore = -1, shownSecond = -1;

        private void Start() => ShowTexts();

        private void OnEnable()
        {
            GameSettings.Changed += ShowTexts;
            GameEvents.RoomEntered += OnRoomEntered;
        }

        private void OnDisable()
        {
            GameSettings.Changed -= ShowTexts;
            GameEvents.RoomEntered -= OnRoomEntered;
        }

        /// <summary>The lobby is also the final hall: its board follows the moment of the game.</summary>
        private void OnRoomEntered(RoomManager entered)
        {
            if (entered.Space != room.Space || entered == room) return;
            room = entered;
            shownSolved = -1;
            ShowTexts();
        }

        private void ShowTexts()
        {
            titleLabel.text = Localization.T(room.roomName);
            bodyLabel.text = Localization.T(room.introduction);
            shownSecond = -1;   // the stats too, next frame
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
                    ? Localization.T("All puzzles solved! The door is open.") + "\n"
                    : Localization.F("Puzzles solved: {0}/{1}", solved, room.puzzles.Length) + "\n";
            statsLabel.text = progress + Localization.F("Score: {0}", score) + "   " +
                              Localization.F("Time: {0}", TimeFormat.Clock(GameManager.Instance.ElapsedSeconds));
        }
    }
}
