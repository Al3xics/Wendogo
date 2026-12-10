using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wendogo.Rules;

namespace Wendogo
{
    /// <summary>
    /// The card's name and rules written over its picture, for languages the rules pictures are not printed in.
    /// The name covers the printed (French) title; the rules sit in a band over the lower part of the art.
    /// Sizes are fractions of the card, so it reads the same on a small hand card and on a big gallery card.
    /// </summary>
    public class CardRulesOverlay : MonoBehaviour
    {
        private static readonly Color Band = new(0.17f, 0.1f, 0.07f, 0.94f);
        private static readonly Color Ink = new(0.98f, 0.93f, 0.85f);
        private static readonly Color Title = new(1f, 0.84f, 0.3f);

        private TMP_Text _name;
        private TMP_Text _rules;

        /// <summary>Shows the overlay on a card picture, building it the first time.</summary>
        public static CardRulesOverlay Show(RectTransform card, CardKind kind, TMP_FontAsset font = null)
        {
            var overlay = card.GetComponentInChildren<CardRulesOverlay>(true);
            if (overlay == null) overlay = Build(card, font);
            overlay._name.text = CardNames.Of(kind).ToString();
            overlay._rules.text = CardNames.Effect(kind).ToString();
            overlay.gameObject.SetActive(true);
            overlay.transform.SetAsLastSibling();
            return overlay;
        }

        public static void Hide(Transform card)
        {
            var overlay = card != null ? card.GetComponentInChildren<CardRulesOverlay>(true) : null;
            if (overlay != null) overlay.gameObject.SetActive(false);
        }

        private static CardRulesOverlay Build(RectTransform card, TMP_FontAsset font)
        {
            var root = new GameObject("RulesOverlay", typeof(RectTransform));
            var rt = (RectTransform)root.transform;
            rt.SetParent(card, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var overlay = root.AddComponent<CardRulesOverlay>();

            if (font == null)
            {
                var board = FindAnyObjectByType<PlayerUI>();
                if (board != null) font = board.Font;
            }
            float h = Mathf.Max(card.rect.height, 0.01f);
            overlay._name = Panel(rt, "Name", new Vector2(0.05f, 0.865f), new Vector2(0.95f, 0.985f), font, h * 0.075f);
            overlay._name.color = Title;
            overlay._name.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            overlay._rules = Panel(rt, "Rules", new Vector2(0.09f, 0.08f), new Vector2(0.91f, 0.47f), font, h * 0.05f);
            return overlay;
        }

        private static TMP_Text Panel(RectTransform parent, string name, Vector2 min, Vector2 max, TMP_FontAsset font, float maxSize)
        {
            var band = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)band.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var image = band.GetComponent<Image>();
            image.color = Band;
            image.raycastTarget = false;

            var text = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            var trt = text.rectTransform;
            trt.SetParent(rt, false);
            trt.anchorMin = new Vector2(0.05f, 0.07f);
            trt.anchorMax = new Vector2(0.95f, 0.93f);
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            if (font != null) text.font = font;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Ink;
            text.margin = Vector4.zero;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.enableAutoSizing = true;
            text.fontSizeMin = maxSize * 0.3f;
            text.fontSizeMax = maxSize;
            text.raycastTarget = false;
            return text;
        }
    }
}
