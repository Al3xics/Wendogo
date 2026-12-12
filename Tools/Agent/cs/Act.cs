using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Wendogo;
using Wendogo.Rules;
// Drives the local client through its real UI: drops, picker buttons, decks, end-turn button.
var all = "CMD".Split('|', StringSplitOptions.RemoveEmptyEntries);
string[] cmd = null;
var client = GameClient.Instance;
var s = MatchNetwork.Instance.Latest;
var log = new System.Text.StringBuilder();
var flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
void Drop(CardObjectData c, bool trash) => typeof(GameClient).GetMethod("OnCardDropped", flags).Invoke(client, new object[] { c, trash });
CardObjectData Card(string kind) => UnityEngine.Object.FindObjectsByType<CardObjectData>(FindObjectsInactive.Exclude)
    .Where(c => c.Uid != 0 && c.Card != null && c.Card.Kind.ToString() == kind && c.transform.localScale.x > 0.01f).OrderBy(c => c.Uid).FirstOrDefault();
void Target(int seat)
{
    var b = UnityEngine.Object.FindObjectsByType<TargetSelectionUI>(FindObjectsInactive.Exclude).FirstOrDefault(t => t.Seat == seat && t.gameObject.activeInHierarchy);
    if (b == null) { log.Append($" [no target button for {seat}]"); return; }
    b.GetComponent<Button>().onClick.Invoke();
    log.Append($" target={seat}");
}
void Res(int food, int wood)
{
    var r = UnityEngine.Object.FindAnyObjectByType<ResourcesSelectionUI>(FindObjectsInactive.Exclude);
    if (r == null) { log.Append(" [no resource picker]"); return; }
    r.ResetResources();
    for (int i = 0; i < food; i++) r.Increment(true);
    for (int i = 0; i < wood; i++) r.Increment(false);
    r.ValidateResources();
    log.Append($" res={food}f/{wood}w");
}
// Waits like a player: for the host's answer to the last request (a new snapshot) and for input to be free.
async System.Threading.Tasks.Task Settle(object before)
{
    var t0 = Time.realtimeSinceStartup;
    while (Time.realtimeSinceStartup - t0 < 15f)
    {
        var now = MatchNetwork.Instance.Latest;
        var was = before as NetSnapshot;
        // The host's answer, not just its once-a-second timer refresh: hand, AP or stage changed.
        bool fresh = was == null || (!object.ReferenceEquals(now, was) && (now.ActionPoints != was.ActionPoints || now.Stage != was.Stage
            || now.CurrentSeat != was.CurrentSeat || !now.HandUids.SequenceEqual(was.HandUids) || now.Me.Food != was.Me.Food || now.Me.Wood != was.Me.Wood));
        if (fresh && !client.IsBusy && FXEventManager.BlockingCount == 0) break;
        await System.Threading.Tasks.Task.Delay(100);
    }
    s = MatchNetwork.Instance.Latest;
}
async System.Threading.Tasks.Task Until(Func<NetSnapshot, bool> ok)
{
    var t0 = Time.realtimeSinceStartup;
    while (Time.realtimeSinceStartup - t0 < 20f && !ok(MatchNetwork.Instance.Latest)) await System.Threading.Tasks.Task.Delay(100);
}
int i2 = 1;
int Arg() => int.Parse(cmd[i2++]);
foreach (var one in all)
{
cmd = one.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries); i2 = 1; log.Append(" ; ");
// A player acts when their own screen says so, not when the host's does (lag).
if (cmd[0] == "vote") await Until(x => x.Stage == Stage.Vote && !x.HasVoted);
else if (cmd[0] != "cancel" && cmd[0] != "popup") await Until(x => x.Stage == Stage.Turn && x.IsMyTurn);
await Settle(null);
var sent = MatchNetwork.Instance.Latest;
switch (cmd[0])
{
    case "play":
    {
        var c = Card(cmd[i2++]);
        if (c == null) { log.Append("[no card " + cmd[1] + "]"); break; }
        log.Append($"play {c.Card.Kind}#{c.Uid}");
        Drop(c, false);
        while (i2 < cmd.Length)
        {
            var k = cmd[i2++];
            if (k == "t") Target(Arg());
            else if (k == "r") { int f = Arg(); int w = Arg(); Res(f, w); }
        }
        await Settle(sent);
        break;
    }
    case "discard":
    {
        var c = Card(cmd[1]);
        if (c == null) { log.Append("[no card " + cmd[1] + "]"); break; }
        Drop(c, true);
        log.Append($"discard {c.Card.Kind}#{c.Uid}");
        break;
    }
    case "draw":
    {
        typeof(GameClient).GetMethod("OnDeckClicked", flags).Invoke(client, new object[] { cmd[1] == "r" ? 1 : 0 });
        log.Append("draw " + cmd[1]);
        break;
    }
    case "end":
    {
        MatchNetwork.Instance.RequestEndTurn();
        log.Append("end turn");
        break;
    }
    case "vote": Target(Arg()); log.Insert(0, "vote"); break;
    case "attack":
        UnityEngine.Object.FindAnyObjectByType<HandManager>().PlayAttackCard();
        log.Append("attack"); Target(Arg()); await Settle(sent); break;
    case "decoy":
        UnityEngine.Object.FindAnyObjectByType<HandManager>().PlayLeurreCard();
        log.Append("decoy"); { int f = Arg(); int w = Arg(); Res(f, w); } break;
    case "auto":
    {
        // Simple policy: Wendigo attacks at night, harvest first, then offer/decoy, then any other card with a sensible target.
        var me = s.Me; int ap = s.ActionPoints; var rng = new System.Random();
        var living = Enumerable.Range(0, s.Players.Length).Where(i => s.Players[i].Alive && i != s.Seat).ToList();
        int Victim() => living.Where(i => s.Role == Role.Wendigo || i != s.WendigoSeat).OrderBy(i => s.Players[i].Hp).ThenBy(_ => rng.Next()).FirstOrDefault();
        if (s.Role == Role.Wendigo && s.Phase == Phase.Night && !s.WendigoAttackUsed && ap > 0)
        { UnityEngine.Object.FindAnyObjectByType<HandManager>().PlayAttackCard(); log.Append("attack"); Target(Victim()); ap--; await Settle(sent); sent = s; }
        var order = new[] { CardKind.Motivation, CardKind.Food2, CardKind.Wood2, CardKind.Food1, CardKind.Wood1, CardKind.Offering, CardKind.Trap, CardKind.AntiTheft,
            CardKind.DoubleRation, CardKind.BonusWood, CardKind.Brawl, CardKind.BloodBounty, CardKind.Sacrifice, CardKind.Spy, CardKind.Pillage, CardKind.Silence,
            CardKind.DarkTrick, CardKind.AntiSabotage, CardKind.Divination, CardKind.GroupHeal, CardKind.GroupAttack, CardKind.FightOrFlight, CardKind.TrapDestruction };
        int food = me.Food, wood = me.Wood;
        if (cmd.Length > 1) order = new[] { (CardKind)Enum.Parse(typeof(CardKind), cmd[1]) }.Concat(order).ToArray();
        foreach (var k in order)
        {
            if (ap <= 0 && k != CardKind.Motivation) break;
            var c = Card(k.ToString());
            if (c == null) continue;
            if (k == CardKind.Offering && (s.Role == Role.Wendigo || food + wood == 0)) continue;
            log.Append($" play {k}");
            Drop(c, false);
            switch (CardRules.Input(k, s.Role))
            {
                case CardInput.OtherPlayer: case CardInput.AnyPlayer: Target(Victim()); if (k == CardKind.Pillage) Res(rng.Next(2), 0) ; break;
                case CardInput.ResourceType: Res(rng.Next(2) == 0 ? 1 : 0, 0); break;
                case CardInput.Resources: Res(food, wood); food = 0; wood = 0; break;
                case CardInput.TwoResources: Res(1, 1); break;
            }
            if (k == CardKind.Pillage && UnityEngine.Object.FindAnyObjectByType<ResourcesSelectionUI>(FindObjectsInactive.Exclude) != null) Res(0, 1);
            if (k == CardKind.Food1) food++; if (k == CardKind.Food2) food += 2; if (k == CardKind.Wood1) wood++; if (k == CardKind.Wood2) wood += 2;
            if (k != CardKind.Motivation) ap--; else ap++;
            await Settle(sent); sent = s;
            food = s.Me.Food; wood = s.Me.Wood; ap = s.ActionPoints;
            if (s.Stage != Stage.Turn || !s.IsMyTurn) break;
        }
        if (s.Role == Role.Wendigo && ap > 0 && food + wood == 2)
        { UnityEngine.Object.FindAnyObjectByType<HandManager>().PlayLeurreCard(); log.Append(" decoy"); Res(food, wood); ap--; }
        break;
    }
    case "refill":
        for (int d = 0; d < 5; d++) typeof(GameClient).GetMethod("OnDeckClicked", flags).Invoke(client, new object[] { d % 2 });
        log.Append("refill"); break;
    case "cancel":
        typeof(GameClient).GetMethod("CancelPicker", flags).Invoke(client, null); log.Append("cancel"); break;
    case "popup":
        log.Append(GameObject.Find("MainCanvas Game/Pop-up/Text (TMP)")?.GetComponent<TMPro.TMP_Text>()?.text); break;
}
}
return log.ToString();
