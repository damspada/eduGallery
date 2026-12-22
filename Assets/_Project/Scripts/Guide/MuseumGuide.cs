using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

namespace EduGallery
{
    /// <summary>
    /// Marcus, the marble bust that guides the player. He sleeps on his pedestal in the lobby, wakes up when the
    /// game starts, flies from room to room and tells the story: what happened in each room and a fact about
    /// every puzzle that is solved.
    ///
    /// When a hint appears he says it, and the first time a lost object comes back he tells the player.
    /// In the lobby he explains the controls, and he reads aloud the plaque of every artwork the player opens.
    ///
    /// Voice: every line has a name (see <see cref="RoomLineId"/>, <see cref="PuzzleLineId"/> and
    /// <see cref="HintLineId"/>). If a sound file with that name is in Resources/Voice, it is played.
    /// If not, only the subtitles are shown. The volume and the subtitles follow the options of the player.
    /// </summary>
    public class MuseumGuide : MonoBehaviour
    {
        /// <summary>The English voice. The French one is in Voice/fr (see <see cref="Localization.VoiceFolder"/>).</summary>
        public const string VoiceFolder = "Voice";
        public const string DoorOpenLineId = "door_open";
        public const string ItemReturnedLineId = "item_returned";
        public const string ControlsVRLineId = "controls_vr";
        public const string ControlsDesktopLineId = "controls_desktop";
        private const string ArtworkLinePrefix = "art_";

        [Header("Parts")]
        [Tooltip("The bust. It nods and spins inside the guide, which only moves and turns to the player.")]
        public Transform body;
        [Tooltip("The lamp of the face: from above and from one side, so the features have shadows.")]
        public Light faceLight;
        [Tooltip("A warm edge of light from behind. It pulses with the voice.")]
        public Light glow;
        public GameObject subtitlePanel;
        public TMP_Text subtitle;
        public AudioSource voice;
        [Tooltip("Where the guide sleeps before the game starts.")]
        public Transform restPoint;

        [Header("Story")]
        [TextArea(1, 3)] public string doorOpenLine = "The door is open! On we go.";
        [TextArea(1, 3)] public string itemReturnedLine = "Oops! That one wandered off. I put it back in its place.";
        [Tooltip("Said in the lobby, after the welcome, to players in VR.")]
        [TextArea(2, 5)] public string controlsLineVR =
            "Your controllers: the grip button on the side takes things, and the trigger under your finger presses " +
            "buttons and opens the plaques. To move, push a stick forward, aim at the floor and let go. " +
            "Push the right stick to the side to turn. The menu button on the left controller pauses the game.";
        [Tooltip("Said in the lobby, after the welcome, to players on a computer.")]
        [TextArea(2, 5)] public string controlsLineDesktop =
            "Walk with the W, A, S and D keys and look around with the mouse. Click to take things, press buttons " +
            "and open the plaques. Press Escape to pause the game.";

        [Header("Movement")]
        [SerializeField] private float flySpeed = 3.5f;
        [SerializeField] private float turnSpeed = 4f;
        [SerializeField] private float bobHeight = 0.04f;
        [SerializeField] private float secondsPerLetter = 0.06f;

        [Header("Light")]
        [SerializeField] private float faceIntensity = 0.55f;
        [SerializeField] private float glowSilent = 0.4f;
        [SerializeField] private float glowTalking = 1.1f;

        private struct Line
        {
            public string id;
            public string text;
        }

        private readonly List<Line> waiting = new List<Line>();
        private readonly Queue<string> sentences = new Queue<string>();
        private readonly Queue<Vector3> path = new Queue<Vector3>();
        private readonly float[] samples = new float[128];

        private bool awake;
        private float sentenceEnd;
        private float secondsPerLetterNow;
        private float spinLeft;
        private float hopTime = -1f;
        private float talk;         // 0 = silent, 1 = talking: the bust nods and glows more
        private Vector3 hoverPoint;
        private bool toldAboutLostObjects;
        private string currentLineId = "";

        public bool IsSpeaking => sentences.Count > 0 || Time.time < sentenceEnd;

        /// <summary>The name of the sound file for the line said when the player enters a room.</summary>
        public static string RoomLineId(RoomManager room) => "room_" + Slug(room.roomName);

        /// <summary>The name of the sound file for the golden letter of a completed room.</summary>
        public static string LetterLineId(RoomManager room) => "letter_" + Slug(room.roomName);

        /// <summary>The name of the sound file for the fact told when a puzzle is solved.</summary>
        public static string PuzzleLineId(PuzzleBase puzzle) => "solved_" + Slug(puzzle.puzzleId);

        /// <summary>The name of the sound file for the hint of a puzzle ("_vr" at the end for the VR version).</summary>
        public static string HintLineId(PuzzleBase puzzle) =>
            "hint_" + Slug(puzzle.puzzleId) + (puzzle.UsesVRHint ? "_vr" : "");

        /// <summary>The name of the sound file for the plaque of an artwork (from the name of its data asset).</summary>
        public static string ArtworkLineId(ArtworkData artwork) => ArtworkLinePrefix + Slug(artwork.name);

        /// <summary>What Marcus reads from the plaque of an artwork.</summary>
        public static string ArtworkLine(ArtworkData artwork) =>
            Localization.F("{0}, by {1}.", Localization.T(artwork.title), Localization.T(artwork.artist)) + " " +
            Localization.T(artwork.description);

        private static string Slug(string name) => Sounds.Slug(name);

        private void OnEnable()
        {
            GameEvents.GameStateChanged += OnGameStateChanged;
            GameEvents.RoomEntered += OnRoomEntered;
            GameEvents.PuzzleSolved += OnPuzzleSolved;
            GameEvents.RoomCompleted += OnRoomCompleted;
            GameEvents.HintShown += OnHintShown;
            GameEvents.ObjectRecovered += OnObjectRecovered;
            GameEvents.ArtworkInspected += OnArtworkInspected;
            GameEvents.ArtworkClosed += OnArtworkClosed;
            GameSettings.Changed += ApplySettings;
        }

        private void OnDisable()
        {
            GameEvents.GameStateChanged -= OnGameStateChanged;
            GameEvents.RoomEntered -= OnRoomEntered;
            GameEvents.PuzzleSolved -= OnPuzzleSolved;
            GameEvents.RoomCompleted -= OnRoomCompleted;
            GameEvents.HintShown -= OnHintShown;
            GameEvents.ObjectRecovered -= OnObjectRecovered;
            GameEvents.ArtworkInspected -= OnArtworkInspected;
            GameEvents.ArtworkClosed -= OnArtworkClosed;
            GameSettings.Changed -= ApplySettings;
        }

        private void Start()
        {
            hoverPoint = restPoint.position;
            transform.SetPositionAndRotation(restPoint.position, restPoint.rotation);
            subtitlePanel.SetActive(false);
            glow.intensity = 0f;
            faceLight.intensity = 0f;
            ApplySettings();
        }

        private void ApplySettings()
        {
            voice.volume = GameSettings.VoiceVolume;
            if (!GameSettings.Subtitles) subtitlePanel.SetActive(false);
            else if (IsSpeaking) subtitlePanel.SetActive(true);
        }

        // ------------------------------------------------------------------
        // What the guide says, and when
        // ------------------------------------------------------------------

        private void OnGameStateChanged(GameState state)
        {
            if (state != GameState.Playing || awake) return;
            // Waking up: the bust lifts off the pedestal and spins once.
            awake = true;
            spinLeft = 360f;
            GameEvents.RaiseSound(Sounds.MarcusWake, transform.position);
        }

        private void OnRoomEntered(RoomManager room)
        {
            if (!awake) return;
            RoomManager[] rooms = GameManager.Instance.rooms;
            int index = System.Array.IndexOf(rooms, room);
            // The guide flies through the door of the room before, like the player.
            path.Clear();
            if (index > 0 && rooms[index - 1].door != null)
            {
                path.Enqueue(rooms[index - 1].door.transform.position + Vector3.up * 1.5f);
                GameEvents.RaiseSound(Sounds.Whoosh, transform.position);
            }
            hoverPoint = room.guidePoint != null ? room.guidePoint.position : restPoint.position + Vector3.up * 0.35f;
            // A new room: what was left to say about the room before is dropped.
            waiting.Clear();
            sentences.Clear();
            sentenceEnd = 0f;
            voice.Stop();
            Say(RoomLineId(room), room.guideLine);
            // In the lobby: how to play, after the welcome.
            if (index == 0)
            {
                if (PlayerRig.Current is VRPlayer) Say(ControlsVRLineId, controlsLineVR);
                else Say(ControlsDesktopLineId, controlsLineDesktop);
            }
        }

        private void OnPuzzleSolved(PuzzleBase puzzle)
        {
            if (!awake) return;
            hopTime = 0f;
            // The fact comes before "the door is open", also when the room was completed by this puzzle.
            var line = new Line { id = PuzzleLineId(puzzle), text = puzzle.solvedText };
            int doorLine = waiting.FindIndex(l => l.id == DoorOpenLineId);
            if (string.IsNullOrWhiteSpace(line.text)) return;
            if (doorLine >= 0) waiting.Insert(doorLine, line);
            else waiting.Add(line);
        }

        private void OnRoomCompleted(RoomManager room)
        {
            // The tutorial has its own "well done" line; the final lock ends the game.
            RoomManager[] rooms = GameManager.Instance.rooms;
            if (!awake || room == rooms[0] || room == rooms[rooms.Length - 1]) return;
            Say(DoorOpenLineId, doorOpenLine);
            Say(LetterLineId(room), room.completedLine);
        }

        private void OnHintShown(PuzzleBase puzzle)
        {
            if (!awake || string.IsNullOrWhiteSpace(puzzle.Hint)) return;
            Say(HintLineId(puzzle), puzzle.Hint);
        }

        // Marcus reads the plaque aloud (it helps young and weak readers). Opening another plaque replaces it.
        private void OnArtworkInspected(ArtworkData artwork)
        {
            if (!awake || artwork == null) return;
            StopReadingArtworks();
            Say(ArtworkLineId(artwork), ArtworkLine(artwork));
        }

        private void OnArtworkClosed(ArtworkData artwork)
        {
            if (artwork == null) return;
            string id = ArtworkLineId(artwork);
            waiting.RemoveAll(l => l.id == id);
            if (currentLineId == id) StopCurrentLine();
        }

        private void StopReadingArtworks()
        {
            waiting.RemoveAll(l => l.id.StartsWith(ArtworkLinePrefix));
            if (currentLineId.StartsWith(ArtworkLinePrefix)) StopCurrentLine();
        }

        private void StopCurrentLine()
        {
            sentences.Clear();
            sentenceEnd = 0f;
            voice.Stop();
            currentLineId = "";
        }

        // Only the first time: after that the sound of the object coming back is enough.
        private void OnObjectRecovered(Grabbable grabbable)
        {
            if (!awake || toldAboutLostObjects) return;
            toldAboutLostObjects = true;
            Say(ItemReturnedLineId, itemReturnedLine);
        }

        public void Say(string id, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            waiting.Add(new Line { id = id, text = text });
        }

        private void StartNextLine()
        {
            Line line = waiting[0];
            waiting.RemoveAt(0);
            currentLineId = line.id;
            string text = Localization.T(line.text);
            foreach (string sentence in Regex.Split(text.Trim(), @"(?<=[.!?])\s+"))
                if (sentence.Length > 0) sentences.Enqueue(sentence);

            // With a recorded voice the subtitles follow the length of the recording.
            // (A line that is different on a phone has no recording: only the subtitles.)
            AudioClip clip = TouchTexts.For(line.text) == line.text
                ? Resources.Load<AudioClip>($"{Localization.VoiceFolder}/{line.id}")
                : null;
            secondsPerLetterNow = secondsPerLetter;
            if (clip != null)
            {
                voice.Stop();
                voice.clip = clip;
                voice.Play();
                secondsPerLetterNow = clip.length / Mathf.Max(1, text.Length);
            }
            NextSentence();
        }

        private void NextSentence()
        {
            string sentence = sentences.Dequeue();
            subtitle.text = sentence;
            subtitlePanel.SetActive(GameSettings.Subtitles);
            float pause = voice.isPlaying ? 0f : 0.9f;
            sentenceEnd = Time.time + sentence.Length * secondsPerLetterNow + pause;
        }

        // ------------------------------------------------------------------
        // Animation
        // ------------------------------------------------------------------

        private void Update()
        {
            if (!awake) return;

            if (Time.time >= sentenceEnd)
            {
                if (sentences.Count > 0) NextSentence();
                else if (waiting.Count > 0) StartNextLine();
                else subtitlePanel.SetActive(false);
            }

            Fly();
            FaceThePlayer();
            AnimateBody();
        }

        private void Fly()
        {
            Vector3 target = path.Count > 0 ? path.Peek() : hoverPoint;
            transform.position = Vector3.MoveTowards(transform.position, target, flySpeed * Time.deltaTime);
            if (path.Count > 0 && Vector3.Distance(transform.position, target) < 0.05f) path.Dequeue();
        }

        private void FaceThePlayer()
        {
            if (PlayerRig.Current == null) return;
            Vector3 toPlayer = PlayerRig.Current.Head.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toPlayer),
                turnSpeed * Time.deltaTime);
        }

        private void AnimateBody()
        {
            talk = Mathf.MoveTowards(talk, IsSpeaking ? 1f : 0f, Time.deltaTime * 4f);
            float loudness = Loudness();

            // Floating up and down, a small hop when a puzzle is solved.
            float height = Mathf.Sin(Time.time * 1.6f) * bobHeight;
            if (hopTime >= 0f)
            {
                hopTime += Time.deltaTime * 2.2f;
                height += Mathf.Sin(Mathf.Clamp01(hopTime) * Mathf.PI) * 0.22f;
                if (hopTime >= 1f) hopTime = -1f;
            }
            body.localPosition = Vector3.up * height;

            // Nodding while talking; one full turn when waking up.
            float spin = Mathf.Min(spinLeft, 540f * Time.deltaTime);
            spinLeft -= spin;
            float nod = Mathf.Sin(Time.time * 9f) * 5f * talk * loudness;
            float tilt = Mathf.Sin(Time.time * 2.3f) * 3f;
            body.localRotation = Quaternion.Euler(nod, spinLeft, tilt);
            body.localScale = Vector3.one * (1f + 0.04f * talk * loudness);
            float blend = Time.deltaTime * 8f;
            faceLight.intensity = Mathf.Lerp(faceLight.intensity, faceIntensity, blend);
            glow.intensity = Mathf.Lerp(glow.intensity, Mathf.Lerp(glowSilent, glowTalking, talk * loudness), blend);
        }

        /// <summary>How loud the voice is right now (0 to 1). Without a recording: a steady rhythm.</summary>
        private float Loudness()
        {
            if (!voice.isPlaying) return 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 6f));
            voice.GetOutputData(samples, 0);
            float sum = 0f;
            foreach (float sample in samples) sum += sample * sample;
            return Mathf.Clamp01(Mathf.Sqrt(sum / samples.Length) * 8f);
        }
    }
}
