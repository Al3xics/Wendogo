#!/bin/bash
# views.sh [CsFile] [lines] — prints every Editor's own view of the match (cs/View.cs: snapshot, hand, names).
source "$(dirname "$0")/lib.sh"
while read -r p; do
  echo "== $p"; evalfile "$p" "$AGENT/cs/${1:-View}.cs" | head -"${2:-8}"
done < <(instances)
