using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Audio;
using UnityEngine.Playables;
using Cysharp.Threading.Tasks;

namespace Wendogo
{
    public class FXEventManager : MonoBehaviour
    {
        #region Variables
        
        public static FXEventManager Instance { get; private set; }

        [Header("FX Events Data")]
        public List<FXEventAsset> fxEvents;

        [Header("References")]
        public Animator animator;
        public AudioSource audioSource;
        
        [Header("References Used By FX Event Logic")]
        public TMP_Text popupText;

        #endregion

        #region Actions References

        private Action<FXEventContext> _handler;

        #endregion

        #region Unity Life Cycle

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
            
            if (fxEvents.Count == 0) throw new Exception("fxEvents is empty !");
            if (animator == null) throw new Exception("animator is empty !");
            if (audioSource == null) throw new Exception("audioSource is empty !");
            if (popupText == null) throw new Exception("Pop-up Text not found");
        }

        private void OnEnable()
        {
            _handler = fxEventContext => HandleFXEvents(fxEventContext).Forget();

            GameEvents.OnFXEvent += _handler;
        }

        private void OnDisable()
        {
            GameEvents.OnFXEvent -= _handler;
        }

        private void OnDestroy()
        {
            foreach (var graph in _graphs)
                if (graph.IsValid()) graph.Destroy();
            _graphs.Clear();
            BlockingCount = 0;
        }

        #endregion

        #region Trigger Global

        /// <summary>Number of FX currently asking the local player to wait (input should be off while above 0).</summary>
        public static int BlockingCount { get; private set; }

        private readonly List<PlayableGraph> _graphs = new();

        private async UniTask HandleFXEvents(FXEventContext fxEventContext)
        {
            var fxList = fxEvents.Where(fx => fx.eventType == fxEventContext.fxType).ToList();
            var sharedFXList = fxList.Where(fx => fx.isAnimPlayedForAll || fx.isSoundPlayedForAll).ToList();
            var localPlayerFX = fxEventContext.IsLocal
                ? fxList.Where(fx => !fx.isAnimPlayedForAll || !fx.isSoundPlayedForAll).ToList()
                : new List<FXEventAsset>();

            bool shouldBlockInput = fxEventContext.IsLocal && sharedFXList.Concat(localPlayerFX)
                .Any(fx => (fx.waitForAnimationEnd && fx.playAnimation) || (fx.waitForSoundEnd && fx.playSound));
            if (shouldBlockInput) BlockingCount++;
            try
            {
                var sharedTask = sharedFXList.Count > 0 ? PlayFXSequence(sharedFXList, fxEventContext) : UniTask.CompletedTask;
                var localTask = localPlayerFX.Count > 0 ? PlayFXSequence(localPlayerFX, fxEventContext) : UniTask.CompletedTask;
                await UniTask.WhenAll(sharedTask, localTask);
            }
            finally
            {
                if (shouldBlockInput) BlockingCount--;
            }
        }

        private async UniTask PlayFXSequence(List<FXEventAsset> fxList, FXEventContext context)
        {
            var fxTasks = new List<UniTask>();

            foreach (var fx in fxList)
            {
                fx.logic?.PreFX(fx, context);

                UniTask animTask = fx.playAnimation ? PlayAnimation(fx) : UniTask.CompletedTask;
                UniTask soundTask = fx.playSound ? PlaySound(fx) : UniTask.CompletedTask;
                UniTask fxTask;

                if (fx.waitForAnimationEnd && fx.waitForSoundEnd)
                    fxTask = UniTask.WhenAll(animTask, soundTask);
                else if (fx.waitForAnimationEnd)
                    fxTask = animTask;
                else if (fx.waitForSoundEnd)
                    fxTask = soundTask;
                else
                {
                    _ = animTask;
                    _ = soundTask;
                    fxTask = UniTask.CompletedTask;
                }

                fxTasks.Add(fxTask.ContinueWith(() => fx.logic?.PostFX(fx, context)));
            }

            await UniTask.WhenAll(fxTasks);
        }

        #endregion

        #region Animation and Sound Playable

        private async UniTask PlayAnimation(FXEventAsset fx)
        {
            if (!fx.animation || !animator) return;

            // Create a temporary graph to avoid conflit when multiple animations are played.
            var graph = PlayableGraph.Create("TempAnimGraph");
            _graphs.RemoveAll(g => !g.IsValid());
            _graphs.Add(graph);
            var output = AnimationPlayableOutput.Create(graph, "TempAnimOutput", animator);
            var clipPlayable = AnimationClipPlayable.Create(graph, fx.animation);
            output.SetSourcePlayable(clipPlayable);
            clipPlayable.SetDuration(fx.animation.length);

            graph.Play();

            if (fx.waitForAnimationEnd)
            {
                float duration = fx.animation.length;
                // Real-time fallback: a playable that never advances (no audio device, paused app) must not lock input.
                float giveUpAt = Time.unscaledTime + duration + 0.5f;
                await UniTask.WaitUntil(() => !clipPlayable.IsValid() || clipPlayable.GetTime() >= duration || Time.unscaledTime >= giveUpAt);
                Finish(graph, clipPlayable, duration);
            }
            else
            {
                // Do not wait, but do not destroy immediately either
                _ = UniTask.Delay(TimeSpan.FromSeconds(fx.animation.length), ignoreTimeScale: true)
                    .ContinueWith(() => Finish(graph, clipPlayable, fx.animation.length));
            }
        }

        /// <summary>
        /// Ends an animation on its last frame. A slow device can be stopped before the clip's end
        /// (the real-time fallback): without this the scene keeps a half-played state, e.g. the moon in daytime.
        /// </summary>
        private static void Finish(PlayableGraph graph, AnimationClipPlayable clip, float duration)
        {
            if (!graph.IsValid()) return;
            if (clip.IsValid() && clip.GetTime() < duration)
            {
                clip.SetTime(duration);
                graph.Evaluate();
            }
            graph.Destroy();
        }

        // FX sounds are voice lines. They never overlap: each one waits for the previous one to finish,
        // and a line that would wait too long (several events in the same update) is dropped.
        private const float VoiceGap = 0.15f;

        /// <summary>A voice line starts playing (subtitles follow it).</summary>
        public static event Action<AudioClip> VoiceLineStarted;
        private const float MaxVoiceWait = 6f;
        private float _voiceFreeAt;

        private async UniTask PlaySound(FXEventAsset fx)
        {
            // Read the clip now: the FX logic may pick another random line for the next event.
            var clip = fx.clip;
            if (!clip || !audioSource) return;

            float now = Time.unscaledTime;
            float start = Mathf.Max(now, _voiceFreeAt);
            if (start - now > MaxVoiceWait) return;
            _voiceFreeAt = start + clip.length + VoiceGap;
            if (start > now) await UniTask.Delay(TimeSpan.FromSeconds(start - now), ignoreTimeScale: true, cancellationToken: destroyCancellationToken);
            if (!audioSource) return;

            // Create a temporary graph to avoid conflit when multiple sounds are played.
            var graph = PlayableGraph.Create("TempAudioGraph");
            _graphs.RemoveAll(g => !g.IsValid());
            _graphs.Add(graph);
            var output = AudioPlayableOutput.Create(graph, "TempAudioOutput", audioSource);
            var clipPlayable = AudioClipPlayable.Create(graph, clip, false);
            output.SetSourcePlayable(clipPlayable);
            clipPlayable.SetDuration(clip.length);

            graph.Play();
            VoiceLineStarted?.Invoke(clip);

            if (fx.waitForSoundEnd)
            {
                float duration = clip.length;
                // Real-time fallback: a playable that never advances (no audio device, paused app) must not lock input.
                float giveUpAt = Time.unscaledTime + duration + 0.5f;
                await UniTask.WaitUntil(() => !clipPlayable.IsValid() || clipPlayable.GetTime() >= duration || Time.unscaledTime >= giveUpAt);
                if (graph.IsValid()) graph.Destroy();
            }
            else
            {
                // Do not wait, but do not destroy immediately either
                _ = UniTask.Delay(TimeSpan.FromSeconds(clip.length)).ContinueWith(() =>
                {
                    if (graph.IsValid()) graph.Destroy();
                });
            }
        }

        #endregion
    }
}
