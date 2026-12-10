namespace Wendogo
{
    /// <summary>Who an FX is about, from the local player's point of view.</summary>
    public class FXEventContext
    {
        public FXEventType fxType;
        /// <summary>The player's seat in the match (-1: nobody in particular).</summary>
        public int seat = -1;
        /// <summary>Where the player sits on this screen: 0 = local player, 1-3 = the other players' panels.</summary>
        public int slot;
        public bool IsLocal => slot == 0;
        public string playerName;
    }
}
