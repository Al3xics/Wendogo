using System;
using System.Collections.Generic;
using LitMotion;
using UnityEngine;
using Wendogo.Rules;
using EventType = Wendogo.Rules.EventType;
using Random = UnityEngine.Random;

namespace Wendogo
{
    /// <summary>
    /// Game music and event sounds. Day and night music crossfade at each phase change; each match event
    /// plays one of the clips listed for it. A pure view driven by <see cref="GameClient"/>.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        [Serializable]
        public struct EventSound
        {
            public EventType type;
            [Tooltip("Only for this card (None = any card). Used to give the Wendigo attack its own sound.")]
            public CardKind card;
            [Tooltip("Only for this resource. Leave both off for any resource.")]
            public bool foodOnly, woodOnly;
            public List<AudioClip> clips;
            [Range(0f, 1f)] public float volume;
        }

        [Header("Music")]
        [SerializeField] private AudioSource musicA;
        [SerializeField] private AudioSource musicB;
        [SerializeField] private AudioClip dayMusic;
        [SerializeField] private AudioClip nightMusic;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.5f;
        [SerializeField] private float crossfadeSeconds = 2f;

        [Header("Sounds")]
        [SerializeField] private AudioSource sfx;
        [SerializeField] private List<EventSound> sounds = new();

        private AudioSource _current;
        private readonly Dictionary<int, float> _lastPlayed = new();
        private const float RepeatCooldown = 0.3f;
        private MotionHandle _fadeIn, _fadeOut;

        /// <summary>Starts the music of the phase, crossfading from the previous one.</summary>
        public void SetPhase(Phase phase)
        {
            var clip = phase == Phase.Night ? nightMusic : dayMusic;
            if (clip == null || musicA == null || musicB == null) return;
            if (_current != null && _current.clip == clip && _current.isPlaying) return;

            var next = _current == musicA ? musicB : musicA;
            var previous = _current;
            if (_fadeIn.IsActive()) _fadeIn.Cancel();
            if (_fadeOut.IsActive()) _fadeOut.Cancel();

            next.clip = clip;
            next.loop = true;
            next.volume = 0f;
            next.Play();
            _fadeIn = LMotion.Create(0f, musicVolume, crossfadeSeconds).Bind(next, (v, s) => s.volume = v);
            if (previous != null)
                _fadeOut = LMotion.Create(previous.volume, 0f, crossfadeSeconds)
                    .WithOnComplete(() => { if (previous != null) previous.Stop(); })
                    .Bind(previous, (v, s) => s.volume = v);
            _current = next;
        }

        public void StopMusic()
        {
            if (_current == null) return;
            var playing = _current;
            if (_fadeIn.IsActive()) _fadeIn.Cancel();
            _fadeOut = LMotion.Create(playing.volume, 0f, crossfadeSeconds)
                .WithOnComplete(() => { if (playing != null) playing.Stop(); })
                .Bind(playing, (v, s) => s.volume = v);
            _current = null;
        }

        /// <summary>Plays the sound for an event, if one is set. The most specific entry (card, resource) wins.</summary>
        public void Play(EventType type, CardKind card = CardKind.None, Resource? resource = null)
        {
            if (sfx == null) return;
            int best = -1, bestScore = -1;
            for (int i = 0; i < sounds.Count; i++)
            {
                var s = sounds[i];
                if (s.type != type || s.clips == null || s.clips.Count == 0) continue;
                if (s.card != CardKind.None && s.card != card) continue;
                if (s.foodOnly && resource != Resource.Food) continue;
                if (s.woodOnly && resource != Resource.Wood) continue;
                int score = (s.card != CardKind.None ? 2 : 0) + (s.foodOnly || s.woodOnly ? 1 : 0);
                if (score > bestScore) { best = i; bestScore = score; }
            }
            if (best < 0) return;
            // Several identical events in one update (three draws, two hits) play the sound once.
            if (_lastPlayed.TryGetValue(best, out float last) && Time.unscaledTime - last < RepeatCooldown) return;
            _lastPlayed[best] = Time.unscaledTime;
            var entry = sounds[best];
            var clip = entry.clips[Random.Range(0, entry.clips.Count)];
            if (clip != null) sfx.PlayOneShot(clip, entry.volume <= 0f ? 1f : entry.volume);
        }
    }
}
