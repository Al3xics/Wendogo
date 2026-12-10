using System;
using UnityEngine;

namespace Wendogo
{
    /// <summary>Whether voice lines and the cutscene show subtitles (in the player's language). Saved; on by default.</summary>
    public static class SubtitleSettings
    {
        private const string Key = "Subtitles";

        public static event Action Changed;

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(Key, 1) == 1;
            set
            {
                if (value == Enabled) return;
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>The subtitle of a voice clip, or empty when it has none.</summary>
        public static Txt ForClip(AudioClip clip) =>
            clip != null && Loc.Has(Loc.Subtitles, "voice." + clip.name) ? Txt.From(Loc.Subtitles, "voice." + clip.name) : Txt.Literal("");
    }
}
