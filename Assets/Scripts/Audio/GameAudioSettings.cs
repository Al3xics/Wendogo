using System;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace Wendogo
{
    /// <summary>The mixer groups the player can set. Master holds the three others.</summary>
    public enum AudioChannel { Master, Music, Sfx, Voice }

    /// <summary>
    /// Player volume settings. All game sound goes through one mixer (Resources/Audio/WendigoMixer):
    /// Master > Music (soundtracks), SFX (game sounds), Voice (narrator lines). Each group exposes a volume
    /// parameter; this class maps a 0-1 slider value to decibels, applies it and keeps it in PlayerPrefs.
    /// Every AudioSource picks its group with <c>outputAudioMixerGroup</c> (set in the scenes and prefabs).
    /// Vivox voice chat has its own output and is not part of this mix.
    /// </summary>
    public static class GameAudioSettings
    {
        private const string MixerPath = "Audio/WendigoMixer";
        private const float MinDecibels = -80f;

        private static AudioMixer _mixer;

        public static AudioMixer Mixer => _mixer != null ? _mixer : _mixer = Resources.Load<AudioMixer>(MixerPath);

        /// <summary>Raised when a volume changes (channel, new 0-1 value).</summary>
        public static event Action<AudioChannel, float> Changed;

        public static string Parameter(AudioChannel channel) => channel switch
        {
            AudioChannel.Music => "MusicVolume",
            AudioChannel.Sfx => "SfxVolume",
            AudioChannel.Voice => "VoiceVolume",
            _ => "MasterVolume",
        };

        private static string GroupName(AudioChannel channel) => channel switch
        {
            AudioChannel.Music => "Music",
            AudioChannel.Sfx => "SFX",
            AudioChannel.Voice => "Voice",
            _ => "Master",
        };

        private static string Key(AudioChannel channel) => "audio.volume." + channel;

        public static float Default(AudioChannel channel) => channel == AudioChannel.Music ? 0.7f : 1f;

        /// <summary>The saved volume, 0 to 1.</summary>
        public static float Get(AudioChannel channel) => PlayerPrefs.GetFloat(Key(channel), Default(channel));

        /// <summary>Sets and applies a volume (0 to 1). Call <see cref="Save"/> when the player is done.</summary>
        public static void Set(AudioChannel channel, float value)
        {
            value = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(Key(channel), value);
            Apply(channel, value);
            Changed?.Invoke(channel, value);
        }

        public static void Save() => PlayerPrefs.Save();

        /// <summary>The mixer group of a channel, for code that creates AudioSources at runtime.</summary>
        public static AudioMixerGroup Group(AudioChannel channel)
        {
            if (Mixer == null) return null;
            foreach (var group in Mixer.FindMatchingGroups(string.Empty))
                if (group.name == GroupName(channel)) return group;
            return null;
        }

        public static void ApplyAll()
        {
            foreach (AudioChannel channel in Enum.GetValues(typeof(AudioChannel))) Apply(channel, Get(channel));
        }

        /// <summary>Slider value to decibels: 1 = 0 dB, 0.5 = -6 dB, 0 = silent.</summary>
        public static float ToDecibels(float value) => value <= 0.0001f ? MinDecibels : Mathf.Max(MinDecibels, Mathf.Log10(value) * 20f);

        private static void Apply(AudioChannel channel, float value)
        {
            if (Mixer != null) Mixer.SetFloat(Parameter(channel), ToDecibels(value));
        }

        // A mixer ignores SetFloat before its first update, so the values are applied once the first scene
        // is loaded and again on every scene load.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            ApplyAll();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyAll();
    }
}
