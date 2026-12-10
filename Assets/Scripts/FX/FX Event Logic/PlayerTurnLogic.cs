using UnityEngine;

namespace Wendogo
{
    [CreateAssetMenu(fileName = "PlayerTurnLogic", menuName = "FX/FX Event Logic/Player Turn")]
    public class PlayerTurnLogic : FXEventLogicBase
    {
        public override void PreFX(FXEventAsset asset, FXEventContext context)
        {
            var popupText = FXEventManager.Instance.popupText;
            popupText.text = context.IsLocal
                ? PopupSentences.Instance.thisPlayerTurnText
                : PopupSentences.Instance.ReplaceX(PopupSentences.Instance.otherPlayerTurnText, context.playerName);
        }

        public override void PostFX(FXEventAsset asset, FXEventContext context)
        {
            FXEventManager.Instance.popupText.text = "";
        }
    }
}