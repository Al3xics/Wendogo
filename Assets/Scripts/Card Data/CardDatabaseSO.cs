using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using Wendogo.Rules;

/// <summary>Every card's art, found by ID or by rules kind.</summary>
[CreateAssetMenu(fileName = "CardDatabase", menuName = "Scriptable Objects/CardDatabase")]
public class CardDatabaseSO : ScriptableObject
{
    [FormerlySerializedAs("CardList")]
    public List<CardDataSO> cardList = new();

    private readonly Dictionary<int, CardDataSO> _byId = new();
    private readonly Dictionary<CardKind, CardDataSO> _byKind = new();

    private void OnEnable() => Rebuild();

    private void Rebuild()
    {
        _byId.Clear();
        _byKind.Clear();
        foreach (var card in cardList)
        {
            if (card == null) continue;
            _byId.TryAdd(card.ID, card);
            if (card.Kind != CardKind.None) _byKind.TryAdd(card.Kind, card);
        }
    }

    public CardDataSO GetCardByID(int id)
    {
        if (_byId.Count == 0) Rebuild();
        return _byId.TryGetValue(id, out var card) ? card : null;
    }

    public CardDataSO Get(CardKind kind)
    {
        if (_byKind.Count == 0) Rebuild();
        return _byKind.TryGetValue(kind, out var card) ? card : null;
    }
}
