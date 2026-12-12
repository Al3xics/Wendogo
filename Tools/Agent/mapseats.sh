#!/bin/bash
# mapseats.sh — after a match starts, asks each Editor which seat it plays and writes the seat -> Editor table.
source "$(dirname "$0")/lib.sh"
declare -A M
while read -r inst; do
  seat=$(evalfile "$inst" "$AGENT/cs/View.cs" | grep -o "^seat [0-9]" | head -1 | cut -d' ' -f2)
  [ -n "$seat" ] && M[$seat]=$inst
done < <(instances)
printf "%s\n" "${M[0]}" "${M[1]}" "${M[2]}" "${M[3]}" > "$GEN/seats"
cat -n "$GEN/seats"
