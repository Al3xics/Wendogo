using UnityEngine;
using Wendogo.Rules;

/// <summary>
/// Art and identity of one card. Its rules live in <see cref="Wendogo.Rules.Match"/>, keyed by <see cref="Kind"/>.
/// IDs travel in analytics and saved data: never renumber them (1xxx = played face up, 2xxx = played face down).
/// </summary>
[CreateAssetMenu(fileName = "CardData", menuName = "Scriptable Objects/CardData")]
public class CardDataSO : ScriptableObject
{
    public Texture2D CardVisual;
    [Tooltip("Shown on long press: the card's rules text.")]
    public Texture2D EffectVisual;
    public string Name;
    public CardKind Kind;
    public bool isPassive;
    public int ID;
    [Tooltip("Analytics event recorded when this card is played. Empty: none.")]
    public string analyticsEvent;
    // The card's name and rules text are in the Cards string table: card.{Kind} and card.{Kind}.effect.
}
