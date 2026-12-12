#!/bin/bash
# gv.sh <W> <H> [instance 0-3] — sets an Editor's Game view to a fixed WxH (clones open with a tiny one).
source "$(dirname "$0")/lib.sh"
sed "s/__W__/$1/; s/__H__/$2/" "$AGENT/cs/GameViewSize.tpl" > "$GEN/gvsize.cs"
evalfile "$(instance "${3:-0}")" "$GEN/gvsize.cs" | head -1
