#!/bin/bash
# play-match.sh — bots play a whole match on the 4 Editors through the real UI, for netplay tests and footage.
# Injects a different card kind each turn (KINDS) so every card gets played, the Wendigo plays a decoy on Night 2,
# survivors vote for the lowest other seat, and from Day 4 the survivors complete the ritual (Offering).
# Run it in the foreground in chunks (timeout 540 bash play-match.sh): it resumes from the live state.
source "$(dirname "$0")/lib.sh"
host() { "$AGENT/host.sh" "$1"; }
KINDS=(GroupAttack Pillage Trap Spy BloodBounty Silence DarkTrick FightOrFlight Sacrifice Brawl Offering Divination AntiTheft GroupHeal Motivation DoubleRation BonusWood TrapDestruction DarkTrick AntiSabotage FightOrFlight)
k=0; last=""; turns=0
while [ $turns -lt 120 ]; do
  st=$(host state); echo "$(date +%T) STATE $st"
  set -- $st
  stage=$1; cur=$2; phase=$3; day=$4; wend=$5; voters=${6//[\[\]]/}; alive=${7//[\[\]]/}
  [ "$stage" = "Over" ] && break
  if [ "$stage" = "Vote" ]; then
    IFS=',' read -ra VS <<< "$voters"; IFS=',' read -ra AL <<< "$alive"
    for v in "${VS[@]}"; do
      # survivors vote for the lowest seat that is not them; the Wendigo votes for a survivor
      t=""; for a in "${AL[@]}"; do if [ "$a" != "$v" ] && { [ "$v" != "$wend" ] || [ "$a" != "$wend" ]; }; then t=$a; break; fi; done
      [ -n "$t" ] && echo "  vote $v -> $("$AGENT/act.sh" $v "vote $t")"
    done
    continue
  fi
  if [ "$stage" = "Turn" ] && [ "$cur" != "-1" ]; then
    key="$day$phase$cur"
    if [ "$key" != "$last" ]; then
      last=$key; turns=$((turns+1))
      if [ "$phase" = "Night" ] && [ "$day" = "2" ] && [ "$cur" = "$wend" ] && [ -z "$decoyed" ]; then
        decoyed=1; echo "  setres $cur 1 1: $(host "setres $cur 1 1")"; echo "  decoy: $("$AGENT/act.sh" $cur "decoy 1 1")"
      fi
      if [ "$phase" = "Day" ] && [ "$day" -ge 4 ] && [ "$cur" != "$wend" ]; then
        echo "  setres $cur 3 3: $(host "setres $cur 3 3")"; echo "  inject $cur Offering: $(host "inject $cur Offering")"
        echo "  seat $cur ($phase $day): $("$AGENT/act.sh" $cur "auto Offering")"
        echo "  refill: $("$AGENT/act.sh" $cur "refill")"; continue
      fi
      kind=${KINDS[$k]}
      if [ -n "$kind" ]; then
        # The Wendigo's dark trick and fight are tested on the Wendigo, survivor versions on survivors
        echo "  inject $cur $kind: $(host "inject $cur $kind")"; k=$((k+1))
      fi
      echo "  seat $cur ($phase $day): $("$AGENT/act.sh" $cur "auto $kind")"
      echo "  refill: $("$AGENT/act.sh" $cur "refill")"
    else
      echo "  end: $("$AGENT/act.sh" $cur "refill|end")"
    fi
  fi
done
echo "FINAL $(host state)"
