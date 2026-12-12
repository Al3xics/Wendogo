#!/bin/bash
# act.sh <seat> "<command>[|<command>...]" — plays as that seat through its real UI (cs/Act.cs), on the Editor
# that holds the seat (see mapseats.sh). Commands: see the header of cs/Act.cs (play, discard, draw, end, vote,
# attack, decoy, auto, refill, cancel, popup).
source "$(dirname "$0")/lib.sh"
p=$(seatpath "$1") || exit 1
fill "$AGENT/cs/Act.cs" "$GEN/act$1.cs" "\"CMD\"" "\"$2\""
evalfile "$p" "$GEN/act$1.cs" 120 | tr "\n" " " | cut -c1-400; echo
