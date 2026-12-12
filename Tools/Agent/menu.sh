#!/bin/bash
# menu.sh <instance 0-3> "<command>" — drives the lobby (Menu_Refonte) like a player, on one Editor.
#   host <Name> <SessionName> | join <Name> <CODE> | ready | start | state
# Instance 0 = main Editor, 1-3 = MPPM clones (Player 2-4). The real lobby needs Unity Services + Relay.
source "$(dirname "$0")/lib.sh"
fill "$AGENT/cs/Menu.cs" "$GEN/menu$1.cs" "\"CMD\"" "\"$2\""
evalfile "$(instance "$1")" "$GEN/menu$1.cs" | head -3
