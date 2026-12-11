#!/usr/bin/env bash
# Creates the GeoAssets backlog on GitHub from scripts/github/backlog/ (generated from the approved plan v2.0).
# Labels, release milestones (v0.1…v1.0), 12 FEAT issues and 34 T issues; each task links its feature,
# and each feature's task list links the task issues. Safe to re-run: existing items are skipped.
# Requirements: GitHub CLI (`winget install GitHub.cli`), then `gh auth login`. Run from the repo root in Git Bash:
#   bash scripts/github/create-backlog.sh            (or with DRY_RUN=1 to only print what it would do)
set -euo pipefail
REPO="${REPO:-osamaalaa197/AI-Assisted-Software-Development}"
DIR="$(cd "$(dirname "$0")" && pwd)/backlog"
run(){ if [ "${DRY_RUN:-0}" = 1 ]; then echo "DRY: $*" >&2; echo "https://github.com/$REPO/issues/0"; else "$@"; fi; }

echo "== Labels"
while IFS='|' read -r name color desc; do
  run gh label create "$name" -R "$REPO" --color "$color" --description "$desc" --force >/dev/null
done <<'L'
feature|0E8A16|Feature FEAT-nn: deliverable unit of approved requirements
task|1D76DB|Task T-nn: <= 4 h, design first, closes test cases
bug|D73A4A|Bug BUG-nn: linked to FEAT and TC
severity:critical|B60205|Blocks core use, security hole or data loss
severity:major|D93F0B|Wrong behaviour without workaround
severity:minor|FBCA04|Workaround exists or limited impact
change-request|5319E7|CR-nn: proposal outside approved scope (needs BO decision)
slice:S0|C5DEF5|Foundation
slice:S1|C5DEF5|Auth
slice:S2|C5DEF5|Categories
slice:S3|C5DEF5|Users
slice:S4|C5DEF5|Registration and location
slice:S5|C5DEF5|Proximity
slice:S6|C5DEF5|Details and archive
slice:S7|C5DEF5|Search and filter
slice:S8|C5DEF5|Map
slice:S9|C5DEF5|Dashboard
slice:S10|C5DEF5|Hardening and release
L

echo "== Milestones (releases)"
existing_ms="$( [ "${DRY_RUN:-0}" = 1 ] && echo "" || gh api "repos/$REPO/milestones?state=all&per_page=100" --jq '.[].title')"
while IFS='|' read -r title desc; do
  if grep -qx "$title" <<<"$existing_ms"; then echo "  exists: $title"; continue; fi
  run gh api "repos/$REPO/milestones" -f title="$title" -f description="$desc" >/dev/null; echo "  created: $title"
done <<'M'
v0.1|S0-S1: foundation, authentication and sessions (FEAT-01, FEAT-12)
v0.2|S2-S3: categories and users (FEAT-06, FEAT-02)
v0.3|S4-S6: registration, location, proximity, details, archive (FEAT-03, 07, 08, 05, 04)
v0.4|S7-S9: search, map, dashboard (FEAT-10, 09, 11)
v1.0|S10: security, performance, backup, full E2E, release
M

find_issue(){ # exact title prefix "ID:" -> number or empty
  [ "${DRY_RUN:-0}" = 1 ] && { echo ""; return; }
  gh issue list -R "$REPO" --state all --search "\"$1:\" in:title" --limit 20 --json number,title \
    --jq ".[] | select(.title | startswith(\"$1:\")) | .number" | head -n1
}
declare -A NUM
create(){ # kind id title milestone file slice parents
  local kind="$1" id="$2" title="$3" ms="$4" file="$5" slice="$6" parents="$7" n body tmp
  n="$(find_issue "$id")"
  if [ -n "$n" ]; then echo "  exists: #$n $title"; NUM[$id]=$n; return; fi
  tmp="$(mktemp)"; body="$(cat "$DIR/$file")"
  if [ "$kind" = task ]; then
    local refs=""; for p in $parents; do refs="$refs #${NUM[$p]:-?}"; done
    if [ -n "$refs" ]; then body="${body//\{PARENTS\}/(${refs# })}"; else body="${body// \{PARENTS\}/}"; fi
  fi
  printf '%s\n' "$body" > "$tmp"
  local labels="$kind"; [ -n "$slice" ] && labels="$labels,slice:$slice"
  local url; url="$(run gh issue create -R "$REPO" --title "$title" --body-file "$tmp" --label "$labels" --milestone "$ms")"
  rm -f "$tmp"; NUM[$id]="${url##*/}"; echo "  created: #${NUM[$id]} $title"
}

echo "== Feature issues"
while IFS=$'\t' read -r kind id title ms file slice parents; do [ "$kind" = feature ] && create "$kind" "$id" "$title" "$ms" "$file" "" ""; done < "$DIR/index.tsv"
echo "== Task issues"
while IFS=$'\t' read -r kind id title ms file slice parents; do [ "$kind" = task ] && create "$kind" "$id" "$title" "$ms" "$file" "$slice" "$parents"; done < "$DIR/index.tsv"

echo "== Link task issues inside each feature's task list"
while IFS=$'\t' read -r kind id title ms file slice parents; do
  [ "$kind" = feature ] || continue
  tmp="$(mktemp)"; cp "$DIR/$file" "$tmp"
  for t in $(grep -o 'T-[0-9][0-9]' "$DIR/$file" | sort -u); do
    [ -n "${NUM[$t]:-}" ] && sed -i "s/^- \[ \] $t: \(.*\) (search: .*)$/- [ ] #${NUM[$t]} $t: \1/" "$tmp"
  done
  run gh issue edit "${NUM[$id]}" -R "$REPO" --body-file "$tmp" >/dev/null; rm -f "$tmp"
done < "$DIR/index.tsv"

echo "== Writing scripts/github/issue-map.tsv (ID -> issue number) for the traceability matrix"
: > "$(dirname "$DIR")/issue-map.tsv"
for k in $(printf '%s\n' "${!NUM[@]}" | sort); do printf '%s\t%s\n' "$k" "${NUM[$k]}" >> "$(dirname "$DIR")/issue-map.tsv"; done
echo "Done: $(wc -l < "$(dirname "$DIR")/issue-map.tsv") issues mapped. Commit scripts/github/issue-map.tsv."
