using UnityEngine;

namespace Wendogo
{
    public class CardObjectData : MonoBehaviour
    {
        public CardDataSO Card;
        /// <summary>Server id of this card instance (0 for display-only cards).</summary>
        public int Uid;
        public bool isSelected;
        public GameObject auraSelect;
        public GameObject aurPassive;
    }
}
