using System;
using UnityEngine;

namespace EduGallery
{
    /// <summary>
    /// The options of the player (pause menu → Options). They are kept on the device between games.
    /// Systems read them and listen to <see cref="Changed"/>.
    /// </summary>
    public static class GameSettings
    {
        public static event Action Changed;

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat("musicVolume", 0.7f);
            set => SetFloat("musicVolume", value);
        }

        public static float EffectsVolume
        {
            get => PlayerPrefs.GetFloat("effectsVolume", 1f);
            set => SetFloat("effectsVolume", value);
        }

        public static float VoiceVolume
        {
            get => PlayerPrefs.GetFloat("voiceVolume", 1f);
            set => SetFloat("voiceVolume", value);
        }

        /// <summary>The words of Marcus under him, while he talks.</summary>
        public static bool Subtitles
        {
            get => PlayerPrefs.GetInt("subtitles", 1) == 1;
            set => SetBool("subtitles", value);
        }

        /// <summary>VR: turn smoothly with the right stick instead of in steps (steps are more comfortable).</summary>
        public static bool SmoothTurn
        {
            get => PlayerPrefs.GetInt("smoothTurn", 0) == 1;
            set => SetBool("smoothTurn", value);
        }

        /// <summary>
        /// VR: walk with the left stick. Off (the default): the left stick teleports, which does not make
        /// beginners feel sick.
        /// </summary>
        public static bool SmoothMove
        {
            get => PlayerPrefs.GetInt("smoothMove", 0) == 1;
            set => SetBool("smoothMove", value);
        }

        /// <summary>VR: the edges of the view get dark while the player walks, turns or teleports.</summary>
        public static bool ComfortVignette
        {
            get => PlayerPrefs.GetInt("comfortVignette", 1) == 1;
            set => SetBool("comfortVignette", value);
        }

        /// <summary>
        /// VR: centimetres added to the height of the player. A short player (or a child) sees and reaches the
        /// museum as a taller one; the hands go up too.
        /// </summary>
        public static int HeightBoost
        {
            get => PlayerPrefs.GetInt("heightBoost", 0);
            set
            {
                PlayerPrefs.SetInt("heightBoost", Mathf.Clamp(value, 0, MaxHeightBoost));
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        public const int MaxHeightBoost = 40;

        /// <summary>English or French. The first time, the language of the device.</summary>
        public static Language Language
        {
            get => (Language)PlayerPrefs.GetInt("language",
                Application.systemLanguage == SystemLanguage.French ? (int)Language.French : (int)Language.English);
            set
            {
                PlayerPrefs.SetInt("language", (int)value);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        private static void SetFloat(string key, float value)
        {
            PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        private static void SetBool(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
