#!/bin/bash
# netsim.sh <instance 0-3> "<delayMs> <jitterMs> <loss%>" | off — emulates a bad network on one Editor.
# Add it before the session starts (NGO 3 ignores UnityTransport's debug simulator), on every instance.
source "$(dirname "$0")/lib.sh"
fill "$AGENT/cs/NetSim.tpl" "$GEN/netsim$1.cs" ARGS "$2"
evalfile "$(instance "$1")" "$GEN/netsim$1.cs"
