using UnityEngine;
using UnityEngine.UI;

namespace Wendogo
{
    /// <summary>Applies a card's art and data to a card object.</summary>
    public class CardsHandler : MonoBehaviour
    {
        [SerializeField] private CardDatabaseSO _cardDatabase;
        public CardDatabaseSO Database => _cardDatabase;

        public void ApplyCardData(GameObject card, CardDataSO cardData)
        {
            var rawImage = card.GetComponentInChildren<RawImage>();
            if (rawImage != null && cardData != null) rawImage.texture = cardData.CardVisual;
            card.GetComponent<CardObjectData>().Card = cardData;
            card.name = cardData != null ? cardData.Name : "Card";
        }
    }
}
