using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Wendogo
{
    /// <summary>
    /// Tells the local player what is happening at the table, in three layers:
    /// a status line (phase, whose turn, time left), a "showcase" that brings a played card from the player's
    /// panel to the middle of the camp before sending it to its target, and a short stack of messages, all of which
    /// also go into the journal (a history panel opened from its button).
    /// A pure view built at runtime on the game canvas: <see cref="GameClient"/> drives it.
    /// </summary>
    public class ActionFeed
    {
        private const int SortingOrder = 1500;     // above the camp characters, below pickers and the card preview
        private const int MaxToasts = 2;
        private const int MaxJournal = 80;

        private static readonly Color PillColor = new(0.08f, 0.06f, 0.05f, 0.82f);
        private static readonly Color Gold = new(1f, 0.84f, 0.3f);
        private static readonly Color NightTint = new(0.55f, 0.6f, 0.95f);

        private readonly RectTransform _root;
        private readonly TMP_FontAsset _font;
        private readonly Texture _cardBack;

        private readonly TMP_Text _status;
        private readonly RectTransform _statusPill;
        private readonly RectTransform _toastArea;
        private readonly RectTransform _stage;
        private readonly RawImage _stageCard;
        private readonly TMP_Text _stageCaption;
        private readonly CanvasGroup _stageGroup;

        private readonly List<(GameObject go, float until)> _toasts = new();
        private readonly Queue<(string text, float seconds)> _pending = new();
        private readonly List<string> _journal = new();
        private GameObject _journalPanel;
        private TMP_Text _journalText;
        private ScrollRect _journalScroll;
        private string _lastHeader;

        public ActionFeed(Transform canvasRoot, TMP_FontAsset font, Texture cardBack)
        {
            _font = font;
            _cardBack = cardBack;

            var layer = new GameObject("ActionFeed", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            _root = (RectTransform)layer.transform;
            _root.SetParent(canvasRoot, false);
            Stretch(_root);
            var canvas = layer.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortingOrder;

            // Status line, top centre (between the settings gear and the sun).
            _statusPill = Pill("Status", new Vector2(0.56f, 0.965f), new Vector2(400, 58), out _status, 30);
            _status.enableAutoSizing = true;
            _status.fontSizeMin = 18;
            _status.fontSizeMax = 30;

            // Messages, on the snow between the camp and the board.
            _toastArea = new GameObject("Toasts", typeof(RectTransform)).GetComponent<RectTransform>();
            _toastArea.SetParent(_root, false);
            _toastArea.anchorMin = _toastArea.anchorMax = new Vector2(0.5f, 0.545f);
            _toastArea.sizeDelta = new Vector2(760, 120);

            // Showcase stage: a card in the middle of the camp with its caption above it.
            var stage = new GameObject("Showcase", typeof(RectTransform), typeof(CanvasGroup));
            _stage = (RectTransform)stage.transform;
            _stage.SetParent(_root, false);
            Stretch(_stage);
            _stageGroup = stage.GetComponent<CanvasGroup>();
            _stageGroup.blocksRaycasts = false;
            _stageGroup.interactable = false;
            var card = new GameObject("Card", typeof(RectTransform), typeof(RawImage));
            card.transform.SetParent(_stage, false);
            _stageCard = card.GetComponent<RawImage>();
            _stageCard.raycastTarget = false;
            var crt = _stageCard.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.75f);
            crt.sizeDelta = new Vector2(236, 340);
            var shadow = card.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.6f);
            shadow.effectDistance = new Vector2(8, -10);
            _stageCaption = Label(_stage, "Caption", 36);
            var cap = _stageCaption.rectTransform;
            cap.anchorMin = cap.anchorMax = new Vector2(0.5f, 0.905f);
            cap.sizeDelta = new Vector2(760, 90);
            _stageCaption.enableAutoSizing = true;
            _stageCaption.fontSizeMin = 22;
            _stageCaption.fontSizeMax = 38;
            stage.SetActive(false);

            BuildJournalButton();
        }

        #region Status line

        private bool _urgent;
        private MotionHandle _urgentPulse;
        private static readonly Color Urgent = new(0.75f, 0.12f, 0.08f, 0.9f);

        /// <param name="urgent">The local player's turn is about to run out: the line turns red and beats.</param>
        public void SetStatus(string text, bool urgent = false)
        {
            if (urgent != _urgent)
            {
                _urgent = urgent;
                if (_urgentPulse.IsActive()) _urgentPulse.Cancel();
                _statusPill.localScale = Vector3.one;
                _statusPill.GetComponent<Image>().color = urgent ? Urgent : PillColor;
                if (urgent) _urgentPulse = LMotion.Create(Vector3.one, Vector3.one * 1.08f, 0.25f).WithEase(Ease.OutQuad)
                    .WithLoops(-1, LoopType.Yoyo).BindToLocalScale(_statusPill).AddTo(_statusPill);
            }
            if (_status.text == text) return;
            bool changedOwner = StatusOwner(_status.text) != StatusOwner(text);
            _status.text = text;
            if (changedOwner && !_urgent)
                LMotion.Punch.Create(Vector3.one, Vector3.one * 0.12f, 0.35f).BindToLocalScale(_statusPill);
        }

        // The part before the timer: a pulse only when the turn changes hands, not every second.
        private static string StatusOwner(string s) => s == null ? "" : s.Split('·')[0];

        #endregion

        #region Messages

        /// <summary>Shows a short message (two at most on screen) and keeps it in the journal.</summary>
        /// <param name="journal">Also write it in the journal (off for lines a journal header already says).</param>
        public void Toast(string text, float seconds, bool journal = true)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            if (journal) AddToJournal(text);
            _pending.Enqueue((text, seconds));
        }

        /// <summary>Removes the messages on screen and the ones waiting.</summary>
        public void ClearToasts()
        {
            _pending.Clear();
            foreach (var (go, _) in _toasts) Fade(go);
            _toasts.Clear();
        }

        /// <summary>Only into the journal (the event was already shown another way, by the showcase for instance).</summary>
        public void Log(string text) => AddToJournal(text);

        /// <summary>Starts a new section in the journal ("Jour 2", "Nuit 2").</summary>
        public void Header(string text)
        {
            if (_lastHeader == text) return;
            _lastHeader = text;
            AddToJournal($"<color=#FFD54D>— {text} —</color>");
        }

        public void Update()
        {
            float now = Time.unscaledTime;
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                if (now < _toasts[i].until) continue;
                Fade(_toasts[i].go);
                _toasts.RemoveAt(i);
                Restack();
            }
            while (_pending.Count > 0 && _toasts.Count < MaxToasts)
            {
                var (text, seconds) = _pending.Dequeue();
                // When messages pile up, each one stays a shorter time.
                float duration = _pending.Count > 2 ? Mathf.Min(seconds, 1.2f) : seconds;
                var go = MakeToast(text);
                _toasts.Add((go, now + duration));
                Restack();
            }
        }

        private GameObject MakeToast(string text)
        {
            var pill = Pill("Toast", Vector2.zero, new Vector2(700, 46), out var label, 26, _toastArea);
            pill.anchorMin = pill.anchorMax = new Vector2(0.5f, 1f);
            label.text = text;
            label.enableAutoSizing = true;
            label.fontSizeMin = 18;
            label.fontSizeMax = 26;
            // Fit the pill to the text.
            float width = Mathf.Clamp(label.GetPreferredValues(text, 1000, 46).x + 48, 220, 740);
            pill.sizeDelta = new Vector2(width, 46);
            var group = pill.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            LMotion.Create(0f, 1f, 0.2f).Bind(a => { if (group != null) group.alpha = a; }).AddTo(pill.gameObject);
            LMotion.Create(Vector3.one * 0.85f, Vector3.one, 0.25f).WithEase(Ease.OutBack).BindToLocalScale(pill).AddTo(pill.gameObject);
            return pill.gameObject;
        }

        private void Restack()
        {
            // Newest at the bottom, older ones pushed up.
            for (int i = 0; i < _toasts.Count; i++)
            {
                var rt = (RectTransform)_toasts[i].go.transform;
                float y = -30 - (i * 50);
                LMotion.Create(rt.anchoredPosition, new Vector2(0, y), 0.2f).WithEase(Ease.OutQuad).BindToAnchoredPosition(rt).AddTo(rt.gameObject);
            }
        }

        private static void Fade(GameObject go)
        {
            if (go == null) return;
            var group = go.GetComponent<CanvasGroup>();
            LMotion.Create(group.alpha, 0f, 0.25f).WithOnComplete(() => { if (go != null) Object.Destroy(go); })
                .Bind(a => { if (group != null) group.alpha = a; }).AddTo(go);
        }

        #endregion

        #region Showcase

        /// <summary>
        /// Shows another player's action: the card (or a card back when it is hidden) leaves the player's panel,
        /// stops in the middle of the camp with a caption, then flies to its target or back to the player.
        /// <paramref name="pace"/> above 1 makes it faster (to catch up when actions pile up).
        /// </summary>
        public async UniTask Showcase(Texture art, RectTransform from, RectTransform to, string caption, bool hidden, float pace = 1f)
        {
            AddToJournal(caption);
            pace = Mathf.Max(0.25f, pace);
            _stage.gameObject.SetActive(true);
            _stage.SetAsLastSibling();
            _stageCard.texture = art != null && !hidden ? art : _cardBack;
            _stageCard.color = hidden ? NightTint : Color.white;
            _stageCaption.text = caption;
            _stageCaption.color = hidden ? NightTint : Color.white;

            var card = _stageCard.rectTransform;
            Vector3 centre = _root.TransformPoint(AnchorPoint(new Vector2(0.5f, 0.75f)));
            Vector3 start = from != null ? Centre(from) : centre;
            card.position = start;
            card.localScale = Vector3.one * 0.25f;
            card.localRotation = Quaternion.Euler(0, 0, -12);
            _stageGroup.alpha = 1;
            var capGroupColor = _stageCaption.color;
            _stageCaption.color = new Color(capGroupColor.r, capGroupColor.g, capGroupColor.b, 0);

            float fly = 0.32f / pace;
            await UniTask.WhenAll(
                LMotion.Create(start, centre, fly).WithEase(Ease.OutCubic).BindToPosition(card).ToUniTask(),
                LMotion.Create(Vector3.one * 0.25f, Vector3.one, fly).WithEase(Ease.OutBack).BindToLocalScale(card).ToUniTask(),
                LMotion.Create(-12f, 0f, fly).WithEase(Ease.OutQuad).Bind(z => card.localRotation = Quaternion.Euler(0, 0, z)).ToUniTask(),
                LMotion.Create(0f, 1f, fly).Bind(a => _stageCaption.color = new Color(capGroupColor.r, capGroupColor.g, capGroupColor.b, a)).ToUniTask());

            await UniTask.Delay((int)((hidden ? 750 : 1150) / pace));

            // Off to the target (it gets a pulse), or back to the player for a card they keep (face down).
            var end = to != null ? to : from;
            Vector3 endPos = end != null ? Centre(end) : centre + Vector3.up * 50;
            float leave = 0.3f / pace;
            await UniTask.WhenAll(
                LMotion.Create(centre, endPos, leave).WithEase(Ease.InCubic).BindToPosition(card).ToUniTask(),
                LMotion.Create(Vector3.one, Vector3.one * 0.2f, leave).WithEase(Ease.InQuad).BindToLocalScale(card).ToUniTask(),
                LMotion.Create(1f, 0f, leave).Bind(a => _stageCaption.color = new Color(capGroupColor.r, capGroupColor.g, capGroupColor.b, a)).ToUniTask());
            if (to != null) _ = LMotion.Punch.Create(to.localScale, Vector3.one * 0.18f, 0.35f).BindToLocalScale(to);
            _stage.gameObject.SetActive(false);
        }

        private Vector3 AnchorPoint(Vector2 anchor)
        {
            var r = _root.rect;
            return new Vector3(r.xMin + r.width * anchor.x, r.yMin + r.height * anchor.y, 0);
        }

        private static Vector3 Centre(RectTransform t) => t.TransformPoint(t.rect.center);

        #endregion

        #region Journal

        private void AddToJournal(string text)
        {
            _journal.Add(text);
            if (_journal.Count > MaxJournal) _journal.RemoveAt(0);
            if (_journalPanel != null && _journalPanel.activeSelf) RefreshJournal();
        }

        private void BuildJournalButton()
        {
            var pill = Pill("JournalButton", new Vector2(0.5f, 0.965f), new Vector2(110, 52), out var label, 24);
            pill.anchorMin = pill.anchorMax = new Vector2(0f, 0.965f);
            pill.anchoredPosition = new Vector2(148, 0); // right of the settings gear, left of the status line
            label.text = "Journal";
            var image = pill.GetComponent<Image>();
            image.raycastTarget = true;
            var button = pill.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(ToggleJournal);
        }

        private void ToggleJournal()
        {
            if (_journalPanel == null) BuildJournal();
            bool open = !_journalPanel.activeSelf;
            _journalPanel.SetActive(open);
            if (!open) return;
            _journalPanel.transform.SetAsLastSibling();
            RefreshJournal();
            var rt = (RectTransform)_journalPanel.transform.GetChild(0);
            LMotion.Create(Vector3.one * 0.9f, Vector3.one, 0.2f).WithEase(Ease.OutBack).BindToLocalScale(rt);
        }

        private void RefreshJournal()
        {
            _journalText.text = string.Join("\n", _journal);
            Canvas.ForceUpdateCanvases();
            _journalScroll.verticalNormalizedPosition = 0; // newest at the bottom
        }

        private void BuildJournal()
        {
            // Full-screen dim that closes the journal when touched, with a scrolling sheet in the middle.
            _journalPanel = new GameObject("Journal", typeof(RectTransform), typeof(Image), typeof(Button));
            var rt = (RectTransform)_journalPanel.transform;
            rt.SetParent(_root, false);
            Stretch(rt);
            var dim = _journalPanel.GetComponent<Image>();
            dim.color = new Color(0, 0, 0, 0.55f);
            var close = _journalPanel.GetComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(ToggleJournal);

            var sheet = new GameObject("Sheet", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
            var srt = (RectTransform)sheet.transform;
            srt.SetParent(rt, false);
            srt.anchorMin = new Vector2(0.06f, 0.2f);
            srt.anchorMax = new Vector2(0.94f, 0.9f);
            srt.offsetMin = srt.offsetMax = Vector2.zero;
            sheet.GetComponent<Image>().color = new Color(0.12f, 0.09f, 0.07f, 0.96f);

            var content = new GameObject("Content", typeof(RectTransform), typeof(ContentSizeFitter));
            var crt = (RectTransform)content.transform;
            crt.SetParent(srt, false);
            crt.anchorMin = new Vector2(0, 1);
            crt.anchorMax = new Vector2(1, 1);
            crt.pivot = new Vector2(0.5f, 1);
            crt.offsetMin = crt.offsetMax = Vector2.zero;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _journalText = Label(crt, "Text", 26);
            _journalText.alignment = TextAlignmentOptions.TopLeft;
            _journalText.margin = new Vector4(28, 24, 28, 24);
            _journalText.lineSpacing = 12;
            var trt = _journalText.rectTransform;
            trt.anchorMin = new Vector2(0, 1);
            trt.anchorMax = new Vector2(1, 1);
            trt.pivot = new Vector2(0.5f, 1);
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            _journalText.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            content.AddComponent<VerticalLayoutGroup>().childControlHeight = true;

            _journalScroll = sheet.GetComponent<ScrollRect>();
            _journalScroll.content = crt;
            _journalScroll.horizontal = false;
            _journalScroll.movementType = ScrollRect.MovementType.Clamped;

            var title = Label(srt, "Title", 34);
            title.text = "Journal de la partie";
            title.color = Gold;
            var tt = title.rectTransform;
            tt.anchorMin = new Vector2(0, 1);
            tt.anchorMax = new Vector2(1, 1);
            tt.pivot = new Vector2(0.5f, 0);
            tt.sizeDelta = new Vector2(0, 60);
            tt.anchoredPosition = new Vector2(0, 6);
            title.transform.SetParent(rt, true);

            var hint = Label(rt, "Hint", 22);
            hint.text = "(toucher en dehors pour fermer)";
            hint.color = new Color(1, 1, 1, 0.6f);
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(0.5f, 0.17f);
            hint.rectTransform.sizeDelta = new Vector2(600, 40);
            _journalPanel.SetActive(false);
        }

        #endregion

        #region Building blocks

        private RectTransform Pill(string name, Vector2 anchor, Vector2 size, out TMP_Text label, float fontSize, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent != null ? parent : _root, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = PillColor;
            image.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.45f);
            outline.effectDistance = new Vector2(2, -2);
            label = Label(rt, "Label", fontSize);
            Stretch(label.rectTransform);
            return rt;
        }

        private TMP_Text Label(Transform parent, string name, float size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (_font != null) tmp.font = _font;
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.outlineWidth = 0.2f;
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

        #endregion
    }
}
