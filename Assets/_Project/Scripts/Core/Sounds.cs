using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace EduGallery
{
    /// <summary>
    /// The names of the sound files, and where they are. The files are in Resources/Audio, so a sound is
    /// changed by replacing its file: no scene or prefab has to be touched.
    ///   Audio/SFX/&lt;id&gt;            short effects
    ///   Audio/Music/&lt;room&gt;         one piece of music for each room (file name = room name, see <see cref="Slug"/>)
    ///   Audio/Ambience/&lt;room&gt;      optional background of a room (rain, birds...), on top of museum_night
    /// </summary>
    public static class Sounds
    {
        public const string Grab = "grab";
        public const string Place = "place";
        public const string Correct = "correct";
        public const string Wrong = "wrong";
        public const string Hint = "hint";
        public const string DoorUnlock = "door_unlock";
        public const string DoorOpen = "door_open";
        public const string Finish = "finish";
        public const string Applause = "applause";
        public const string Splat = "splat";            // splat_1, splat_2, splat_3: one is picked at random
        public const string BrushDip = "brush_dip";
        public const string BrushWash = "brush_wash";
        public const string TileTurn = "tile_turn";
        public const string Button = "button";
        public const string Flashlight = "flashlight";
        public const string UVHum = "uv_hum";
        public const string Page = "page";
        public const string MarcusWake = "marcus_wake";
        public const string Whoosh = "whoosh";
        public const string ItemReturn = "item_return";
        public const string MenuOpen = "menu_open";
        public const string MenuClose = "menu_close";
        public const string UIClick = "ui_click";
        public const string UIHover = "ui_hover";

        public const string MuseumAmbience = "museum_night";

        private static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        private static readonly Dictionary<string, AudioClip[]> variants = new Dictionary<string, AudioClip[]>();

        /// <summary>An effect, or null if its file is missing. With variants (splat_1, splat_2...) one is picked.</summary>
        public static AudioClip Effect(string id)
        {
            if (!variants.TryGetValue(id, out AudioClip[] clips))
            {
                var found = new List<AudioClip>();
                AudioClip single = Load("Audio/SFX/" + id);
                if (single != null) found.Add(single);
                for (int i = 1; i <= 8; i++)
                {
                    AudioClip variant = Load($"Audio/SFX/{id}_{i}");
                    if (variant == null) break;
                    found.Add(variant);
                }
                clips = found.ToArray();
                variants[id] = clips;
            }
            return clips.Length == 0 ? null : clips[Random.Range(0, clips.Length)];
        }

        public static AudioClip Music(string roomName) => Load("Audio/Music/" + Slug(roomName));

        public static AudioClip Ambience(string name) => Load("Audio/Ambience/" + Slug(name));

        /// <summary>"Modern Art" → "modern_art", "David's material" → "david_s_material".</summary>
        public static string Slug(string name) =>
            Regex.Replace((name ?? "").ToLowerInvariant(), "[^a-z0-9]+", "_").Trim('_');

        private static AudioClip Load(string path)
        {
            if (!cache.TryGetValue(path, out AudioClip clip))
            {
                clip = Resources.Load<AudioClip>(path);
                cache[path] = clip;
            }
            return clip;
        }
    }
}
