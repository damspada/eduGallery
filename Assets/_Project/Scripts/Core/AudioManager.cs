using UnityEngine;

namespace EduGallery
{
    /// <summary>
    /// Plays the feedback sounds. If no audio clip is assigned, it generates a simple
    /// tone, so the game always has sound even without audio files.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AudioManager : MonoBehaviour
    {
        [Header("Optional clips (leave empty to use generated tones)")]
        [SerializeField] private AudioClip correctClip;
        [SerializeField] private AudioClip wrongClip;
        [SerializeField] private AudioClip hintClip;
        [SerializeField] private AudioClip doorClip;
        [SerializeField] private AudioClip finishClip;
        [SerializeField] private AudioClip grabClip;
        [SerializeField] private AudioClip snapClip;
        [SerializeField] private AudioClip musicClip;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.25f;

        private AudioSource source;
        private const int SampleRate = 44100;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            if (correctClip == null) correctClip = Tone("Correct", new[] { 660f, 880f }, 0.14f);
            if (wrongClip == null) wrongClip = Tone("Wrong", new[] { 200f, 150f }, 0.18f);
            if (hintClip == null) hintClip = Tone("Hint", new[] { 990f }, 0.3f);
            if (doorClip == null) doorClip = Tone("Door", new[] { 220f, 330f, 440f }, 0.2f);
            if (finishClip == null) finishClip = Tone("Finish", new[] { 523f, 659f, 784f, 1047f }, 0.2f);
            if (grabClip == null) grabClip = Tone("Grab", new[] { 420f }, 0.04f);
            if (snapClip == null) snapClip = Tone("Snap", new[] { 700f, 520f }, 0.035f);
            if (musicClip != null) PlayMusic();
        }

        private void OnEnable()
        {
            GameEvents.PuzzleSolved += OnPuzzleSolved;
            GameEvents.WrongAnswer += OnWrongAnswer;
            GameEvents.HintShown += OnHintShown;
            GameEvents.RoomCompleted += OnRoomCompleted;
            GameEvents.GameStateChanged += OnGameStateChanged;
            GameEvents.ObjectGrabbed += OnObjectGrabbed;
            GameEvents.ObjectSnapped += OnObjectSnapped;
        }

        private void OnDisable()
        {
            GameEvents.PuzzleSolved -= OnPuzzleSolved;
            GameEvents.WrongAnswer -= OnWrongAnswer;
            GameEvents.HintShown -= OnHintShown;
            GameEvents.RoomCompleted -= OnRoomCompleted;
            GameEvents.GameStateChanged -= OnGameStateChanged;
            GameEvents.ObjectGrabbed -= OnObjectGrabbed;
            GameEvents.ObjectSnapped -= OnObjectSnapped;
        }

        // Small sounds at the position of the object make grabbing and placing feel physical.
        private void OnObjectGrabbed(Grabbable grabbable) =>
            AudioSource.PlayClipAtPoint(grabClip, grabbable.transform.position, 0.6f);

        private void OnObjectSnapped(Grabbable grabbable) =>
            AudioSource.PlayClipAtPoint(snapClip, grabbable.transform.position);

        private void OnPuzzleSolved(PuzzleBase puzzle) => source.PlayOneShot(correctClip);

        private void OnWrongAnswer(PuzzleBase puzzle) => source.PlayOneShot(wrongClip);

        // The hint sound comes from the puzzle, so in VR the player hears where to look.
        private void OnHintShown(PuzzleBase puzzle) => AudioSource.PlayClipAtPoint(hintClip, puzzle.transform.position);

        private void OnRoomCompleted(RoomManager room)
        {
            Vector3 position = room.door != null ? room.door.transform.position : room.transform.position;
            AudioSource.PlayClipAtPoint(doorClip, position);
        }

        private void OnGameStateChanged(GameState state)
        {
            if (state == GameState.Finished) source.PlayOneShot(finishClip);
        }

        private void PlayMusic()
        {
            var music = gameObject.AddComponent<AudioSource>();
            music.clip = musicClip;
            music.loop = true;
            music.volume = musicVolume;
            music.Play();
        }

        /// <summary>Builds a clip made of short notes played one after the other.</summary>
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
