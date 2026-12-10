using System;
using System.Collections.Generic;
using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wendogo
{
    /// <summary>
    /// The "play" and "trash" areas of the board. It only reports where a card was released; the game client
    /// decides what that means. Releases are forgiving: the trash counts a little beyond its frame, and anything
    /// released clearly above the hand (and not on the trash) is a play. While a card is dragged, the zones light
    /// up and the one under the finger says what letting go will do.
    /// </summary>
    public class CardDropZone : MonoBehaviour
    {
        /// <summary>Card released on a zone, and whether it was the trash.</summary>
        public static event Action<CardObjectData, bool> OnCardDropped;

        private static readonly List<CardDropZone> Active = new();
        private static readonly Color HotTint = new(1f, 0.85f, 0.45f);

        [SerializeField] private bool isBurning;
        public bool IsTrash => isBurning;

        private Image _image;
        private TMP_Text _label;
        private string _idleText;
        private Color _idleColor;
        private Vector3 _idleScale;
        private bool _armed, _hot;
        private MotionHandle _pulse;

        private void Awake()
        {
            _image = GetComponent<Image>();
            _label = GetComponentInChildren<TMP_Text>(true);
            _idleText = _label != null ? _label.text : null;
            _idleColor = _image != null ? _image.color : Color.white;
            _idleScale = transform.localScale;
        }

        private void OnEnable() => Active.Add(this);

        private void OnDisable()
        {
            Active.Remove(this);
            SetState(false, false);
        }

        /// <summary>The zone a card released here goes to, or null (the card goes back to the hand).</summary>
        public static CardDropZone ZoneAt(PointerEventData e)
        {
            CardDropZone play = null, trash = null;
            foreach (var z in Active)
                if (z.isActiveAndEnabled) { if (z.isBurning) trash = z; else play = z; }
            var cam = e.pressEventCamera != null ? e.pressEventCamera : e.enterEventCamera;
            if (cam == null && (play ?? trash) is { } any) cam = any.CanvasCamera;
            if (trash != null && Contains(trash, e.position, cam, 1.2f)) return trash;
            if (play != null && (Contains(play, e.position, cam, 1.1f) || AboveLowerQuarter(play, e.position, cam))) return play;
            return null;
        }

        /// <summary>Called while a card is dragged: every zone shows it can take the card, the one under it glows.</summary>
        public static void Hover(PointerEventData e)
        {
            var target = ZoneAt(e);
            foreach (var z in Active) z.SetState(true, z == target);
        }

        public static void EndHover()
        {
            foreach (var z in Active.ToArray()) z.SetState(false, false);
        }

        // The camera of the canvas the zone is drawn on (Screen Space Camera needs it to read pointer positions).
        private Camera CanvasCamera
        {
            get
            {
                var canvas = GetComponentInParent<Canvas>();
                return canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            }
        }

        public static void Report(CardObjectData card, CardDropZone zone) => OnCardDropped?.Invoke(card, zone.isBurning);

        private void SetState(bool armed, bool hot)
        {
            if (_armed == armed && _hot == hot) return;
            _armed = armed;
            _hot = hot;
            if (_pulse.IsActive()) _pulse.Cancel();
            transform.localScale = _idleScale;
            if (_image != null) _image.color = hot ? _idleColor * HotTint : _idleColor;
            if (_label != null && _idleText != null)
                _label.text = hot ? Loc.T(isBurning ? "zone.discard_hot" : "zone.play_hot")
                    : _label.TryGetComponent<LocalizedText>(out var idle) ? idle.Value : _idleText;
            if (hot) _pulse = LMotion.Create(_idleScale, _idleScale * 1.06f, 0.35f).WithEase(Ease.InOutSine)
                .WithLoops(-1, LoopType.Yoyo).BindToLocalScale(transform).AddTo(this);
            else if (armed) _pulse = LMotion.Create(_idleScale, _idleScale * 1.02f, 0.6f).WithEase(Ease.InOutSine)
                .WithLoops(-1, LoopType.Yoyo).BindToLocalScale(transform).AddTo(this);
        }

        private static bool Contains(CardDropZone z, Vector2 screen, Camera cam, float grow)
        {
            var rt = (RectTransform)z.transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screen, cam, out var local)) return false;
            var r = rt.rect;
            var c = r.center;
            return Mathf.Abs(local.x - c.x) <= r.width * grow / 2 && Mathf.Abs(local.y - c.y) <= r.height * grow / 2;
        }

        // Above the lower quarter of the play zone: the card left the hand, so the player means to play it.
        private static bool AboveLowerQuarter(CardDropZone z, Vector2 screen, Camera cam)
        {
            var rt = (RectTransform)z.transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screen, cam, out var local)) return false;
            var r = rt.rect;
            return local.y >= r.yMin + r.height * 0.25f;
        }
    }
}
