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
    /// The audio settings: a gear button that opens a panel with one slider per mixer channel.
    /// Values are applied while the slider moves and saved when the panel closes.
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
            panel.gameObject.SetActive(false);
        }

        private void OnDisable() => GameAudioSettings.Save();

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
