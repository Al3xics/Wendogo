using System;
using LitMotion;
using LitMotion.Extensions;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Wendogo
{
    /// <summary>
    /// Tap-to-play: a tapped hand card comes up big with its rules, over a dimmed board, with "Jouer" and
    /// "Défausser" buttons under it. Touching the dim (or the card again) puts it back. Dragging still works.
    /// A view only: <see cref="GameClient"/> says what the buttons may do and what happens when they are pressed.
    /// </summary>
    public class CardActions
    {
        /// <summary>What a button shows: whether it can be pressed and the small line under its title.</summary>
        public struct ButtonState
        {
            public bool Enabled;
            public string Detail;
        }

        private const int DimOrder = 1990;    // under the card shown big (2000)
        private const int ButtonsOrder = 2010;
        private const float CardHeight = 0.36f; // share of the screen height
        private static readonly Vector2 CardAnchor = new(0.5f, 0.56f);

        private readonly RectTransform _root;
        private readonly TMP_FontAsset _font;
        private readonly Action<CardObjectData> _play, _discard;
        private readonly Func<CardObjectData, (ButtonState play, ButtonState discard)> _states;

        private GameObject _dim, _buttons;
        private Button _playButton, _discardButton;
        private TMP_Text _playDetail, _discardDetail;
        private CardObjectData _card;

        public CardObjectData Selected => _card;

        public CardActions(Transform canvasRoot, TMP_FontAsset font, Action<CardObjectData> play, Action<CardObjectData> discard,
            Func<CardObjectData, (ButtonState play, ButtonState discard)> states)
        {
            _root = (RectTransform)canvasRoot;
            _font = font;
            _play = play;
            _discard = discard;
            _states = states;
            // A foldable opened or the app went split screen: the card shown big is placed in code, so place it again.
            ScreenLayout.Changed.Subscribe(_ => Refit()).AddTo(_root.gameObject);
        }

        private void Refit()
        {
            if (_card == null) return;
            var card = _card;
            bool withButtons = _buttons != null && _buttons.activeSelf;
            Clear();
            Toggle(card, withButtons);
        }

        /// <summary>Shows this card big with its buttons; the same card again (or null) puts it back.</summary>
        public void Toggle(CardObjectData card, bool withButtons = true)
        {
            if (card == null || card == _card) { Clear(); return; }
            Clear();
            if (!card.TryGetComponent<CardClickHandler>(out var click)) return;
            _card = card;
            Build();
            var centre = _root.TransformPoint(new Vector3(_root.rect.xMin + _root.rect.width * CardAnchor.x,
                _root.rect.yMin + _root.rect.height * CardAnchor.y, 0));
            click.ShowLarge(centre, CardHeight, pinned: true);
            _dim.SetActive(true);
            _buttons.SetActive(withButtons);
            Refresh();
            var group = _dim.GetComponent<CanvasGroup>();
            LMotion.Create(0f, 1f, 0.15f).Bind(a => { if (group != null) group.alpha = a; });
            var brt = (RectTransform)_buttons.transform;
            LMotion.Create(new Vector2(0, -40), Vector2.zero, 0.22f).WithEase(Ease.OutBack).BindToAnchoredPosition(brt);
        }

        /// <summary>Puts the card back in the hand and hides the buttons.</summary>
        public void Clear()
        {
            if (_card != null && _card.TryGetComponent<CardClickHandler>(out var click)) click.HideLarge();
            _card = null;
            if (_dim != null) _dim.SetActive(false);
            if (_buttons != null) _buttons.SetActive(false);
        }

        /// <summary>Updates what the buttons allow (turn, action points, discards left). Drops a card that left the hand.</summary>
        public void Refresh()
        {
            if (ReferenceEquals(_card, null)) return;
            if (_card == null) { Clear(); return; } // the card left the hand (destroyed)
            var (play, discard) = _states(_card);
            Apply(_playButton, _playDetail, play);
            Apply(_discardButton, _discardDetail, discard);
        }

        private static void Apply(Button button, TMP_Text detail, ButtonState state)
        {
            button.interactable = state.Enabled;
            detail.text = state.Detail ?? "";
            var group = button.GetComponent<CanvasGroup>();
            group.alpha = state.Enabled ? 1f : 0.55f;
        }

        private void Build()
        {
            if (_dim != null) return;

            _dim = new GameObject("CardActionsDim", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster),
                typeof(Image), typeof(Button), typeof(CanvasGroup));
            var drt = (RectTransform)_dim.transform;
            drt.SetParent(_root, false);
            Stretch(drt);
            var dimCanvas = _dim.GetComponent<Canvas>();
            dimCanvas.overrideSorting = true;
            dimCanvas.sortingOrder = DimOrder;
            _dim.GetComponent<Image>().color = new Color(0.02f, 0.02f, 0.04f, 0.6f);
            var dimButton = _dim.GetComponent<Button>();
            dimButton.transition = Selectable.Transition.None;
            dimButton.onClick.AddListener(Clear);

            _buttons = new GameObject("CardActionsButtons", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            var brt = (RectTransform)_buttons.transform;
            brt.SetParent(_root, false);
            Stretch(brt);
            var buttonsCanvas = _buttons.GetComponent<Canvas>();
            buttonsCanvas.overrideSorting = true;
            buttonsCanvas.sortingOrder = ButtonsOrder;

            // Under the card: "Défausser" on the left (where the trash is), "Jouer" on the right, bigger.
            float y = CardAnchor.y - CardHeight / 2 - 0.05f;
            _discardButton = MakeButton(brt, "DiscardButton", "ui.discard", new Vector2(0.27f, y), new Vector2(250, 104),
                new Color(0.45f, 0.2f, 0.16f), out _discardDetail, () => { var c = _card; Clear(); if (c != null) _discard(c); });
            _playButton = MakeButton(brt, "PlayButton", "ui.play", new Vector2(0.69f, y), new Vector2(330, 116),
                new Color(0.93f, 0.66f, 0.2f), out _playDetail, () => { var c = _card; Clear(); if (c != null) _play(c); });

            var hint = MakeText(brt, "", 22);
            hint.gameObject.AddComponent<LocalizedText>().Set(Loc.UI, "ui.tap_elsewhere");
            hint.color = new Color(1, 1, 1, 0.65f);
            var hrt = hint.rectTransform;
            hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, y - 0.065f);
            hrt.sizeDelta = new Vector2(700, 36);
        }

        private Button MakeButton(RectTransform parent, string title, string key, Vector2 anchor, Vector2 size, Color color,
            out TMP_Text detail, Action onClick)
        {
            var go = new GameObject(title, typeof(RectTransform), typeof(Image), typeof(Button), typeof(CanvasGroup));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.1f, 0.06f, 0.04f, 0.9f);
            outline.effectDistance = new Vector2(3, -3);
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f);
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                LMotion.Punch.Create(Vector3.one, Vector3.one * -0.08f, 0.2f).BindToLocalScale(rt);
                onClick();
            });

            var label = MakeText(rt, "", size.y * 0.38f);
            label.gameObject.AddComponent<LocalizedText>().Set(Loc.UI, key);
            var lrt = label.rectTransform;
            lrt.anchorMin = new Vector2(0, 0.38f);
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            detail = MakeText(rt, "", size.y * 0.2f);
            var drt = detail.rectTransform;
            drt.anchorMin = Vector2.zero;
            drt.anchorMax = new Vector2(1, 0.42f);
            drt.offsetMin = drt.offsetMax = Vector2.zero;
            return button;
        }

        private TMP_Text MakeText(Transform parent, string text, float size)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (_font != null) tmp.font = _font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color32(20, 12, 8, 255);
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
