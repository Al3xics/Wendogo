using Wendogo.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Wendogo
{
    /// <summary>
    /// A card of the menu gallery: tap it to show it big, tap the big card to turn it to its rules. The rules picture
    /// is in French; in English the picture stays and the rules are written over it (Cards table).
    /// </summary>
    public class OpenCardUI : MonoBehaviour
    {
        [SerializeField] private Sprite imageWithText;
        [SerializeField] private GameObject panel;
        [Tooltip("Which card this is, for its English rules. Filled by Tools/Wendigo/Localize Labels.")]
        [SerializeField] private CardKind kind;
        [SerializeField] private bool hasKind;

        private GameObject _panelCard;
        private GameObject _panelButton;
        private Sprite _image;
        private Button _button;
        private bool _showingRules;

        // The gallery card shown big (they share one big-card panel).
        private static OpenCardUI _shown;

        private void Awake()
        {
            _panelButton = panel.transform.GetChild(0).gameObject;
            _panelCard = panel.transform.GetChild(1).gameObject;
            _button = GetComponent<Button>();
            _image = GetComponent<Image>().sprite;
            _button.onClick.AddListener(OnButtonImageClick);
        }

        private void OnEnable() => Loc.Changed += Redraw;
        private void OnDisable() => Loc.Changed -= Redraw;

        private void OnButtonImageClick()
        {
            panel.SetActive(true);
            _shown = this;
            _showingRules = false;
            Redraw();
            _panelButton.GetComponent<Button>().onClick.AddListener(OnButtonPanelClick);
            _panelCard.GetComponent<Button>().onClick.AddListener(OnButtonCardClick);
        }

        private void OnButtonPanelClick()
        {
            _panelButton.GetComponent<Button>().onClick.RemoveListener(OnButtonPanelClick);
            _panelCard.GetComponent<Button>().onClick.RemoveListener(OnButtonCardClick);
            CardRulesOverlay.Hide(_panelCard.transform);
            if (_shown == this) _shown = null;
            panel.SetActive(false);
        }

        private void OnButtonCardClick()
        {
            _showingRules = !_showingRules;
            Redraw();
        }

        // French: the rules picture. English: the card picture with its rules written over it.
        private void Redraw()
        {
            if (_shown != this || _panelCard == null) return;
            bool written = _showingRules && Loc.English && hasKind;
            _panelCard.GetComponent<Image>().sprite = _showingRules && !written ? imageWithText : _image;
            if (written) CardRulesOverlay.Show((RectTransform)_panelCard.transform, kind, GalleryFont());
            else CardRulesOverlay.Hide(_panelCard.transform);
        }

        private TMP_FontAsset GalleryFont()
        {
            var canvas = panel.GetComponentInParent<Canvas>();
            var text = canvas != null ? canvas.GetComponentInChildren<TMP_Text>(true) : null;
            return text != null ? text.font : null;
        }

#if UNITY_EDITOR
        /// <summary>Editor tool: sets which card this is from its rules picture.</summary>
        public bool AssignKind(CardKind cardKind)
        {
            if (hasKind && kind == cardKind) return false;
            kind = cardKind;
            hasKind = true;
            return true;
        }

        public Sprite RulesPicture => imageWithText;
#endif
    }
}
