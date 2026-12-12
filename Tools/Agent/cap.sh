#!/bin/bash
# cap.sh <W> <H> <name> — sets the main Game view to WxH and saves a half-size capture to Builds/Captures/<name>.png.
# Check UI changes at 1080 1920, 1080 2340 (tall phone) and 1536 2048 (tablet).
source "$(dirname "$0")/lib.sh"
"$AGENT/gv.sh" "$1" "$2" >/dev/null; sleep 3
mkdir -p "$ROOT/Builds/Captures"
ucli "$ROOT" capture game_view --width $(( $1 / 2 )) --height $(( $2 / 2 )) --output-path "$(cd "$ROOT/Builds/Captures" && pwd -W)/${3:?}.png" 2>&1 | grep -o "savedPath.*" | head -1
