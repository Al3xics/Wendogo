using System;
using System.Collections.Generic;
using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Wendogo
{
    /// <summary>
    /// The settings: a gear button that opens a panel with one slider per mixer channel, the language
    /// (French / English, switched at once) and the subtitles. Volumes are applied while the slider moves and saved
    /// when the panel closes.
    /// </summary>
    public class AudioSettingsPanel : MonoBehaviour
    {
        [Serializable]
        public struct ChannelSlider
        {
            public AudioChannel channel;
            public Slider slider;
            public TMP_Text value;
        }

        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private RectTransform panel;
        [SerializeField] private List<ChannelSlider> sliders = new();

        [Header("Language and subtitles")]
        [SerializeField] private Button frenchButton;
        [SerializeField] private Button englishButton;
        [SerializeField] private Button subtitlesButton;
        [SerializeField] private TMP_Text subtitlesValue;

        private static readonly Color Selected = new(0.93f, 0.66f, 0.2f);
        private static readonly Color Unselected = new(0.27f, 0.19f, 0.15f);

        private void Awake()
        {
            if (openButton != null) openButton.onClick.AddListener(Toggle);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            foreach (var entry in sliders)
            {
                var e = entry;
                e.slider.minValue = 0f;
                e.slider.maxValue = 1f;
                e.slider.onValueChanged.AddListener(v =>
                {
                    GameAudioSettings.Set(e.channel, v);
                    ShowValue(e, v);
                });
            }
            if (frenchButton != null) frenchButton.onClick.AddListener(() => Loc.SetLanguage("fr"));
            if (englishButton != null) englishButton.onClick.AddListener(() => Loc.SetLanguage("en"));
            if (subtitlesButton != null) subtitlesButton.onClick.AddListener(() => SubtitleSettings.Enabled = !SubtitleSettings.Enabled);
            panel.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            Loc.Changed += ShowChoices;
            SubtitleSettings.Changed += ShowChoices;
            ShowChoices();
        }

        private void OnDisable()
        {
            Loc.Changed -= ShowChoices;
            SubtitleSettings.Changed -= ShowChoices;
            GameAudioSettings.Save();
        }

        // The chosen language is lit, and the subtitles button says whether they are on.
        private void ShowChoices()
        {
            Paint(frenchButton, !Loc.English);
            Paint(englishButton, Loc.English);
            Paint(subtitlesButton, SubtitleSettings.Enabled);
            if (subtitlesValue != null) subtitlesValue.text = Loc.T(SubtitleSettings.Enabled ? "settings.on" : "settings.off");
        }

        private static void Paint(Button button, bool on)
        {
            if (button == null) return;
            if (button.targetGraphic != null) button.targetGraphic.color = on ? Selected : Unselected;
            var label = button.GetComponentInChildren<TMP_Text>();
            if (label != null) label.color = on ? new Color(0.12f, 0.07f, 0.04f) : new Color(1f, 0.95f, 0.88f);
        }

        public void Toggle()
        {
            if (panel.gameObject.activeSelf) Close();
            else Open();
        }

        public void Open()
        {
            foreach (var e in sliders)
            {
                float v = GameAudioSettings.Get(e.channel);
                e.slider.SetValueWithoutNotify(v);
                ShowValue(e, v);
            }
            panel.gameObject.SetActive(true);
            panel.localScale = Vector3.one * 0.85f;
            LMotion.Create(panel.localScale, Vector3.one, 0.18f).WithEase(Ease.OutBack).BindToLocalScale(panel).AddTo(panel);
        }

        public void Close()
        {
            GameAudioSettings.Save();
            panel.gameObject.SetActive(false);
        }

        private static void ShowValue(ChannelSlider e, float v)
        {
            if (e.value != null) e.value.text = Mathf.RoundToInt(v * 100f) + " %";
        }
    }
}
