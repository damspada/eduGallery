using UnityEngine;

namespace EduGallery
{
    /// <summary>
    /// Frames per second at the top of the screen, only on the phone (see <see cref="TouchControls"/>).
    /// Tap it to change the limit: 60 (cooler phone) or 120 (how fast it can really go).
    /// The same numbers go to the log every few seconds, with the name of the room.
    /// </summary>
    public class FrameRateLabel : MonoBehaviour
    {
        private const float LabelSeconds = 0.5f;
        private const float LogSeconds = 5f;

        private readonly FrameTiming[] timings = new FrameTiming[1];
        private GUIStyle style;
        private string text = "";
        private int labelFrames, logFrames;
        private float labelTime, logTime, slowest;
        private double cpu, gpu;

        public Rect Area
        {
            get
            {
                float scale = TouchControls.Scale;
                return new Rect(Screen.width / 2f - 110f * scale, Screen.height - Screen.safeArea.yMax + 6f * scale,
                    220f * scale, 26f * scale);
            }
        }

        private void Start()
        {
            Application.targetFrameRate = 60;   // without this Android stays at 30
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        public void ChangeLimit() => Application.targetFrameRate = Application.targetFrameRate == 60 ? 120 : 60;

        private void Update()
        {
            float seconds = Time.unscaledDeltaTime;
            labelFrames++;
            labelTime += seconds;
            logFrames++;
            logTime += seconds;
            slowest = Mathf.Max(slowest, seconds);
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
            {
                cpu = timings[0].cpuMainThreadFrameTime;
                gpu = timings[0].gpuFrameTime;
            }

            if (labelTime >= LabelSeconds)
            {
                text = $"{labelFrames / labelTime:0} / {Application.targetFrameRate} FPS   GPU {gpu:0.0} ms";
                labelFrames = 0;
                labelTime = 0f;
            }
            if (logTime < LogSeconds) return;
            GameManager game = GameManager.Instance;
            string room = game != null && game.CurrentRoom != null ? game.CurrentRoom.roomName : "-";
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, this,
                "[Phone] {0}: {1:0.0} fps, slowest {2:0.0} ms, CPU {3:0.0} ms, GPU {4:0.0} ms",
                room, logFrames / logTime, slowest * 1000f, cpu, gpu);
            logFrames = 0;
            logTime = slowest = 0f;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            style.fontSize = Mathf.RoundToInt(13f * TouchControls.Scale);
            GUI.color = new Color(0f, 0f, 0f, 0.4f);
            GUI.DrawTexture(Area, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(Area, text, style);
        }
    }
}
