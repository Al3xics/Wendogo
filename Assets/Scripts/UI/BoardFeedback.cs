using System.Collections.Generic;
using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;
using Wendogo.Rules;

namespace Wendogo
{
    /// <summary>
    /// Short tweens on the board that show where something happened: floating numbers over hearts and resources,
    /// a shake when a player is hurt, a pulse when a player acts, and a highlight on the player whose turn it is.
    /// A pure view: <see cref="GameClient"/> calls it with screen slots (0 = me, 1-3 = other panels).
    /// </summary>
    public class BoardFeedback
    {
        private static readonly Color Hurt = new(1f, 0.32f, 0.28f);
        private static readonly Color Good = new(0.45f, 1f, 0.45f);
        private static readonly Color Info = new(1f, 0.86f, 0.35f);
        private static readonly Color TurnColor = new(1f, 0.84f, 0.3f);

        private readonly PlayerUI _board;
        private readonly Transform _layer;
        private readonly Dictionary<Transform, MotionHandle> _scale = new();
        private readonly Dictionary<Transform, MotionHandle> _shake = new();
        private readonly Dictionary<TMP_Text, Color> _nameColors = new();
        private MotionHandle _turnBob;
        private Transform _turnPanel;
        private Vector3 _turnPanelScale;

        public BoardFeedback(PlayerUI board)
        {
            _board = board;
            var canvas = board.GetComponentInParent<Canvas>();
            _layer = canvas != null ? canvas.rootCanvas.transform : board.transform;
        }

        /// <summary>Hit points changed: red "-N" and a shake, or green "+N" and a pulse.</summary>
        public void Hp(int slot, int delta)
        {
            var anchor = _board.HpAnchor(slot);
            if (anchor == null || delta == 0) return;
            Float(anchor, delta > 0 ? $"+{delta}" : delta.ToString(), delta > 0 ? Good : Hurt, 72);
            if (delta < 0) Shake(anchor, 14f);
            else Pulse(anchor, 0.15f);
        }

        /// <summary>A resource count changed: "+N"/"-N" over the counter, which pulses.</summary>
        public void Resource(int slot, Resource resource, int delta)
        {
            var anchor = _board.ResourceAnchor(slot, resource);
            if (anchor == null || delta == 0) return;
            Float(anchor, delta > 0 ? $"+{delta}" : delta.ToString(), delta > 0 ? Good : Hurt, 60);
            Pulse(anchor, 0.35f);
        }

        /// <summary>A short word over a player's panel (dodge, trap, silence...).</summary>
        public void Word(int slot, string text, bool bad = false)
        {
            var name = _board.NameText(slot);
            var anchor = name != null ? name.rectTransform : _board.HpAnchor(slot);
            if (anchor == null) return;
            Float(anchor, text, bad ? Hurt : Info, 50);
            Pulse(anchor, 0.2f);
        }

        /// <summary>A player did something: their name pulses.</summary>
        public void Acted(int slot)
        {
            var name = _board.NameText(slot);
            if (name != null) Pulse(name.rectTransform, 0.2f);
        }

        /// <summary>Highlights the name of the player whose turn it is (-1 = nobody).</summary>
        public void Turn(int slot)
        {
            for (int s = 0; s <= _board.otherSlots.Count; s++)
            {
                var name = _board.NameText(s);
                if (name == null) continue;
                if (!_nameColors.ContainsKey(name)) _nameColors[name] = name.color;
                name.color = s == slot ? TurnColor : _nameColors[name];
                if (s == slot) Pulse(name.rectTransform, 0.3f);
            }

            // The panel of another player whose turn it is breathes gently until the turn passes.
            if (_turnBob.IsActive()) _turnBob.Cancel();
            if (_turnPanel != null) _turnPanel.localScale = _turnPanelScale;
            _turnPanel = slot >= 1 ? _board.PanelAnchor(slot) : null;
            if (_turnPanel == null) return;
            _turnPanelScale = _turnPanel.localScale;
            _turnBob = LMotion.Create(_turnPanelScale, _turnPanelScale * 1.1f, 0.55f).WithEase(Ease.InOutSine)
                .WithLoops(-1, LoopType.Yoyo).BindToLocalScale(_turnPanel).AddTo(_turnPanel);
        }

        private void Pulse(Transform t, float strength)
        {
            if (_scale.TryGetValue(t, out var running) && running.IsActive()) running.Complete();
            var baseScale = t.localScale;
            _scale[t] = LMotion.Punch.Create(baseScale, baseScale * strength, 0.4f).BindToLocalScale(t);
        }

        private void Shake(Transform t, float strength)
        {
            if (_shake.TryGetValue(t, out var running) && running.IsActive()) running.Complete();
            _shake[t] = LMotion.Shake.Create(t.localPosition, new Vector3(strength, strength * 0.4f, 0f), 0.4f)
                .WithFrequency(14).BindToLocalPosition(t);
        }

        /// <summary>Text that rises from the anchor and fades out.</summary>
        private void Float(RectTransform anchor, string text, Color color, float size)
        {
            var go = new GameObject("Feedback", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(_layer, false);
            rt.SetAsLastSibling();
            // Start at the visual centre of the anchor (rows have their pivot on the left edge), a little above it.
            rt.position = anchor.TransformPoint(anchor.rect.center) + anchor.TransformVector(new Vector3(0, anchor.rect.height * 0.5f, 0));
            rt.sizeDelta = new Vector2(400, 100);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (_board.Font != null) tmp.font = _board.Font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.outlineWidth = 0.32f;
            tmp.outlineColor = new Color32(20, 12, 8, 255);
            tmp.raycastTarget = false;

            var start = rt.anchoredPosition;
            LMotion.Create(start, start + new Vector2(0, 110), 1.1f).WithEase(Ease.OutCubic).BindToAnchoredPosition(rt).AddTo(go);
            LMotion.Punch.Create(Vector3.one, Vector3.one * 0.4f, 0.35f).BindToLocalScale(rt).AddTo(go);
            LMotion.Create(1f, 0f, 0.45f).WithDelay(0.65f).BindToColorA(tmp).AddTo(go);
            Object.Destroy(go, 1.2f);
        }
    }
}
