#!/bin/bash
# autoconnect.sh on|off — sets AutoSessionBootstrapper.autoConnect in the open game scene (Game Martin UI) and saves it.
# "on" lets the 4Players scenario skip the lobby (direct 127.0.0.1:7777). Commit the scene only with "off".
source "$(dirname "$0")/lib.sh"
fill "$AGENT/cs/AutoConnect.tpl" "$GEN/autoconnect.cs" VALUE "$([ "$1" = on ] && echo true || echo false)"
evalfile "$ROOT" "$GEN/autoconnect.cs"
