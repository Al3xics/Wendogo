using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using Wendogo;

namespace Menu
{
    /// <summary>
    /// Subtitles and a "Skip" button over the intro cutscene. Lines follow the video's clock; their text is in the
    /// Subtitles table (<c>cutscene.NN</c>), so they appear in the player's language.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class CutsceneView : MonoBehaviour
    {
        [Serializable]
        public struct Line
        {
            public float start;
            public float end;
            public string key;
            public Line(float start, float end, string key) { this.start = start; this.end = end; this.key = key; }
        }

        [Tooltip("Timed lines of the narration (seconds of video). The text of each key is in the Subtitles table.")]
        [SerializeField] private List<Line> lines = new()
        {
            new(0.00f, 6.80f, "cutscene.01"), new(7.52f, 14.20f, "cutscene.02"), new(14.76f, 20.20f, "cutscene.03"),
            new(20.76f, 24.20f, "cutscene.04"), new(24.60f, 28.60f, "cutscene.05"), new(29.00f, 31.90f, "cutscene.06"),
            new(31.96f, 35.00f, "cutscene.07"), new(35.44f, 38.40f, "cutscene.08"), new(38.56f, 43.30f, "cutscene.09"),
            new(43.52f, 47.70f, "cutscene.10"), new(48.00f, 51.00f, "cutscene.11"), new(51.36f, 58.00f, "cutscene.12"),
            new(58.44f, 64.00f, "cutscene.13"), new(64.44f, 68.80f, "cutscene.14"), new(68.92f, 73.00f, "cutscene.15"),
            new(73.56f, 80.00f, "cutscene.16"),
        };

        /// <summary>The player asked to skip the cutscene.</summary>
        public event Action Skipped;

        private VideoPlayer _player;
        private TMP_Text _text;
        private GameObject _band;
        private int _shown = -2;

        private void Awake()
        {
            _player = GetComponentInChildren<VideoPlayer>(true);
            var font = FindAnyObjectByType<TMP_Text>(FindObjectsInactive.Include)?.font;

            // Subtitle band, low on the screen.
            _band = new GameObject("Subtitle", typeof(RectTransform), typeof(Image));
            var band = (RectTransform)_band.transform;
            band.SetParent(transform, false);
            band.anchorMin = new Vector2(0.05f, 0.06f);
            band.anchorMax = new Vector2(0.95f, 0.17f);
            band.offsetMin = band.offsetMax = Vector2.zero;
            var bg = _band.GetComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.6f);
            bg.raycastTarget = false;
            _text = MakeText(band, font, 44);
            _text.fontStyle = FontStyles.Italic;
            _text.color = new Color(1f, 0.95f, 0.82f);
            _band.SetActive(false);

            // Skip button, top right.
            var skip = new GameObject("SkipButton", typeof(RectTransform), typeof(Image), typeof(Button));
            var srt = (RectTransform)skip.transform;
            srt.SetParent(transform, false);
            srt.anchorMin = srt.anchorMax = srt.pivot = new Vector2(1, 1);
            srt.anchoredPosition = new Vector2(-30, -30);
            srt.sizeDelta = new Vector2(220, 80);
            skip.GetComponent<Image>().color = new Color(0, 0, 0, 0.55f);
            skip.GetComponent<Button>().onClick.AddListener(() => Skipped?.Invoke());
            var label = MakeText(srt, font, 38);
            label.gameObject.AddComponent<LocalizedText>().Set(Loc.UI, "ui.skip");
        }

        private void OnEnable()
        {
            _shown = -2;
            Loc.Changed += Redraw;
        }

        private void OnDisable() => Loc.Changed -= Redraw;

        private void Update()
        {
            int index = -1;
            if (_player != null && SubtitleSettings.Enabled)
            {
                double t = _player.time;
                for (int i = 0; i < lines.Count; i++)
                    if (t >= lines[i].start && t < lines[i].end) { index = i; break; }
            }
            if (index == _shown) return;
            _shown = index;
            Redraw();
        }

        private void Redraw()
        {
            bool show = _shown >= 0 && _shown < lines.Count;
            _band.SetActive(show);
            if (show) _text.text = Loc.Get(Loc.Subtitles, lines[_shown].key);
        }

        private static TMP_Text MakeText(RectTransform parent, TMP_FontAsset font, float size)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(20, 6);
            rt.offsetMax = new Vector2(-20, -6);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 20;
            tmp.fontSizeMax = size;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
