using System.Linq;
using NUnit.Framework;

namespace Wendogo.Rules.Tests
{
    /// <summary>Each test names the GDD rule it checks. Seat 3 is the Wendigo, turn order 0,1,2,3.</summary>
    public class MatchTests
    {
        private Match _m;
        private const int W = 3;

        [SetUp]
        public void SetUp()
        {
            _m = new Match(new RulesConfig { VoteEveryXDays = 0 }, seed: 42);
            _m.Start(wendigoSeat: W, turnOrder: new[] { 0, 1, 2, 3 });
            _m.DrainEvents();
        }

        private int Give(int seat, CardKind k) => _m.GiveCard(seat, k).Uid;
        private void Play(int seat, CardKind k, PlayArgs a)
        {
            var r = _m.PlayCard(seat, Give(seat, k), a);
            Assert.IsTrue(r.Ok, r.ToString());
        }
        private void EndTurns(int count) { for (int i = 0; i < count; i++) Assert.IsTrue(_m.EndTurn(_m.CurrentSeat).Ok); }
        private void ToNight() { while (_m.Phase == Phase.Day) EndTurns(1); }
        private void ToDay() { while (_m.Phase == Phase.Night) EndTurns(1); }

        [Test] public void Setup_EightHp_FiveCards_ThreeActionTwoResource()
        {
            foreach (var p in _m.Players)
            {
                Assert.AreEqual(8, p.Hp);
                Assert.AreEqual(5, p.Hand.Count);
                Assert.AreEqual(2, p.Hand.Count(c => CardRules.IsResourceCard(c.Kind)));
            }
            Assert.AreEqual(1, _m.Players.Count(p => p.Role == Role.Wendigo));
            Assert.AreEqual(Phase.Day, _m.Phase);
            Assert.AreEqual(2, _m.ActionPoints);
        }

        [Test] public void Roles_ArePrivate()
        {
            var m = new Match(seed: 1);
            m.Start();
            var roles = m.DrainEvents().Where(e => e.Type == EventType.RoleAssigned).ToList();
            Assert.AreEqual(4, roles.Count);
            Assert.IsTrue(roles.All(e => e.Audience.Length == 1 && e.Audience[0] == e.Target));
        }

        [Test] public void TwoActionPoints_EachCardCostsOne()
        {
            Play(0, CardKind.Wood1, PlayArgs.None);
            Play(0, CardKind.Food1, PlayArgs.None);
            var r = _m.PlayCard(0, Give(0, CardKind.Wood1), PlayArgs.None);
            Assert.IsFalse(r.Ok);
        }

        [Test] public void Discard_UpToTwo_Free()
        {
            var hand = _m.Players[0].Hand.ToList();
            Assert.IsTrue(_m.Discard(0, hand[0].Uid).Ok);
            Assert.IsTrue(_m.Discard(0, hand[1].Uid).Ok);
            Assert.IsFalse(_m.Discard(0, hand[2].Uid).Ok);
            Assert.AreEqual(2, _m.ActionPoints);
        }

        [Test] public void Draw_ChooseDeck_AndRefillAtEndOfTurn()
        {
            var hand = _m.Players[0].Hand.ToList();
            _m.Discard(0, hand[0].Uid);
            _m.Discard(0, hand[1].Uid);
            Assert.IsTrue(_m.Draw(0, DeckType.Resource).Ok);
            Assert.IsTrue(CardRules.IsResourceCard(_m.Players[0].Hand.Last().Kind));
            EndTurns(1);
            Assert.AreEqual(5, _m.Players[0].Hand.Count);
        }

        [Test] public void Timeout_SkipsTurn()
        {
            _m.Tick(46);
            Assert.AreEqual(1, _m.CurrentSeat);
        }

        [Test] public void OnlyCurrentPlayerActs()
        {
            Assert.IsFalse(_m.PlayCard(1, Give(1, CardKind.Wood1), PlayArgs.None).Ok);
        }

        [Test] public void Harvest_OneAndTwo()
        {
            Play(0, CardKind.Wood2, PlayArgs.None);
            Play(0, CardKind.Food1, PlayArgs.None);
            Assert.AreEqual(2, _m.Players[0].Wood);
            Assert.AreEqual(1, _m.Players[0].Food);
        }

        [Test] public void DayThenNight_ThenDawnHunger()
        {
            ToNight();
            Assert.AreEqual(Phase.Night, _m.Phase);
            _m.SetResources(0, 1, 0);
            ToDay();
            Assert.AreEqual(2, _m.Day);
            Assert.AreEqual(0, _m.Players[0].Food);
            Assert.AreEqual(8, _m.Players[0].Hp);
            Assert.AreEqual(7, _m.Players[1].Hp, "no food: lose 1 HP");
        }

        [Test] public void Night_HidesChangesUntilDawn()
        {
            ToNight();
            int seat = _m.CurrentSeat;
            Play(seat, CardKind.Wood1, PlayArgs.None);
            Assert.AreEqual(1, _m.Players[seat].Wood);
            Assert.AreEqual(0, _m.PublicView(seat).Wood, "public view frozen at night");
            Assert.AreEqual(1, _m.SelfView(seat).Wood, "player sees own change");
            var ev = _m.DrainEvents();
            Assert.IsTrue(ev.Where(e => e.Type == EventType.CardPlayed).All(e => e.Audience != null && e.Audience.SequenceEqual(new[] { seat })));
            ToDay();
            Assert.AreEqual(1, _m.PublicView(seat).Wood);
        }

        [Test] public void WendigoAttack_NightOnly_OncePerNight_DeathAtDawn()
        {
            Assert.IsFalse(_m.UseWendigoAction(W, CardKind.WendigoAttack, PlayArgs.At(0)).Ok);
            ToNight();
            while (_m.CurrentSeat != W) EndTurns(1);
            Assert.IsTrue(_m.UseWendigoAction(W, CardKind.WendigoAttack, PlayArgs.At(0)).Ok);
            Assert.IsFalse(_m.UseWendigoAction(W, CardKind.WendigoAttack, PlayArgs.At(1)).Ok);
            Assert.AreEqual(7, _m.Players[0].Hp);
            Assert.AreEqual(8, _m.PublicView(0).Hp);
            Assert.AreEqual(8, _m.SelfView(0).Hp, "victim learns at dawn");
        }

        [Test] public void Trap_ReducesDamageByOne()
        {
            Play(0, CardKind.Trap, PlayArgs.None);
            ToNight();
            while (_m.CurrentSeat != W) EndTurns(1);
            _m.UseWendigoAction(W, CardKind.WendigoAttack, PlayArgs.At(0));
            Assert.AreEqual(8, _m.Players[0].Hp);
            Assert.AreEqual(0, _m.Players[0].FaceDown.Count);
        }

        [Test] public void Brawl_AddsOneToNextAttack()
        {
            EndTurns(3);
            Play(W, CardKind.Brawl, PlayArgs.None);
            ToNight();
            while (_m.CurrentSeat != W) EndTurns(1);
            _m.UseWendigoAction(W, CardKind.WendigoAttack, PlayArgs.At(0));
            Assert.AreEqual(6, _m.Players[0].Hp);
        }

        [Test] public void BloodBounty_PlusOneDamage_TwoChosenResources()
        {
            Play(0, CardKind.BloodBounty, PlayArgs.Res(1, 1));
            ToNight();
            while (_m.CurrentSeat != W) EndTurns(1);
            _m.UseWendigoAction(W, CardKind.WendigoAttack, PlayArgs.At(0));
            Assert.AreEqual(6, _m.Players[0].Hp);
            Assert.AreEqual(1, _m.Players[0].Food);
            Assert.AreEqual(1, _m.Players[0].Wood);
        }

        [Test] public void Sacrifice_ProtectorTakesDamage()
        {
            Play(0, CardKind.Sacrifice, PlayArgs.At(1));
            ToNight();
            while (_m.CurrentSeat != W) EndTurns(1);
            _m.UseWendigoAction(W, CardKind.WendigoAttack, PlayArgs.At(1));
            Assert.AreEqual(8, _m.Players[1].Hp);
            Assert.AreEqual(7, _m.Players[0].Hp);
        }

        [Test] public void FightOrFlight_SurvivorDodges_WendigoHits()
        {
            var m = new Match(new RulesConfig { VoteEveryXDays = 0 }, seed: 7);
            m.Start(wendigoSeat: W, turnOrder: new[] { 0, 3, 1, 2 }); // night order: 2,0,3,1
            while (m.Phase == Phase.Day) m.EndTurn(m.CurrentSeat);
            Assert.AreEqual(2, m.CurrentSeat);
            m.EndTurn(2);
            Assert.IsTrue(m.PlayCard(0, m.GiveCard(0, CardKind.FightOrFlight).Uid, PlayArgs.None).Ok);
            m.EndTurn(0);
            Assert.IsTrue(m.UseWendigoAction(W, CardKind.WendigoAttack, PlayArgs.At(0)).Ok);
            Assert.IsTrue(m.PlayCard(W, m.GiveCard(W, CardKind.FightOrFlight).Uid, PlayArgs.At(1)).Ok);
            Assert.AreEqual(8, m.Players[0].Hp, "survivor fled");
            Assert.AreEqual(7, m.Players[1].Hp, "Wendigo's fight hits");
        }

        [Test] public void Pillage_StealsChosenResource_AntiTheftBlocks()
        {
            _m.SetResources(1, 2, 2);
            Play(0, CardKind.Pillage, PlayArgs.Steal(1, Resource.Wood));
            Assert.AreEqual(1, _m.Players[1].Wood);
            Assert.AreEqual(1, _m.Players[0].Wood);
            EndTurns(1);
            Play(1, CardKind.AntiTheft, PlayArgs.None);
            EndTurns(1);
            Play(2, CardKind.Pillage, PlayArgs.Steal(1, Resource.Food));
            Assert.AreEqual(2, _m.Players[1].Food);
            Assert.AreEqual(0, _m.Players[1].FaceDown.Count, "anti-theft destroyed");
        }

        [Test] public void Offering_FillsRitual_SurvivorsWin()
        {
            _m.SetResources(0, 6, 6);
            Play(0, CardKind.Offering, PlayArgs.Res(6, 6));
            Assert.AreEqual(Stage.Over, _m.Stage);
            Assert.AreEqual(Winner.Survivors, _m.Winner);
            Assert.AreEqual(EndReason.RitualCompleted, _m.EndReason);
        }

        [Test] public void Decoy_NeedsExactlyTwo_RevealedOnCompletion()
        {
            EndTurns(3);
            _m.SetResources(W, 1, 2);
            Assert.IsFalse(_m.UseWendigoAction(W, CardKind.Decoy, PlayArgs.Res(1, 1)).Ok);
            _m.SetResources(W, 1, 1);
            Assert.IsTrue(_m.UseWendigoAction(W, CardKind.Decoy, PlayArgs.Res(1, 1)).Ok);
            Assert.AreEqual(1, _m.RitualFakeFood);
            ToNight(); ToDay();
            if (_m.Stage == Stage.Vote) Assert.Fail("no vote expected");
            int s = _m.CurrentSeat;
            _m.SetResources(s, 6, 6);
            Play(s, CardKind.Offering, PlayArgs.Res(6, 6));
            Assert.AreNotEqual(Stage.Over, _m.Stage, "decoy revealed, ritual not complete");
            Assert.AreEqual(5, _m.RitualFoodShown);
            Assert.AreEqual(0, _m.RitualFakeFood);
        }

        [Test] public void Decoy_ByDay_OthersSeeAnOffering()
        {
            // GDD p.12/18: a decoy played by day must look like an offering, or it exposes the Wendigo.
            EndTurns(3);
            _m.SetResources(W, 1, 1);
            _m.DrainEvents();
            Assert.IsTrue(_m.UseWendigoAction(W, CardKind.Decoy, PlayArgs.Res(1, 1)).Ok);
            var events = _m.DrainEvents();
            foreach (int seat in new[] { 0, 1, 2 })
            {
                var seen = events.Where(e => e.IsVisibleTo(seat)).ToList();
                Assert.IsFalse(seen.Any(e => e.Card == CardKind.Decoy || e.Type == EventType.DecoyUsed), $"seat {seat} sees the decoy");
                Assert.IsTrue(seen.Any(e => e.Type == EventType.CardPlayed && e.Card == CardKind.Offering && e.Actor == W));
            }
            Assert.IsTrue(events.Any(e => e.IsVisibleTo(W) && e.Type == EventType.CardPlayed && e.Card == CardKind.Decoy));
        }

        [Test] public void Motivation_FreeAndPlusOneAp()
        {
            Play(0, CardKind.Motivation, PlayArgs.None);
            Assert.AreEqual(3, _m.ActionPoints);
        }

        [Test] public void Silence_BlocksVote()
        {
            Play(0, CardKind.Silence, PlayArgs.At(1));
            Assert.IsTrue(_m.IsSilenced(1));
            Play(0, CardKind.GroupAttack, PlayArgs.None);
            Assert.AreEqual(Stage.Vote, _m.Stage);
            Assert.IsFalse(_m.CastVote(1, 2).Ok);
        }

        [Test] public void GroupAttack_MajorityTakesTwo()
        {
            Play(0, CardKind.GroupAttack, PlayArgs.None);
            Assert.AreEqual(Stage.Vote, _m.Stage);
            _m.CastVote(0, 2); _m.CastVote(1, 2); _m.CastVote(2, 1); _m.CastVote(3, 2);
            Assert.AreEqual(6, _m.Players[2].Hp);
            Assert.AreEqual(Stage.Turn, _m.Stage);
            Assert.AreEqual(0, _m.CurrentSeat, "turn resumes");
        }

        [Test] public void GroupHeal_AtNight_VoteAtDawn()
        {
            _m.SetResources(1, 0, 0);
            ToNight();
            int s = _m.CurrentSeat;
            Play(s, CardKind.GroupHeal, PlayArgs.None);
            Assert.AreEqual(Stage.Turn, _m.Stage);
            ToDay();
            Assert.AreEqual(Stage.Vote, _m.Stage);
            Assert.AreEqual(CardKind.GroupHeal, _m.VoteKind);
        }

        [Test] public void GroupVote_Tie_NoEffect()
        {
            Play(0, CardKind.GroupAttack, PlayArgs.None);
            _m.CastVote(0, 1); _m.CastVote(1, 2); _m.CastVote(2, 1); _m.CastVote(3, 2);
            Assert.IsTrue(_m.Players.All(p => p.Hp == 8));
        }

        [Test] public void Divination_RevealsTwoCardsOfEachOther()
        {
            Play(0, CardKind.Divination, PlayArgs.None);
            var ev = _m.DrainEvents().Where(e => e.Type == EventType.DivinationReveal).ToList();
            Assert.AreEqual(3, ev.Count);
            Assert.IsTrue(ev.All(e => e.Cards.Length == 2 && e.Target != 0 && e.Audience == null));
        }

        [Test] public void Spy_SeesOneFaceDownCard_Privately()
        {
            EndTurns(1);
            Play(1, CardKind.Trap, PlayArgs.None);
            EndTurns(1);
            Play(2, CardKind.Spy, PlayArgs.At(1));
            var e = _m.DrainEvents().Single(x => x.Type == EventType.SpyReveal);
            Assert.AreEqual(CardKind.Trap, e.Card);
            CollectionAssert.AreEqual(new[] { 2 }, e.Audience);
        }

        [Test] public void DarkTrick_Wendigo_SabotagesHarvest_AntiSabotageClears()
        {
            EndTurns(3);
            Play(W, CardKind.DarkTrick, PlayArgs.Of(Resource.Wood));
            ToNight();
            int s = _m.CurrentSeat;
            Play(s, CardKind.Wood1, PlayArgs.None);
            Assert.AreEqual(0, _m.Players[s].Wood);
            ToDay();
            Assert.IsFalse(_m.IsSabotaged(Resource.Wood), "lasts one night and one day");
        }

        [Test] public void AntiSabotage_Clears()
        {
            EndTurns(3);
            Play(W, CardKind.DarkTrick, PlayArgs.Of(Resource.Food));
            ToNight(); ToDay();
            // still day 2 sabotaged? Expires at PhaseIndex+2 = 2, which is day 2 -> already over. Play again then clear.
            while (_m.CurrentSeat != W) EndTurns(1);
            Play(W, CardKind.DarkTrick, PlayArgs.Of(Resource.Food));
            Assert.IsTrue(_m.IsSabotaged(Resource.Food));
            EndTurns(1);
            Play(_m.CurrentSeat, CardKind.AntiSabotage, PlayArgs.Of(Resource.Food));
            Assert.IsFalse(_m.IsSabotaged(Resource.Food));
        }

        [Test] public void DarkTrick_Survivor_SeesLastNightActions()
        {
            ToNight();
            while (_m.CurrentSeat != W) EndTurns(1);
            _m.UseWendigoAction(W, CardKind.WendigoAttack, PlayArgs.At(0));
            ToDay();
            while (_m.Players[_m.CurrentSeat].Role == Role.Wendigo) EndTurns(1);
            int s = _m.CurrentSeat;
            Play(s, CardKind.DarkTrick, PlayArgs.At(W));
            var e = _m.DrainEvents().Single(x => x.Type == EventType.NightActionsReveal);
            CollectionAssert.Contains(e.Cards, CardKind.WendigoAttack);
            CollectionAssert.AreEqual(new[] { s }, e.Audience);
        }

        [Test] public void TrapDestruction_RemovesAllTraps()
        {
            Play(0, CardKind.Trap, PlayArgs.None);
            EndTurns(1);
            Play(1, CardKind.Trap, PlayArgs.None);
            Play(1, CardKind.TrapDestruction, PlayArgs.None);
            Assert.AreEqual(0, _m.Players[0].FaceDown.Count + _m.Players[1].FaceDown.Count);
        }

        [Test] public void DoubleRation_PlusOnePerHarvest_ExpiresAfterTwoTurns()
        {
            Play(0, CardKind.DoubleRation, PlayArgs.None);
            Play(0, CardKind.Food1, PlayArgs.None);
            Assert.AreEqual(2, _m.Players[0].Food);
            ToNight(); ToDay();
            Assert.AreEqual(0, _m.Players[0].FaceDown.Count);
        }

        [Test] public void WendigoKilled_SurvivorsWin()
        {
            for (int i = 0; i < 4 && _m.Stage != Stage.Over; i++)
            {
                if (_m.ActionPoints == 0) EndTurns(1);
                Play(_m.CurrentSeat, CardKind.GroupAttack, PlayArgs.None);
                foreach (var s in new[] { 0, 1, 2, 3 }) _m.CastVote(s, W);
            }
            Assert.AreEqual(Winner.Survivors, _m.Winner);
            Assert.AreEqual(EndReason.WendigoKilled, _m.EndReason);
        }

        [Test] public void SixDaysAndNights_WendigoWins()
        {
            for (int i = 0; i < 200 && _m.Stage != Stage.Over; i++)
            {
                foreach (var p in _m.Players) if (p.IsAlive) { p.Food = 5; }
                EndTurns(1);
            }
            Assert.AreEqual(Winner.Wendigo, _m.Winner);
            Assert.AreEqual(EndReason.TimeOut, _m.EndReason);
            Assert.AreEqual(7, _m.Day);
        }

        [Test] public void AllSurvivorsDead_WendigoWins()
        {
            foreach (var s in new[] { 0, 1, 2 }) _m.Forfeit(s);
            Assert.AreEqual(Winner.Wendigo, _m.Winner);
        }
    }
}
