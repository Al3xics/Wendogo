#!/bin/bash
# record.sh start|stop — records the main Editor's Game view (1080x1920, 30 fps, with audio) to Builds/Trailer/takes/TAKE.mp4.
# Needs the Unity Recorder package, which the project does not keep: add it for the session
#   (unity command --project-path . package add --name com.unity.recorder@5.1.8), remove it afterwards.
# Start after entering Play mode (entering Play reloads the domain and would lose the recorder).
# The recorder slows game time when the Editor can't keep 30 fps: gameplay stays smooth, videos/real-time timers don't.
source "$(dirname "$0")/lib.sh"
case "$1" in start) evalfile "$ROOT" "$AGENT/cs/RecordStart.cs" ;; stop) evalfile "$ROOT" "$AGENT/cs/RecordStop.cs" ;; *) echo "start|stop" ;; esac
