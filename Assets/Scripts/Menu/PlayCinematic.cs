using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Video;

namespace Menu
{
    /// <summary>Plays the intro cutscene over the menu (music off) until it ends or the player skips it.</summary>
    public class PlayCinematic : MonoBehaviour
    {
        [SerializeField] private GameObject videoCanvas;
        [SerializeField] private GameObject audioSource;

        private bool _skipped;

        public async void PerformStartGameSequence()
        {
            audioSource.SetActive(false);
            videoCanvas.SetActive(true);
            _skipped = false;

            var view = videoCanvas.GetComponent<CutsceneView>();
            if (view != null) view.Skipped += Skip;
            var player = videoCanvas.GetComponentInChildren<VideoPlayer>(true);
            float length = player != null && player.clip != null ? (float)player.clip.length : 89f;
            float until = Time.unscaledTime + length + 0.5f;

            await UniTask.WaitUntil(() => this == null || _skipped || Time.unscaledTime >= until);
            if (view != null) view.Skipped -= Skip;
            if (this == null) return;
            if (player != null) player.Stop();
            audioSource.SetActive(true);
            videoCanvas.SetActive(false);
        }

        public void Skip() => _skipped = true;
    }
}
