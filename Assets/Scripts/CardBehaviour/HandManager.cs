using System.Collections.Generic;
using System.Linq;
using LitMotion;
using LitMotion.Extensions;
using UnityEngine;
using UnityEngine.Splines;
using Wendogo.Rules;

namespace Wendogo
{
    /// <summary>
    /// Shows the local player's hand and face-down cards. It mirrors what the host says the player holds:
    /// cards are matched by their server id, so a refused play simply puts the card back.
    /// </summary>
    public class HandManager : MonoBehaviour
    {
        [SerializeField] private GameObject _cardPrefab;
        [SerializeField] public int _maxHandSize = 5;
        [SerializeField] private SplineContainer _splineContainer;
        [Tooltip("Raises the whole hand above its spline, in canvas units, so more of each card shows.")]
        [SerializeField] private float _handLift = 40f;
        public Transform _spawnPoint;
        public Transform _handTransform;
        [SerializeField] private CardsHandler _cardsHandler;
        [Tooltip("Board slots where face-down cards are shown, in order.")]
        public List<Transform> passiveSlots = new();

        private readonly Dictionary<int, GameObject> _cards = new();
        private readonly List<int> _order = new();
        private readonly List<GameObject> _passives = new();
        private readonly HashSet<int> _pending = new();
        // The layout tweens running on each card (position, rotation, scale), so they can be stopped.
        private readonly Dictionary<Transform, MotionHandle[]> _layout = new();
        private bool _interactable;

        public IReadOnlyList<int> HandOrder => _order;

        private void Awake()
        {
            if (_handTransform == null) _handTransform = GameObject.FindWithTag("hand").transform;
        }

        public CardDataSO Data(CardKind kind) => _cardsHandler.Database.Get(kind);

        /// <summary>Makes the shown hand match the host's.</summary>
        public void Sync(int[] uids, byte[] kinds)
        {
            var keep = new HashSet<int>(uids);
            foreach (var uid in _cards.Keys.ToList())
            {
                if (keep.Contains(uid)) continue;
                var go = _cards[uid];
                _cards.Remove(uid);
                _order.Remove(uid);
                _pending.Remove(uid);
                if (go != null) Vanish(go);
            }

            for (int i = 0; i < uids.Length; i++)
            {
                if (_cards.ContainsKey(uids[i])) continue;
                var go = Instantiate(_cardPrefab, _spawnPoint.position, _spawnPoint.rotation, _handTransform);
                go.transform.localScale = Vector3.zero;
                _cardsHandler.ApplyCardData(go, Data((CardKind)kinds[i]));
                go.GetComponent<CardObjectData>().Uid = uids[i];
                if (_dimmed) { var img = go.GetComponentInChildren<UnityEngine.UI.RawImage>(true); if (img != null) img.color = DimColor; }
                _cards[uids[i]] = go;
                _order.Add(uids[i]);
            }

            // A card the player tried to play and the host refused comes back to the hand.
            foreach (var uid in _pending.ToList())
            {
                _pending.Remove(uid);
                if (_cards.TryGetValue(uid, out var go)) Restore(go);
            }

            SetInteractable(_interactable);
            UpdateCardPositions();
        }

        /// <summary>
        /// Hides a card the player just played until the host confirms or refuses it. With a destination (the play
        /// zone or the trash) the card first flies there.
        /// </summary>
        public void MarkPending(CardObjectData card, Transform destination = null)
        {
            _pending.Add(card.Uid);
            var t = card.transform;
            StopLayout(t);
            if (destination == null)
            {
                LMotion.Create(t.localScale, Vector3.zero, 0.25f).WithEase(Ease.InBack).BindToLocalScale(t);
                return;
            }
            var rt = destination as RectTransform;
            var end = rt != null ? rt.TransformPoint(rt.rect.center) : destination.position;
            t.SetAsLastSibling();
            _layout[t] = new[]
            {
                LMotion.Create(t.position, end, 0.3f).WithEase(Ease.OutCubic).BindToPosition(t).AddTo(t),
                LMotion.Create(t.localRotation, Quaternion.identity, 0.2f).BindToLocalRotation(t).AddTo(t),
                LMotion.Create(t.localScale, Vector3.zero, 0.25f).WithDelay(0.2f).WithEase(Ease.InBack).BindToLocalScale(t).AddTo(t),
            };
        }

        /// <summary>Puts back a card the player gave up playing (a cancelled target choice, for instance).</summary>
        public void Cancel(CardObjectData card)
        {
            _pending.Remove(card.Uid);
            Restore(card.gameObject);
            UpdateCardPositions();
        }

        private void Restore(GameObject go)
        {
            StopLayout(go.transform);
            var drag = go.GetComponent<CardDragHandler>();
            drag._canvasGroup.blocksRaycasts = true;
            go.GetComponent<CardObjectData>().auraSelect.SetActive(false);
            go.transform.SetParent(_handTransform, true);
            LMotion.Create(go.transform.localScale, Vector3.one * _cardScale, 0.2f).WithEase(Ease.OutBack).BindToLocalScale(go.transform);
        }

        /// <summary>
        /// Local scale that gives a hand card the prefab's world size. The game canvas is Screen Space Camera
        /// with a small scale, so the prefab's own scale (1) under the hand would make the cards tiny.
        /// </summary>
        private float _cardScale => _cardPrefab.transform.localScale.x / Mathf.Max(0.0001f, _handTransform.lossyScale.x);

        private void Vanish(GameObject go)
        {
            var t = go.transform;
            StopLayout(t); // a flight to the play zone may still be running
            LMotion.Create(t.localScale, Vector3.zero, 0.3f).WithEase(Ease.InBack)
                .WithOnComplete(() => { if (go != null) Destroy(go); })
                .BindToLocalScale(t).AddTo(go);
        }

        public void SetInteractable(bool on)
        {
            _interactable = on;
            foreach (var go in _cards.Values)
            {
                if (go == null) continue;
                var drag = go.GetComponent<CardDragHandler>();
                if (!on && drag._canvasGroup != null && !drag._canvasGroup.blocksRaycasts) drag.RevertPosition();
                // A card shown big by a selection is not dragged (its buttons play it).
                drag.enabled = on && !(go.TryGetComponent<CardClickHandler>(out var click) && click.IsPinned);
            }
        }

        private bool _dimmed;

        /// <summary>Greys the hand while it is not the player's turn (the cards can still be read).</summary>
        public void SetDimmed(bool dimmed)
        {
            if (_dimmed == dimmed) return;
            _dimmed = dimmed;
            foreach (var go in _cards.Values) Tint(go, dimmed);
        }

        private static readonly Color DimColor = new(0.62f, 0.62f, 0.66f);

        private static void Tint(GameObject go, bool dimmed)
        {
            if (go == null) return;
            var image = go.GetComponentInChildren<UnityEngine.UI.RawImage>(true);
            if (image == null) return;
            var from = image.color;
            var to = dimmed ? DimColor : Color.white;
            LMotion.Create(from, to, 0.25f).Bind(c => { if (image != null) image.color = c; }).AddTo(go);
        }

        /// <summary>
        /// Stops the layout tweens of a card. A card shown big leaves the hand: a tween still running would keep
        /// tilting and moving it.
        /// </summary>
        public void StopLayout(Transform card)
        {
            if (!_layout.TryGetValue(card, out var motions)) return;
            foreach (var m in motions) if (m.IsActive()) m.Cancel();
            _layout.Remove(card);
        }

        /// <summary>Puts every hand card back in its place (after a card preview, for instance).</summary>
        public void Relayout() => UpdateCardPositions();

        private void UpdateCardPositions()
        {
            if (_order.Count == 0) return;
            float cardSpacing = 1f / _maxHandSize;
            float first = 0.5f - (_order.Count - 1) * cardSpacing / 2;
            Spline spline = _splineContainer.Spline;
            Vector3 lift = _handTransform.TransformVector(new Vector3(0, _handLift, 0));
            for (int i = 0; i < _order.Count; i++)
            {
                var card = _cards[_order[i]];
                if (card == null || _pending.Contains(_order[i])) continue;
                if (card.TryGetComponent<CardClickHandler>(out var click) && click.IsPreviewing) continue;
                float p = first + i * cardSpacing;
                Vector3 pos = (Vector3)spline.EvaluatePosition(p) + lift;
                Vector3 forward = spline.EvaluateTangent(p);
                Vector3 up = spline.EvaluateUpVector(p);
                Quaternion rotation = Quaternion.LookRotation(up, Vector3.Cross(up, forward).normalized);
                card.transform.SetSiblingIndex(i);
                StopLayout(card.transform);
                _layout[card.transform] = new[]
                {
                    LMotion.Create(card.transform.position, pos, 0.25f).WithEase(Ease.OutQuad).BindToPosition(card.transform).AddTo(card.transform),
                    LMotion.Create(card.transform.localRotation, rotation, 0.25f).BindToLocalRotation(card.transform).AddTo(card.transform),
                    LMotion.Create(card.transform.localScale, Vector3.one * _cardScale, 0.2f).BindToLocalScale(card.transform).AddTo(card.transform),
                };
            }
        }

        /// <summary>Shows the player's face-down cards on the board slots.</summary>
        public void SyncPassives(byte[] kinds, byte[] turnsLeft)
        {
            // Each slot's label shows the turns left of a timed card, and nothing on an empty slot.
            for (int i = 0; i < passiveSlots.Count; i++)
            {
                var label = SlotLabel(passiveSlots[i]);
                if (label == null) continue;
                int turns = i < kinds.Length && turnsLeft != null && i < turnsLeft.Length ? turnsLeft[i] : 0;
                label.gameObject.SetActive(turns > 0);
                if (turns > 0) label.text = Loc.T(turns == 1 ? "ui.turns_left_one" : "ui.turns_left_many", turns);
            }

            var wanted = kinds.Select(k => (CardKind)k).ToList();
            var shown = _passives.Select(p => p.GetComponent<CardObjectData>().Card?.Kind ?? CardKind.None).ToList();
            if (wanted.SequenceEqual(shown)) return;

            foreach (var p in _passives) if (p != null) Vanish(p);
            _passives.Clear();
            for (int i = 0; i < wanted.Count && i < passiveSlots.Count; i++)
            {
                var slot = passiveSlots[i];
                var go = Instantiate(_cardPrefab, slot);
                _cardsHandler.ApplyCardData(go, Data(wanted[i]));
                go.GetComponent<CardDragHandler>().enabled = false;
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.localRotation = Quaternion.Euler(0, 0, -90);
                rt.localScale = Vector3.zero;
                // Lying on its side, the card fills the slot (its height along the slot's width).
                var slotRect = ((RectTransform)slot).rect;
                var cardRect = rt.rect;
                float fit = 0.92f * Mathf.Min(slotRect.width / cardRect.height, slotRect.height / cardRect.width);
                LMotion.Create(Vector3.zero, Vector3.one * fit, 0.25f).WithEase(Ease.OutBack).BindToLocalScale(rt);
                SlotLabel(slot)?.transform.SetAsLastSibling(); // turns left stay readable on the card
                _passives.Add(go);
            }
        }

        private static TMPro.TMP_Text SlotLabel(Transform slot) => slot.Find("Text (TMP)")?.GetComponent<TMPro.TMP_Text>();

        // Wendigo buttons on the board call these (persistent listeners in the scene).
        public void PlayAttackCard() => GameClient.Instance?.OnWendigoAttackButton();
        public void PlayLeurreCard() => GameClient.Instance?.OnDecoyButton();
    }
}
