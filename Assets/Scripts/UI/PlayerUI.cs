using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Wendogo.Rules;
using UnityEngine.UI;

namespace Wendogo
{
    [Serializable]
    public struct SpriteSwap
    {
        public Image image;
        public Sprite sprite;
    }

    /// <summary>The look of one character (seat 0-3).</summary>
    [Serializable]
    public struct CharacterLook
    {
        public RuntimeAnimatorController animator;
        public Sprite frame;
        public Texture2D portrait;
    }

    /// <summary>The local player's board and the other players' panels. A pure view: <see cref="GameClient"/> drives it.</summary>
    public class PlayerUI : MonoBehaviour
    {
        public static PlayerUI Instance { get; private set; }

        [Header("Local player")]
        [SerializeField] private TextMeshProUGUI foodCount;
        [SerializeField] private TextMeshProUGUI woodCount;
        [SerializeField] private TextMeshProUGUI paCount;
        [SerializeField] private TextMeshProUGUI timerCount;
        [SerializeField] private TextMeshProUGUI playerName;
        [SerializeField] public List<GameObject> hearts = new();
        [Tooltip("The local player's frame (its sprite shows the character).")]
        public GameObject OwnerPlayer;

        [Header("Other players, in seat order after the local player")]
        public List<OtherPlayerUIContent> otherSlots = new();

        [Header("Ritual")]
        [SerializeField] private RitualUI _ritualObject;

        [Header("Wendigo")]
        [SerializeField] private List<SpriteSwap> wendigoSkin = new();
        [SerializeField] private GameObject _attackButton;
        [SerializeField] private GameObject _decoyButton;

        [Header("Characters, by seat")]
        [SerializeField] private List<CharacterLook> characters = new();

        [Header("Voice")]
        [SerializeField] private Image imageComponentMuteButton;
        [SerializeField] private Sprite unmutedImage;
        [SerializeField] private Sprite mutedImage;

        private bool _userMuted;
        private bool _forcedMute;
        private int _lastRitualStage = -1;
        private int _lastRitualFood = -1, _lastRitualWood = -1;

        public bool UserMuted => _userMuted;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) Destroy(this);
        }

        public CharacterLook Character(int seat) => characters.Count == 0 ? default : characters[seat % characters.Count];

        public void SetLocal(string name, int seat)
        {
            playerName.text = name;
            var look = Character(seat);
            if (OwnerPlayer != null && look.frame != null) OwnerPlayer.GetComponent<Image>().sprite = look.frame;
        }

        public void SetHp(int hp)
        {
            for (int i = 0; i < hearts.Count; i++) hearts[i].SetActive(i < hp);
        }

        public void SetResources(int food, int wood)
        {
            foodCount.text = food.ToString();
            woodCount.text = wood.ToString();
        }

        public void SetActionPoints(string text) => paCount.text = text;
        private TMP_Text _timerLabel;

        /// <summary>
        /// The timer row: its words ("Temps restant : ", "Tour de Léa : ") and the seconds, in one text so a long
        /// name never runs into the number.
        /// </summary>
        public void SetTimer(string label, int seconds)
        {
            if (_timerLabel == null) _timerLabel = timerCount.transform.parent.GetComponent<TMP_Text>();
            if (_timerLabel == null) { timerCount.text = seconds.ToString(); return; }
            if (timerCount.text.Length > 0) timerCount.text = "";
            string text = label + seconds;
            if (_timerLabel.text != text) _timerLabel.text = text;
        }

        /// <summary>Shows or hides the "Temps restant" row (the end-turn button takes its place on the player's turn).</summary>
        public void ShowTimer(bool on)
        {
            var row = timerCount.transform.parent.gameObject;
            if (row.activeSelf != on) row.SetActive(on);
        }

        public void SetOther(int slot, string name, int seat, NetPlayer view, bool isKnownWendigo)
        {
            var ui = otherSlots[slot];
            ui.gameObject.SetActive(true);
            if (ui.nameUI != null) ui.nameUI.text = name;
            if (ui.icon != null && Character(seat).animator != null && ui.icon.runtimeAnimatorController != Character(seat).animator)
                ui.icon.runtimeAnimatorController = Character(seat).animator;
            ui.StandOnShadow();
            ui.foodUI.text = view.Food.ToString();
            ui.woodUI.text = view.Wood.ToString();
            for (int i = 0; i < ui.hearts.Count; i++) ui.hearts[i].SetActive(i < view.Hp);
            for (int i = 0; i < ui.passiveCards.Count; i++) ui.passiveCards[i].SetActive(i < view.FaceDown);
            if (ui.deadMark != null) ui.deadMark.SetActive(!view.Alive);
            if (ui.muteMark != null) ui.muteMark.SetActive(view.Silenced && view.Alive);
            if (ui.wendigoMark != null) ui.wendigoMark.SetActive(isKnownWendigo);
        }

        public void HideOther(int slot) => otherSlots[slot].gameObject.SetActive(false);

        // Anchors for feedback tweens. Screen slot 0 = the local player, 1-3 = otherSlots[slot - 1].
        private OtherPlayerUIContent Other(int slot) => slot >= 1 && slot <= otherSlots.Count ? otherSlots[slot - 1] : null;

        public RectTransform HpAnchor(int slot)
        {
            var other = Other(slot);
            var list = slot == 0 ? hearts : other != null ? other.hearts : null;
            return list != null && list.Count > 0 && list[0] != null ? list[0].transform.parent as RectTransform : null;
        }

        public RectTransform ResourceAnchor(int slot, Resource resource)
        {
            TextMeshProUGUI text;
            if (slot == 0) text = resource == Resource.Food ? foodCount : woodCount;
            else
            {
                var ui = Other(slot);
                if (ui == null) return null;
                text = resource == Resource.Food ? ui.foodUI : ui.woodUI;
            }
            return text != null ? text.rectTransform : null;
        }

        /// <summary>The whole panel of a player (slot 0: the local player's frame).</summary>
        public RectTransform PanelAnchor(int slot)
        {
            if (slot == 0) return OwnerPlayer != null ? OwnerPlayer.transform as RectTransform : null;
            var other = Other(slot);
            return other != null ? other.transform as RectTransform : null;
        }

        public TextMeshProUGUI NameText(int slot)
        {
            if (slot == 0) return playerName;
            var other = Other(slot);
            return other != null ? other.nameUI : null;
        }

        public TMP_FontAsset Font => foodCount != null ? foodCount.font : null;

        /// <summary>Shows the ritual's progress. Raises the ritual FX when a stage is reached.</summary>
        public void SetRitual(int food, int wood, int foodGoal, int woodGoal)
        {
            _ritualObject.foodUI.text = food.ToString();
            _ritualObject.woodUI.text = wood.ToString();
            for (int i = 0; i < _ritualObject.woodGaugeParts.Count; i++) _ritualObject.woodGaugeParts[i].SetActive(i < wood);
            // The food gauge is made of 3 nested images: one per 2 food.
            for (int i = 0; i < _ritualObject.foodGaugeParts.Count; i++)
                _ritualObject.foodGaugeParts[i].SetActive(food >= (i + 1) * foodGoal / Mathf.Max(1, _ritualObject.foodGaugeParts.Count));

            int total = food + wood, max = foodGoal + woodGoal;
            int stage = total >= max ? 2 : total >= 2 * max / 3 ? 1 : total >= max / 3 ? 0 : -1;
            for (int i = 0; i < _ritualObject.ritualParts.Count; i++) _ritualObject.ritualParts[i].SetActive(stage >= 0 && i <= stage);

            bool first = _lastRitualFood < 0;
            if (!first)
            {
                if (wood >= woodGoal && _lastRitualWood < woodGoal) Raise(FXEventType.OnRitualWoodComplete);
                if (food >= foodGoal && _lastRitualFood < foodGoal) Raise(FXEventType.OnRitualFoodComplete);
                if (stage > _lastRitualStage && stage >= 0) Raise(stage == 0 ? FXEventType.OnRitual1 : stage == 1 ? FXEventType.OnRitual2 : FXEventType.OnRitual3);
            }
            _lastRitualStage = stage;
            _lastRitualFood = food;
            _lastRitualWood = wood;
        }

        private static void Raise(FXEventType type) => GameEvents.RaiseLocalFX(new FXEventContext { fxType = type });

        public void SetWendigoUI()
        {
            foreach (var swap in wendigoSkin)
                if (swap.image != null) swap.image.sprite = swap.sprite;
            if (_attackButton != null) _attackButton.SetActive(true);
            if (_decoyButton != null) _decoyButton.SetActive(true);
        }

        public void SetWendigoButtons(bool attack, bool decoy)
        {
            if (_attackButton != null) _attackButton.GetComponent<Button>().interactable = attack;
            if (_decoyButton != null) _decoyButton.GetComponent<Button>().interactable = decoy;
        }

        public GameObject AttackButton => _attackButton;

        // Mute button (persistent listener in the scene).
        public void MuteUnmuteMyself()
        {
            if (_forcedMute) return;
            _userMuted = !_userMuted;
            ApplyMute();
        }

        /// <summary>Night, silence or death mute the player whatever they chose.</summary>
        public void SetForcedMute(bool forced)
        {
            if (_forcedMute == forced) return;
            _forcedMute = forced;
            ApplyMute();
        }

        private void ApplyMute()
        {
            bool mute = _forcedMute || _userMuted;
            if (imageComponentMuteButton != null) imageComponentMuteButton.sprite = mute ? mutedImage : unmutedImage;
            if (!AutoSessionBootstrapper.AutoConnect && SessionManager.Instance != null) SessionManager.Instance.MutePlayer(mute);
        }
    }
}
