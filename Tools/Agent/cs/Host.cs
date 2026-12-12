using System;
using System.Linq;
using Wendogo;
using Wendogo.Rules;
// HOSTCMD: "state" or "inject <seat> <Kind>"
var m = MatchNetwork.Instance?.ServerMatch;
if (m == null) return "nomatch";
var c = "HOSTCMD".Split(' ');
if (c[0] == "inject")
{
    int seat = int.Parse(c[1]);
    var kind = (CardKind)Enum.Parse(typeof(CardKind), c[2]);
    var p = m.Player(seat);
    if (p.Hand.Any(h => h.Kind == kind)) return "has";
    int idx = p.Hand.FindIndex(h => !CardRules.IsResourceCard(h.Kind));
    m.ReplaceHandCard(seat, idx < 0 ? 0 : idx, kind);
    return "injected";
}
if (c[0] == "slow") { m.Config.TurnSeconds = float.Parse(c[1]); m.Config.VoteSeconds = float.Parse(c[1]); return "timers " + c[1]; }
if (c[0] == "setres") { m.SetResources(int.Parse(c[1]), int.Parse(c[2]), int.Parse(c[3])); return "ok"; }
if (c[0] == "detail")
{
    var sb = new System.Text.StringBuilder();
    foreach (var p in m.Players)
        sb.Append($"s{p.Seat}{(p.Role == Role.Wendigo ? "W" : "")} hp{p.Hp} f{p.Food} w{p.Wood}{(p.Dead ? " DEAD" : "")}{(m.IsSilenced(p.Seat) ? " SIL" : "")} fd[{string.Join(",", p.FaceDown.Select(x => x.Kind))}] hand[{string.Join(",", p.Hand.Select(x => x.Kind))}] | ");
    sb.Append($"sab f{m.IsSabotaged(Resource.Food)} w{m.IsSabotaged(Resource.Wood)} AP{m.ActionPoints} ritual {m.RitualRealFood}+{m.RitualFakeFood}/{m.RitualRealWood}+{m.RitualFakeWood}");
    return sb.ToString();
}
var voters = m.Stage == Stage.Vote ? string.Join(",", m.EligibleVoters.Where(v => !m.HasVoted(v))) : "";
var alive = string.Join(",", m.Players.Where(p => p.IsAlive).Select(p => p.Seat));
return $"{m.Stage} {m.CurrentSeat} {m.Phase} {m.Day} {m.WendigoSeat} [{voters}] [{alive}] {m.Winner} {m.EndReason} hp={string.Join("/", m.Players.Select(p => p.Hp))} ritual={m.RitualRealFood}+{m.RitualFakeFood}f/{m.RitualRealWood}+{m.RitualFakeWood}w";
