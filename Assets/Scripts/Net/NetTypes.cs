using System;
using Unity.Netcode;
using Wendogo.Rules;

namespace Wendogo
{
    /// <summary>One player as the receiving client is allowed to see them.</summary>
    public struct NetPlayer : INetworkSerializable
    {
        public int Hp, Food, Wood, FaceDown;
        public bool Alive, Silenced;

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref Hp); s.SerializeValue(ref Food); s.SerializeValue(ref Wood);
            s.SerializeValue(ref FaceDown); s.SerializeValue(ref Alive); s.SerializeValue(ref Silenced);
        }
    }

    /// <summary>The whole match as one client is allowed to see it. Built by the host for each seat.</summary>
    public sealed class NetSnapshot : INetworkSerializable
    {
        public int Seat = -1;
        public Role Role;
        public Stage Stage;
        public Phase Phase;
        public int Day;
        public int CurrentSeat = -1;
        public int ActionPoints, DiscardsLeft;
        public float TurnSecondsLeft, VoteSecondsLeft;
        public CardKind VoteKind;
        public bool HasVoted, WendigoAttackUsed, CanDecoy;
        public int RitualFood, RitualWood;
        public bool SabotageFood, SabotageWood;
        public int ActionDeck, ResourceDeck;
        public Winner Winner;
        public EndReason EndReason;
        public int WendigoSeat = -1; // known only by the Wendigo, and by everybody once the match is over
        public NetPlayer[] Players = Array.Empty<NetPlayer>();
        public int[] HandUids = Array.Empty<int>();
        public byte[] HandKinds = Array.Empty<byte>();
        public byte[] FaceDown = Array.Empty<byte>();
        public byte[] FaceDownTurns = Array.Empty<byte>(); // turns left for timed cards (Double Ration, Bonus Wood), else 0

        public bool IsMyTurn => Stage == Stage.Turn && CurrentSeat == Seat;
        public NetPlayer Me => Players[Seat];

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref Seat); s.SerializeValue(ref Role); s.SerializeValue(ref Stage); s.SerializeValue(ref Phase);
            s.SerializeValue(ref Day); s.SerializeValue(ref CurrentSeat); s.SerializeValue(ref ActionPoints); s.SerializeValue(ref DiscardsLeft);
            s.SerializeValue(ref TurnSecondsLeft); s.SerializeValue(ref VoteSecondsLeft); s.SerializeValue(ref VoteKind);
            s.SerializeValue(ref HasVoted); s.SerializeValue(ref WendigoAttackUsed); s.SerializeValue(ref CanDecoy);
            s.SerializeValue(ref RitualFood); s.SerializeValue(ref RitualWood); s.SerializeValue(ref SabotageFood); s.SerializeValue(ref SabotageWood);
            s.SerializeValue(ref ActionDeck); s.SerializeValue(ref ResourceDeck); s.SerializeValue(ref Winner); s.SerializeValue(ref EndReason);
            s.SerializeValue(ref WendigoSeat);
            s.SerializeValue(ref Players); s.SerializeValue(ref HandUids); s.SerializeValue(ref HandKinds); s.SerializeValue(ref FaceDown);
            s.SerializeValue(ref FaceDownTurns);
        }
    }

    /// <summary>Network copy of a <see cref="MatchEvent"/> (without its audience).</summary>
    public struct NetEvent : INetworkSerializable
    {
        public Rules.EventType Type;
        public int Actor, Target, A, B;
        public CardKind Card;
        public Resource Resource;
        public byte[] Cards;

        public static NetEvent From(MatchEvent e)
        {
            var cards = new byte[e.Cards.Length];
            for (int i = 0; i < cards.Length; i++) cards[i] = (byte)e.Cards[i];
            return new NetEvent { Type = e.Type, Actor = e.Actor, Target = e.Target, A = e.A, B = e.B, Card = e.Card, Resource = e.Resource, Cards = cards };
        }

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref Type); s.SerializeValue(ref Actor); s.SerializeValue(ref Target); s.SerializeValue(ref A); s.SerializeValue(ref B);
            s.SerializeValue(ref Card); s.SerializeValue(ref Resource);
            Cards ??= Array.Empty<byte>();
            s.SerializeValue(ref Cards);
        }

        public override string ToString() => $"{Type} actor={Actor} target={Target} card={Card} res={Resource} a={A} b={B}";
    }
}
