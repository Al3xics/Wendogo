using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Wendogo
{
    /// <summary>The "play" and "trash" areas of the board. It only reports drops; the game client decides what they mean.</summary>
    public class CardDropZone : MonoBehaviour, IDropHandler
    {
        /// <summary>Card dropped, and whether it was dropped on the trash.</summary>
        public static event Action<CardObjectData, bool> OnCardDropped;

        [SerializeField] private bool isBurning;
        public bool IsTrash => isBurning;

        public void OnDrop(PointerEventData eventData)
        {
            var dragged = eventData.pointerDrag;
            if (dragged == null || !enabled) return;
            if (!dragged.TryGetComponent<CardDragHandler>(out var drag) || !drag.enabled) return;
            if (!dragged.TryGetComponent<CardObjectData>(out var cod)) return;
            OnCardDropped?.Invoke(cod, isBurning);
        }
    }
}
