using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UnityEngine;
using UnityEngine.EventSystems;
using LitMotion;
using LitMotion.Extensions;
using UnityEngine.UI;

namespace Wendogo
{
    /// <summary>
    /// Handles player interactions with individual cards via tap/click and long-press preview.
    /// Designed to avoid conflicts with CardDragHandler.
    /// </summary>
    public class CardClickHandler : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler
    {
        // Data/visuals
        private CardObjectData _cardObjectData;     // Reference to the CardObjectData on this GameObject
        private RawImage _cardImage;                // Card visual
        private CanvasGroup _canvasGroup;

        public static event Action<CardObjectData> OnCardClicked; // Event when any card is clicked

        // Original state (for preview reset)
        private Vector3 _originalScale;
        private Vector3 _originalLocalPosition;
        private Quaternion _originalRotation;
        private Texture _cardTexture;

        // Long-press handling
        private CancellationTokenSource _cts;

        // Coordination flags
        private bool _isDragging;                   // Set from CardDragHandler
        private bool _isPreviewing;                 // True while the card is shown big (long press or selection)
        private bool _pinned;                       // Shown big by a selection: stays until HideLarge
        private bool _suppressClick;                // The release that ends a long press is not a tap

        [Header("Long-Press Settings")]
        [SerializeField] private float _longPressSeconds = 0.45f;
        [Tooltip("Height of the previewed card, as a share of the screen height.")]
        [SerializeField, Range(0.2f, 0.9f)] private float _previewHeight = 0.55f;
        [SerializeField] private float _previewTween = 0.12f;

        // Where the card lives outside the preview (the hand or a face-down slot).
        private Transform _homeParent;
        private int _homeSibling;
        private Canvas _previewCanvas; // added for the preview only: draws the card above the camp's character sprites
        private const int PreviewSortingOrder = 2000;

        /// <summary>True while the card is shown big; the hand layout leaves it alone meanwhile.</summary>
        public bool IsPreviewing => _isPreviewing;

        /// <summary>True while a selection keeps the card shown big.</summary>
        public bool IsPinned => _pinned;

        private void Awake()
        {
            _cardObjectData = GetComponent<CardObjectData>();
            _cardImage = GetComponentInChildren<RawImage>(true);
            _canvasGroup = GetComponent<CanvasGroup>();
        }

        /// <summary>
        /// Called by CardDragHandler to mark drag intent/state.
        /// </summary>
        public void SetDragging(bool value)
        {
            _isDragging = value;

            // If a drag begins while preview is pending/active, cancel the preview.
            if (value)
            {
                CancelPreviewToken();
                if (_isPreviewing)
                {
                    ResetPreviewVisuals();
                }
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            // Ignore click/hold logic if a drag is in progress (or about to), or while a selection shows the card
            if (_isDragging || _pinned) return;
            _suppressClick = false;

            // Only allow preview when raycasts are enabled (i.e., NOT dragging)
            if (_canvasGroup != null && !_canvasGroup.blocksRaycasts)
                return;

            CacheOriginalState();
            transform.SetAsLastSibling();

            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            _ = RunLongPressPreviewAsync(token);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_pinned) return;
            // If user actually dragged, do not fight the drag handler.
            if (eventData.dragging || _isDragging)
            {
                CancelPreviewToken();
                // If a preview was active, quietly reset it
                if (_isPreviewing) ResetPreviewVisuals();
                return;
            }

            // Reset only if we changed something for preview
            CancelPreviewToken();
            if (_isPreviewing)
            {
                _suppressClick = true;
                ResetPreviewVisuals();
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            // A tap (not the end of a long press or a drag). A tap on a selected card reaches the client too: it unselects.
            if (_isDragging || _suppressClick || (_isPreviewing && !_pinned))
            {
                _suppressClick = false;
                return;
            }

            OnCardClicked?.Invoke(_cardObjectData);
        }

        private async UniTaskVoid RunLongPressPreviewAsync(CancellationToken token)
        {
            try
            {
                await UniTask.WaitForSeconds(_longPressSeconds, cancellationToken: token);
                var root = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
                ShowLarge(root.TransformPoint(root.rect.center), _previewHeight, pinned: false);
            }
            catch (OperationCanceledException)
            {
                // Swallow: user lifted or started drag
            }
        }

        /// <summary>
        /// Shows the card big and upright at a point of the screen, above everything else, with its rules.
        /// A pinned card (a selection) stays until <see cref="HideLarge"/>; a long-press preview ends on release.
        /// </summary>
        public void ShowLarge(Vector3 worldCentre, float heightShare, bool pinned)
        {
            if (_isPreviewing) { _pinned = pinned; return; }
            if (pinned) CacheOriginalState();
            CancelPreviewToken();
            FindAnyObjectByType<HandManager>()?.StopLayout(transform); // a running hand tween would tilt it
            _isPreviewing = true;
            _pinned = pinned;
            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            var canvasRt = (RectTransform)canvas.transform;
            var rt = (RectTransform)transform;
            _homeParent = transform.parent;
            _homeSibling = transform.GetSiblingIndex();
            transform.SetParent(canvasRt, true);
            transform.SetAsLastSibling();
            transform.localRotation = Quaternion.identity;
            if (!TryGetComponent(out _previewCanvas))
            {
                _previewCanvas = gameObject.AddComponent<Canvas>();
                _previewCanvas.overrideSorting = true;
                _previewCanvas.sortingLayerID = canvas.sortingLayerID;
                _previewCanvas.sortingOrder = PreviewSortingOrder;
                gameObject.AddComponent<GraphicRaycaster>(); // a nested canvas needs its own raycaster to stay tappable
            }
            else _previewCanvas = null; // the card has a canvas of its own: leave it alone

            float scale = canvasRt.rect.height * heightShare / Mathf.Max(1f, rt.rect.height);
            _ = LMotion.Create(transform.position, worldCentre, _previewTween).WithEase(Ease.OutQuad)
                   .BindToPosition(transform);
            _ = LMotion.Create(transform.localScale, Vector3.one * scale, _previewTween).WithEase(Ease.OutBack)
                   .BindToLocalScale(transform);

            if (_cardObjectData != null && _cardImage != null && _cardObjectData.Card != null)
            {
                // The written version of the card carries its rules. Cards without a correct one show their
                // picture with the rules text from the card data instead.
                var card = _cardObjectData.Card;
                if (card.EffectVisual != null) _cardImage.texture = card.EffectVisual;
                else if (!string.IsNullOrWhiteSpace(card.effectDescription)) ShowRulesText(card.effectDescription);
            }
        }

        /// <summary>Puts a card shown big back where it was.</summary>
        public void HideLarge()
        {
            if (!_isPreviewing) return;
            ResetPreviewVisuals();
        }

        private GameObject _rulesTextRoot;
        private TMPro.TextMeshProUGUI _rulesTextLabel;
        private Transform _rulesText => _rulesTextRoot != null ? _rulesTextRoot.transform : null;

        /// <summary>A dark band over the lower half of the card with its rules, built once per card.</summary>
        private void ShowRulesText(string text)
        {
            if (_rulesTextRoot == null)
            {
                _rulesTextRoot = new GameObject("RulesText", typeof(RectTransform), typeof(Image));
                var rt = (RectTransform)_rulesTextRoot.transform;
                rt.SetParent(_cardImage.transform, false);
                rt.anchorMin = new Vector2(0.1f, 0.12f);
                rt.anchorMax = new Vector2(0.9f, 0.55f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                var bg = _rulesTextRoot.GetComponent<Image>();
                bg.color = new Color(0.17f, 0.1f, 0.07f, 0.92f);
                bg.raycastTarget = false;

                var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TMPro.TextMeshProUGUI>();
                var lrt = label.rectTransform;
                lrt.SetParent(rt, false);
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = lrt.offsetMax = Vector2.zero;
                label.alignment = TMPro.TextAlignmentOptions.Center;
                label.color = new Color(0.98f, 0.93f, 0.85f);
                label.enableAutoSizing = true;
                label.fontSizeMin = 1;
                label.fontSizeMax = 200;
                label.margin = new Vector4(4, 4, 4, 4);
                label.raycastTarget = false;
                var font = FindAnyObjectByType<PlayerUI>()?.Font;
                if (font != null) label.font = font;
                _rulesTextLabel = label;
            }
            _rulesTextLabel.text = text;
            _rulesTextRoot.SetActive(true);
        }

        private void CacheOriginalState()
        {
            _originalScale = transform.localScale;
            _originalRotation = transform.localRotation;
            _originalLocalPosition = transform.localPosition;
            if (_cardImage != null)
            {
                _cardTexture = _cardImage.texture;
            }
        }

        private void ResetPreviewVisuals()
        {
            // Back to the hand or slot, then restore transform & texture
            if (_homeParent != null)
            {
                transform.SetParent(_homeParent, true);
                transform.SetSiblingIndex(Mathf.Min(_homeSibling, _homeParent.childCount - 1));
                _homeParent = null;
            }
            if (_previewCanvas != null)
            {
                if (TryGetComponent<GraphicRaycaster>(out var raycaster)) Destroy(raycaster);
                Destroy(_previewCanvas);
                _previewCanvas = null;
            }
            transform.localScale = _originalScale;
            transform.localRotation = _originalRotation;
            transform.localPosition = _originalLocalPosition;

            if (_cardImage != null)
            {
                _cardImage.texture = _cardTexture;
            }
            if (_rulesText != null) _rulesText.gameObject.SetActive(false);

            _isPreviewing = false;
            _pinned = false;
            FindAnyObjectByType<HandManager>()?.Relayout();
        }

        private void CancelPreviewToken()
        {
            if (_cts != null && !_cts.IsCancellationRequested)
            {
                _cts.Cancel();
                _cts.Dispose();
                _cts = null;
            }
        }

        private void OnDestroy()
        {
            _cts?.Cancel();
            _cts?.Dispose();
        }
    }
}
