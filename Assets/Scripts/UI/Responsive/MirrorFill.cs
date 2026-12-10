using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wendogo
{
    /// <summary>
    /// Keeps a background's proportions when its rect gets wider than the design: instead of stretching the art,
    /// the extra width shows mirrored copies of it (the texture's U wrap mode must be Mirror). At the design width
    /// the art is shown once, exactly as authored.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public sealed class MirrorFill : UIBehaviour
    {
        [Tooltip("Width, in canvas units, that shows the art exactly once (its width on a 9:16 screen).")]
        [SerializeField] private float designWidth = 800f;

        private RawImage _image;

        public float DesignWidth { get => designWidth; set { designWidth = value; Apply(); } }

        protected override void OnEnable()
        {
            base.OnEnable();
            Apply();
        }

        protected override void OnRectTransformDimensionsChange() => Apply();

        private void Apply()
        {
            if (_image == null) _image = GetComponent<RawImage>();
            float width = ((RectTransform)transform).rect.width;
            if (_image == null || width <= 0f || designWidth <= 0f) return;
            // Narrower than the design: the sides are cropped, never squeezed.
            float u = width / designWidth;
            var uv = _image.uvRect;
            uv.width = u;
            uv.x = 0.5f - u / 2f;
            _image.uvRect = uv;
        }
    }
}
