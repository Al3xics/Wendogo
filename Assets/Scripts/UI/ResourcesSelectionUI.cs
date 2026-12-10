using System;
using TMPro;
using UnityEngine;

namespace Wendogo
{
    /// <summary>Food / wood picker used by Offering, Decoy, Blood Bounty, and to choose a resource type.</summary>
    public class ResourcesSelectionUI : MonoBehaviour
    {
        [Header("Possessed Resources Text")]
        [SerializeField] private TMP_Text foodText;
        [SerializeField] private TMP_Text woodText;
        [Header("Incremented/Decremented Text")]
        [SerializeField] private TMP_Text foodCptText;
        [SerializeField] private TMP_Text woodCptText;

        private int _food, _wood, _maxFood, _maxWood, _minTotal, _maxTotal;

        public static event Action<int, int> OnResourcesValidated;

        /// <summary>Opens the picker. The player may pick up to the maxima, with a total between the two bounds.</summary>
        public void Open(int maxFood, int maxWood, int minTotal, int maxTotal)
        {
            _maxFood = Mathf.Max(0, maxFood);
            _maxWood = Mathf.Max(0, maxWood);
            _minTotal = minTotal;
            _maxTotal = maxTotal;
            foodText.text = _maxFood.ToString();
            woodText.text = _maxWood.ToString();
            ResetResources();
        }

        public void ValidateResources()
        {
            int total = _food + _wood;
            if (total < _minTotal || total > _maxTotal) return;
            OnResourcesValidated?.Invoke(_food, _wood);
        }

        public void ResetResources()
        {
            _food = 0;
            _wood = 0;
            foodCptText.text = "0";
            woodCptText.text = "0";
        }

        public void Increment(bool isFood)
        {
            if (_food + _wood >= _maxTotal) return;
            if (isFood) _food = Mathf.Min(_food + 1, _maxFood);
            else _wood = Mathf.Min(_wood + 1, _maxWood);
            Refresh();
        }

        public void Decrement(bool isFood)
        {
            if (isFood) _food = Mathf.Max(_food - 1, 0);
            else _wood = Mathf.Max(_wood - 1, 0);
            Refresh();
        }

        private void Refresh()
        {
            foodCptText.text = _food.ToString();
            woodCptText.text = _wood.ToString();
        }
    }
}
