using System.Collections;
using UnityEngine;

namespace EduGallery
{
    /// <summary>
    /// All the sound of the game except the voice of Marcus:
    /// - music: one piece for each room, chosen for its age of art, with a slow crossfade between rooms;
    /// - ambience: the quiet museum at night, plus the background of some rooms (rain, a garden);
    /// - effects: placed in 3D where they happen (the grabbed object, the door, the puzzle), so in VR the player
    ///   hears where to look.
    /// The music gets softer while Marcus talks and muffled while the game is paused.
    /// The files are found by name (see <see cref="Sounds"/>). If an effect file is missing a simple tone is played,
    /// so the game always gives feedback.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AudioManager : MonoBehaviour
    {
        [Header("Mix (multiplied by the volumes in the options)")]
        [SerializeField, Range(0f, 1f)] private float musicLevel = 0.3f;
        [SerializeField, Range(0f, 1f)] private float ambienceLevel = 0.45f;
        [SerializeField, Range(0f, 1f)] private float roomAmbienceLevel = 0.4f;
        [SerializeField, Range(0f, 1f)] private float effectsLevel = 0.9f;
        [Tooltip("Music level while Marcus talks (0-1 of the normal level).")]
        [SerializeField, Range(0f, 1f)] private float duckWhileTalking = 0.4f;
        [Tooltip("Music level while the game is paused (0-1 of the normal level).")]
        [SerializeField, Range(0f, 1f)] private float duckWhilePaused = 0.6f;
        [SerializeField] private float crossfadeSeconds = 3f;

        [Header("3D effects")]
        [SerializeField] private float minDistance = 1.2f;
        [SerializeField] private float maxDistance = 25f;
        [SerializeField] private int voices = 16;

        /// <summary>Two sources that crossfade: the music, or the background of a room.</summary>
        private class Track
        {
            public readonly AudioSource[] sources = new AudioSource[2];
            public readonly float[] fades = new float[2];
            public AudioLowPassFilter[] filters;
            public int current;

            public AudioClip Clip => sources[current].clip;
        }

        private AudioSource ui;
        private AudioSource ambience;
        private Track music;
        private Track roomAmbience;
        private AudioSource[] pool;
        private int nextVoice;
        private MuseumGuide guide;
        private bool paused;
        private float duck = 1f;
        private float muffle;     // 0 = clear, 1 = muffled (paused)

        private const int SampleRate = 44100;
        private AudioClip fallbackCorrect, fallbackWrong, fallbackHint, fallbackDoor, fallbackFinish, fallbackGrab, fallbackPlace;

        private void Awake()
        {
            ui = GetComponent<AudioSource>();
            Setup2D(ui);
            ui.ignoreListenerPause = true;   // the menu clicks are heard while the game is paused

            ambience = Child("Ambience");
            Setup2D(ambience);
            ambience.loop = true;
            music = NewTrack("Music", true);
            roomAmbience = NewTrack("RoomAmbience", false);

            pool = new AudioSource[voices];
            for (int i = 0; i < voices; i++)
            {
                pool[i] = Child("Effect" + i);
                pool[i].spatialBlend = 1f;
                pool[i].rolloffMode = AudioRolloffMode.Logarithmic;
                pool[i].minDistance = minDistance;
                pool[i].maxDistance = maxDistance;
                pool[i].dopplerLevel = 0f;
                pool[i].playOnAwake = false;
            }

            fallbackCorrect = Tone("Correct", new[] { 660f, 880f }, 0.14f);
            fallbackWrong = Tone("Wrong", new[] { 200f, 150f }, 0.18f);
            fallbackHint = Tone("Hint", new[] { 990f }, 0.3f);
            fallbackDoor = Tone("Door", new[] { 220f, 330f, 440f }, 0.2f);
            fallbackFinish = Tone("Finish", new[] { 523f, 659f, 784f, 1047f }, 0.2f);
            fallbackGrab = Tone("Grab", new[] { 420f }, 0.04f);
            fallbackPlace = Tone("Snap", new[] { 700f, 520f }, 0.035f);
        }

        private void Start()
        {
            guide = FindAnyObjectByType<MuseumGuide>();
            AudioClip night = Sounds.Ambience(Sounds.MuseumAmbience);
            if (night != null)
            {
                ambience.clip = night;
                ambience.time = Random.Range(0f, night.length * 0.9f);
                ambience.Play();
            }
            // The lobby music welcomes the player at the start menu.
            if (GameManager.Instance != null && GameManager.Instance.rooms.Length > 0)
                PlayRoom(GameManager.Instance.rooms[0]);
        }

        private void OnEnable()
        {
            GameEvents.PuzzleSolved += OnPuzzleSolved;
            GameEvents.WrongAnswer += OnWrongAnswer;
            GameEvents.HintShown += OnHintShown;
            GameEvents.RoomEntered += PlayRoom;
            GameEvents.RoomCompleted += OnRoomCompleted;
            GameEvents.GameStateChanged += OnGameStateChanged;
            GameEvents.ObjectGrabbed += OnObjectGrabbed;
            GameEvents.ObjectSnapped += OnObjectSnapped;
            GameEvents.ObjectRecovered += OnObjectRecovered;
            GameEvents.SoundRequested += Play;
            GameEvents.PauseChanged += OnPauseChanged;
        }

        private void OnDisable()
        {
            GameEvents.PuzzleSolved -= OnPuzzleSolved;
            GameEvents.WrongAnswer -= OnWrongAnswer;
            GameEvents.HintShown -= OnHintShown;
            GameEvents.RoomEntered -= PlayRoom;
            GameEvents.RoomCompleted -= OnRoomCompleted;
            GameEvents.GameStateChanged -= OnGameStateChanged;
            GameEvents.ObjectGrabbed -= OnObjectGrabbed;
            GameEvents.ObjectSnapped -= OnObjectSnapped;
            GameEvents.ObjectRecovered -= OnObjectRecovered;
            GameEvents.SoundRequested -= Play;
            GameEvents.PauseChanged -= OnPauseChanged;
        }

        // ------------------------------------------------------------------
        // Game events
        // ------------------------------------------------------------------

        private void OnObjectGrabbed(Grabbable grabbable) =>
            PlayAt(Sounds.Effect(Sounds.Grab) ?? fallbackGrab, grabbable.transform.position, 0.55f, 0.08f);

        private void OnObjectSnapped(Grabbable grabbable) =>
            PlayAt(Sounds.Effect(Sounds.Place) ?? fallbackPlace, grabbable.transform.position, 0.9f, 0.06f);

        private void OnObjectRecovered(Grabbable grabbable) =>
            PlayAt(Sounds.Effect(Sounds.ItemReturn), grabbable.transform.position, 0.8f, 0f);

        // The reward is heard clearly wherever the player looks; the hint comes from the puzzle.
        private void OnPuzzleSolved(PuzzleBase puzzle) => PlayUI(Sounds.Effect(Sounds.Correct) ?? fallbackCorrect, 0.8f);

        private void OnWrongAnswer(PuzzleBase puzzle) =>
            PlayAt(Sounds.Effect(Sounds.Wrong) ?? fallbackWrong, puzzle.transform.position, 0.8f, 0.03f);

        private void OnHintShown(PuzzleBase puzzle) =>
            PlayAt(Sounds.Effect(Sounds.Hint) ?? fallbackHint, puzzle.transform.position, 0.7f, 0f);

        private void OnRoomCompleted(RoomManager room)
        {
            Vector3 position = room.door != null ? room.door.transform.position : room.transform.position;
            PlayAt(Sounds.Effect(Sounds.DoorUnlock) ?? fallbackDoor, position, 1f, 0f);
        }

        private void OnGameStateChanged(GameState state)
        {
            if (state != GameState.Finished) return;
            PlayUI(Sounds.Effect(Sounds.Finish) ?? fallbackFinish, 0.8f);
            StartCoroutine(PlayLater(Sounds.Effect(Sounds.Applause), 0.7f, 0.55f));
        }

        private void OnPauseChanged(bool isPaused) => paused = isPaused;

        /// <summary>Music and background of the room the player is in.</summary>
        private void PlayRoom(RoomManager room)
        {
            AudioClip roomMusic = Sounds.Music(room.roomName);
            if (roomMusic != null) CrossfadeTo(music, roomMusic);
            // The finale is in the lobby: it keeps the background of the lobby.
            CrossfadeTo(roomAmbience, Sounds.Ambience(room.Space.roomName));
        }

        // ------------------------------------------------------------------
        // Playing
        // ------------------------------------------------------------------

        /// <summary>An effect by name, at a place in the world. Menu sounds (ui_..., menu_...) are not placed.</summary>
        public void Play(string id, Vector3 position)
        {
            AudioClip clip = Sounds.Effect(id);
            if (id.StartsWith("ui_") || id.StartsWith("menu_")) PlayUI(clip, 0.7f);
            else PlayAt(clip, position, 1f, id == Sounds.Splat || id == Sounds.TileTurn || id == Sounds.Button ? 0.07f : 0.02f);
        }

        private void PlayAt(AudioClip clip, Vector3 position, float volume, float pitchVariation)
        {
            if (clip == null) return;
            AudioSource source = pool[nextVoice];
            nextVoice = (nextVoice + 1) % pool.Length;
            source.transform.position = position;
            source.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
            source.PlayOneShot(clip, volume * effectsLevel * GameSettings.EffectsVolume);
        }

        private void PlayUI(AudioClip clip, float volume)
        {
            if (clip != null) ui.PlayOneShot(clip, volume * effectsLevel * GameSettings.EffectsVolume);
        }

        private IEnumerator PlayLater(AudioClip clip, float seconds, float volume)
        {
            yield return new WaitForSeconds(seconds);
            PlayUI(clip, volume);
        }

        private void CrossfadeTo(Track track, AudioClip clip)
        {
            if (track.Clip == clip && (clip == null || track.sources[track.current].isPlaying)) return;
            track.current = 1 - track.current;
            AudioSource source = track.sources[track.current];
            source.Stop();
            source.clip = clip;
            track.fades[track.current] = 0f;
            if (clip != null) source.Play();
        }

        // ------------------------------------------------------------------
        // Mixing, every frame (also while the game is paused)
        // ------------------------------------------------------------------

        private void Update()
        {
            float step = Time.unscaledDeltaTime;
            bool talking = guide != null && guide.IsSpeaking;
            duck = Mathf.MoveTowards(duck, talking ? duckWhileTalking : 1f, step * (talking ? 2.5f : 0.6f));
            muffle = Mathf.MoveTowards(muffle, paused ? 1f : 0f, step * 3f);

            float musicVolume = musicLevel * GameSettings.MusicVolume * duck * Mathf.Lerp(1f, duckWhilePaused, muffle);
            Mix(music, musicVolume, step);
            float backgroundVolume = GameSettings.EffectsVolume * Mathf.Lerp(1f, 0.5f, muffle);
            Mix(roomAmbience, roomAmbienceLevel * backgroundVolume, step);
            ambience.volume = ambienceLevel * backgroundVolume;
        }

        private void Mix(Track track, float volume, float step)
        {
            for (int i = 0; i < 2; i++)
            {
                track.fades[i] = Mathf.MoveTowards(track.fades[i], i == track.current ? 1f : 0f, step / crossfadeSeconds);
                // Equal-power crossfade: no dip in the middle.
                track.sources[i].volume = volume * Mathf.Sin(track.fades[i] * Mathf.PI * 0.5f);
                if (track.fades[i] <= 0f && i != track.current && track.sources[i].isPlaying) track.sources[i].Stop();
                if (track.filters != null) track.filters[i].cutoffFrequency = Mathf.Lerp(22000f, 900f, muffle);
            }
        }

        // ------------------------------------------------------------------
        // Setup
        // ------------------------------------------------------------------

        private Track NewTrack(string trackName, bool muffled)
        {
            var track = new Track();
            if (muffled) track.filters = new AudioLowPassFilter[2];
            for (int i = 0; i < 2; i++)
            {
                AudioSource source = Child(trackName + (i == 0 ? "A" : "B"));
                Setup2D(source);
                source.loop = true;
                // The music goes on, muffled, in the pause menu.
                source.ignoreListenerPause = true;
                track.sources[i] = source;
                if (muffled) track.filters[i] = source.gameObject.AddComponent<AudioLowPassFilter>();
            }
            return track;
        }

        private AudioSource Child(string childName)
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }

        private static void Setup2D(AudioSource source)
        {
            source.spatialBlend = 0f;
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
        }

        /// <summary>Builds a clip made of short notes played one after the other (used when a file is missing).</summary>
        private static AudioClip Tone(string clipName, float[] notes, float noteSeconds)
        {
            int samplesPerNote = Mathf.RoundToInt(SampleRate * noteSeconds);
            var samples = new float[samplesPerNote * notes.Length];
            for (int n = 0; n < notes.Length; n++)
            {
                for (int i = 0; i < samplesPerNote; i++)
                {
                    float fade = 1f - (float)i / samplesPerNote;
                    samples[n * samplesPerNote + i] =
                        Mathf.Sin(2f * Mathf.PI * notes[n] * i / SampleRate) * fade * 0.4f;
                }
            }
            var clip = AudioClip.Create(clipName, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
