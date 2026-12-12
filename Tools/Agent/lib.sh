#!/bin/bash
# Shared by every script here: project root, generated-file folder, Unity CLI wrapper, Editor instances.
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
AGENT="$ROOT/Tools/Agent"
GEN="$AGENT/.gen"            # filled-in copies of the cs/ templates (gitignored)
mkdir -p "$GEN"
winpath() { (cd "$(dirname "$1")" && echo "$(pwd -W)/$(basename "$1")"); }

# ucli <project-path> <args...>: the unity-pipeline CLI against one Editor (main or MPPM clone)
ucli() { local p="$1"; shift; unity command --project-path "$p" --caller plugin --skill unity-pipeline "$@"; }

# Runs a C# file with `script eval` and prints only the result lines.
evalfile() { ucli "$1" script eval --file "$(winpath "$2")" ${3:+--timeout $3} 2>&1 \
  | grep -v "^\s*$\|executeMs\|assemblyName\|compileMs\|diagnostics\|Tip for AI" | sed "s/^result: //"; }

# Fills a template: fill <template> <out> <PLACEHOLDER> <value>
fill() { local v="${4//\\/\\\\}"; v="${v//&/\\&}"; v="${v//#/\\#}"; sed "s#$3#$v#g" "$1" > "$2"; }

# Editor instances: 0 = main Editor (the project root), 1-3 = MPPM clones (Library/VP/mppm*, sorted by name).
instances() { echo "$ROOT"; ls -d "$ROOT"/Library/VP/mppm* 2>/dev/null; }
instance() { instances | sed -n "$(( $1 + 1 ))p"; }

# Seat -> instance table written by mapseats.sh (seats are assigned by the host at match start).
seatpath() { [ -f "$GEN/seats" ] || { echo "run mapseats.sh first" >&2; return 1; }; sed -n "$(( $1 + 1 ))p" "$GEN/seats"; }
