using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Wendogo
{
    /// <summary>
    /// No longer read by the game: the turn popup's sentences are in the UI string table
    /// (<c>popup.your_turn</c>, <c>popup.their_turn</c>, see <see cref="Loc"/>). Kept because team scenes use the prefab.
    /// </summary>
    public class PopupSentences : MonoBehaviour
    {
        #region Instance
        
        /// <summary>
        /// Gets the singleton instance of the <see cref="PopupSentences"/>.
        /// This property provides access to the single, globally accessible instance
        /// of the <see cref="PopupSentences"/> class, ensuring it follows a singleton pattern.
        /// </summary>
        public static PopupSentences Instance { get; private set; }

        #endregion
        
        #region Variables
        
        [Tooltip("{x} is replaced by the player's name.")]
        
        [Space(10), TextArea(3, 10)]
        public string otherPlayerTurnText = "C'est au tour de {x} !";
        
        [Space(10), TextArea(3, 10)]
        public string thisPlayerTurnText = "A toi de jouer !";

        #endregion

        #region Basic Methods

        public void Awake()
        {
            if (!Instance)
                Instance = this;
            
            if (otherPlayerTurnText == null) throw new Exception("'otherPlayerTurnText' is null !");
            if (thisPlayerTurnText == null) throw new Exception("'thisPlayerTurnText' is null !");
        }

        public string ReplaceX(string messageToComplete, string valueUsedToReplaceX)
        {
            return messageToComplete.Replace("{x}", valueUsedToReplaceX);
        }

        #endregion

        #region Exemple

        // [TextArea(3, 10)]
        // public string messageTemplate = "Il y a actuellement {count} joueurs connectés.";
        //
        // public List<string> players = new();
        //
        // [Button("Afficher message")]
        // private void ShowFormattedMessage()
        // {
        //     string result = messageTemplate.Replace("{count}", players.Count.ToString());
        //     Debug.Log(result);
        // }

        #endregion
    }
}