#!/usr/bin/env bash
# Creates the GitHub Project board used for status (LIFECYCLE.md §1) and adds every backlog issue to it.
# Needs: gh CLI logged in with the "project" scope:  gh auth refresh -s project
# Usage: bash scripts/github/setup-project.sh            (DRY_RUN=1 to print only)
set -euo pipefail
OWNER="${OWNER:-osamaalaa197}"; REPO="${REPO:-$OWNER/AI-Assisted-Software-Development}"; TITLE="GeoAssets delivery"
run(){ if [ "${DRY_RUN:-0}" = 1 ]; then echo "DRY: $*" >&2; echo "{}"; else "$@"; fi; }
num="$(gh project list --owner "$OWNER" --format json --jq ".projects[] | select(.title==\"$TITLE\") | .number" 2>/dev/null || true)"
if [ -z "$num" ]; then
  num="$(run gh project create --owner "$OWNER" --title "$TITLE" --format json --jq .number)"; echo "created project #$num"
fi
# Status values for tasks/features/bugs (one field keeps the board simple)
run gh project field-create "$num" --owner "$OWNER" --name "Stage" --data-type SINGLE_SELECT \
  --single-select-options "Backlog,Design,In progress,In review,Blocked,Done,Ready for acceptance,Accepted,Reopened" >/dev/null || echo "field Stage exists"
# Add all open issues of the repository
for url in $(gh issue list -R "$REPO" --state all --limit 500 --json url --jq '.[].url'); do
  run gh project item-add "$num" --owner "$OWNER" --url "$url" >/dev/null && echo "added $url"
done
echo "Project: https://github.com/users/$OWNER/projects/$num  (link it to the repository in its settings)"
