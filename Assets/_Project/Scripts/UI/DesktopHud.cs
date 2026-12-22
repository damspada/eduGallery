using UnityEngine;

namespace EduGallery
{
    /// <summary>Score, time and room name in the corner of the screen (desktop only).</summary>
    public class DesktopHud : MonoBehaviour
    {
        private GUIStyle style;
        private string text = "";
        private int shownScore = -1, shownSecond = -1, shownRoom = -1;
        private Language shownLanguage;

        private void OnGUI()
        {
            var game = GameManager.Instance;
            if (game == null || game.State != GameState.Playing || ScoreManager.Instance == null) return;

            style ??= new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
            // The text is built again only when something on it changes (once a second for the clock).
            int second = Mathf.FloorToInt(game.ElapsedSeconds);
            if (second != shownSecond || ScoreManager.Instance.Score != shownScore || game.CurrentRoomIndex != shownRoom
                || shownLanguage != Localization.Current)
            {
                shownSecond = second;
                shownScore = ScoreManager.Instance.Score;
                shownRoom = game.CurrentRoomIndex;
                shownLanguage = Localization.Current;
                text = Localization.T(game.CurrentRoom.roomName) + "\n" +
                       Localization.F("Score: {0}", shownScore) + "\n" +
                       Localization.F("Time: {0}", TimeFormat.Clock(game.ElapsedSeconds));
            }
            float scale = TouchControls.Scale;   // 1 on a PC
            style.fontSize = Mathf.RoundToInt(18 * scale);
            GUI.Label(new Rect(Screen.safeArea.xMin + 16 * scale, 12 * scale, 400 * scale, 90 * scale), text, style);
        }
    }
}
