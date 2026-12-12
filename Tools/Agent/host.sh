#!/bin/bash
# host.sh "<command>" — runs cs/Host.cs on the host (main Editor), which holds the only Match.
#   state                    one-line state: Stage CurrentSeat Phase Day WendigoSeat [voters] [alive] Winner EndReason hp ritual
#   detail                   every player's role, HP, resources, hand and face-down cards
#   inject <seat> <CardKind> put that card in the seat's hand (replaces a non-resource card)
#   setres <seat> <food> <wood>   set a player's resources
#   slow <seconds>           set the turn and vote timers
source "$(dirname "$0")/lib.sh"
fill "$AGENT/cs/Host.cs" "$GEN/host.cs" HOSTCMD "$1"
evalfile "$ROOT" "$GEN/host.cs" | head -3
