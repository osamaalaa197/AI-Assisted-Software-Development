#!/usr/bin/env bash
# Proves the real GitHub work cycle with the changes of D-34–D-36 (plan v5.0) (BO feedback 3 §7):
#   board → task issue → branch → PR → CI → merge → issue closed by the PR
#   → CI on main finds the issues out of date → BUG issue → fix → re-test (CI re-run) → BUG closed with evidence.
# Run from the repository root on the AI Lead's machine, after:
#   git fetch geoassets-d36.bundle main:docs/plan-v5      (the new commits on a branch, main untouched)
#   gh auth refresh -s project                             (once: lets gh manage Projects)
# Every step prints what it did; the URLs it prints are the evidence (copy them into DECISION-LOG D-36 and G3-review.md §6).
set -euo pipefail
REPO="${REPO:-osamaalaa197/AI-Assisted-Software-Development}"
OWNER="${REPO%%/*}"
BRANCH="${BRANCH:-docs/plan-v5}"
TITLE="GeoAssets delivery"
STAGES="Backlog,Design,In progress,In review,Done,Blocked"

step(){ printf '\n== %s\n' "$*"; }
git rev-parse --verify "$BRANCH" >/dev/null || { echo "Branch $BRANCH not found. Run: git fetch geoassets-d36.bundle main:$BRANCH"; exit 1; }

step "1. Project board '$TITLE' with a Stage field ($STAGES)"
PNUM="$(gh project list --owner "@me" --format json --jq ".projects[] | select(.title==\"$TITLE\") | .number" | head -n1)"
if [ -z "$PNUM" ]; then PNUM="$(gh project create --owner "@me" --title "$TITLE" --format json --jq .number)"; echo "  created project #$PNUM"; else echo "  project #$PNUM exists"; fi
gh project link "$PNUM" --owner "@me" --repo "$REPO" >/dev/null 2>&1 || true
if ! gh project field-list "$PNUM" --owner "@me" --format json --jq '.fields[].name' | grep -qx Stage; then
  gh project field-create "$PNUM" --owner "@me" --name Stage --data-type SINGLE_SELECT --single-select-options "$STAGES" >/dev/null
fi
PID="$(gh project view "$PNUM" --owner "@me" --format json --jq .id)"
FID="$(gh project field-list "$PNUM" --owner "@me" --format json --jq '.fields[] | select(.name=="Stage") | .id')"
OPTS="$(gh project field-list "$PNUM" --owner "@me" --format json --jq '.fields[] | select(.name=="Stage") | .options[] | "\(.name)=\(.id)"')"
opt(){ grep "^$1=" <<<"$OPTS" | head -n1 | cut -d= -f2; }   # no jq needed (Git Bash on Windows)
add(){ gh project item-add "$PNUM" --owner "@me" --url "$1" --format json --jq .id; }
stage(){ gh project item-edit --project-id "$PID" --id "$1" --field-id "$FID" --single-select-option-id "$(opt "$2")" >/dev/null; echo "  stage → $2"; }
for url in $(gh issue list -R "$REPO" --state open --limit 200 --json url --jq '.[].url'); do id="$(add "$url" || true)"; if [ -n "$id" ]; then stage "$id" Backlog >/dev/null || true; else echo "  skipped (network): $url"; fi; done
echo "  open issues added in Backlog: https://github.com/users/$OWNER/projects/$PNUM"

step "2. Task issue for this change"
TASK_URL="$(gh issue create -R "$REPO" --label task --title "DOC-01: Engineering plan v5 for G3 (BO feedback 3)" --body "Re-study of the execution method and final G3 pack (D-34–D-36): plan v5.0 (18 tasks built by the AI agent, AI Lead time in minutes), ADR-003 v4.0, ADR-004 v3.0, ADR-007 v2.0, ADR-008 v2.0, ADR-013 v3.0, ADR-014 v2.0, LIFECYCLE v1.1, risk-based reviews, open-findings register.

**Done when:** PR merged with CI green (\`traceability\`), and the backlog on GitHub matches plan v5 (\`backlog-sync\`).")"
TASK="${TASK_URL##*/}"; TASK_ITEM="$(add "$TASK_URL")"; stage "$TASK_ITEM" "In progress"; echo "  $TASK_URL"

step "3. Branch + PR (closes the task issue when merged)"
git push -u origin "$BRANCH"
PR_URL="$(gh pr create -R "$REPO" --base main --head "$BRANCH" --title "docs: engineering plan v5 and final G3 pack (D-34–D-36)" --body "Closes #$TASK

Checks run by CI: methodology, coverage, approval hashes, generated files. Reviewed by the AI Lead (author of the request) against the PR checklist; independent reviews: docs/reviews/ (review-log).")"
PR="${PR_URL##*/}"; stage "$TASK_ITEM" "In review"; echo "  $PR_URL"

step "4. Wait for CI on the PR"
sleep 10; gh pr checks "$PR" -R "$REPO" --watch --fail-fast

step "5. Merge (merge commit keeps the reviewed commits; the branch is deleted)"
gh pr merge "$PR" -R "$REPO" --merge --delete-branch
git switch main >/dev/null 2>&1 && git pull --ff-only >/dev/null
stage "$TASK_ITEM" Done
echo "  issue #$TASK closed by the PR: $(gh issue view "$TASK" -R "$REPO" --json state --jq .state)"

step "6. CI on main: does GitHub still match the plan? (expected: NO — the issues are still plan v3.1)"
HEAD_SHA="$(git rev-parse HEAD)"; RUN=""
for i in $(seq 1 20); do
  RUN="$(gh run list -R "$REPO" --branch main --workflow traceability --limit 5 --json databaseId,headSha --jq ".[] | select(.headSha==\"$HEAD_SHA\") | .databaseId" | head -n1)"
  [ -n "$RUN" ] && break; sleep 6
done
[ -n "$RUN" ] || { echo "  no CI run found for $HEAD_SHA"; exit 1; }
gh run watch "$RUN" -R "$REPO" --exit-status >/dev/null 2>&1 && SYNC=pass || SYNC=fail
RUN_URL="https://github.com/$REPO/actions/runs/$RUN"; echo "  backlog-sync on main: $SYNC ($RUN_URL)"

if [ "$SYNC" = fail ]; then
  step "7. Bug for the failure, linked to the feature, the task and the check that caught it"
  BUG_URL="$(gh issue create -R "$REPO" --label bug --label "severity:minor" --title "BUG-01: GitHub issues do not match implementation plan v5" --body "**Found by:** CI job \`backlog-sync\` on main after #$PR — $RUN_URL
**Feature:** FEAT-00 (platform / project management) · **Task:** DOC-01 #$TASK · **Check:** \`scripts/github/check-backlog-sync.py\`
**Expected:** every task and feature issue matches \`scripts/github/backlog/\`; issues of tasks removed from the plan are closed.
**Actual:** titles, bodies and milestones are still plan v3.1; tasks T-19…T-37 are open.
**Severity:** Minor (no product code). **Fix:** run \`scripts/github/create-backlog.sh\`. **Close only when** the re-run of \`backlog-sync\` passes (LIFECYCLE §2).")"
  BUG="${BUG_URL##*/}"; BUG_ITEM="$(add "$BUG_URL")"; stage "$BUG_ITEM" "In progress"; echo "  $BUG_URL"

  step "8. Fix: update and close issues from the plan"
  PLAN_NOTE="implementation plan v5.0, D-34–D-36" bash scripts/github/create-backlog.sh
  if ! git diff --quiet scripts/github/issue-map.tsv; then
    git add scripts/github/issue-map.tsv
    git commit -q -m "chore(backlog): issue map for plan v5 (fixes #$BUG)"
    git push -q
  fi

  step "9. Re-test: re-run backlog-sync on main"
  # the re-test is a new attempt of the same check, after the fix; the evidence records the commit that run checked out
  gh run rerun "$RUN" -R "$REPO" >/dev/null; sleep 10; RUN2="$RUN"
  gh run watch "$RUN2" -R "$REPO" --exit-status >/dev/null && RES=pass || RES=fail
  RUN2_URL="https://github.com/$REPO/actions/runs/$RUN2"; echo "  re-test: $RES ($RUN2_URL)"
  if [ "$RES" = pass ]; then
    mkdir -p docs/05-qa/results
    printf '%s\tBUG-01 #%s\tre-test\tPass\t%s\t%s\n' "$(date +%F)" "$BUG" "$(gh run view "$RUN2" -R "$REPO" --json headSha --jq '.headSha[0:7]')" "$RUN2_URL" >> docs/05-qa/results/bug-retests.tsv
    git add docs/05-qa/results/bug-retests.tsv && git commit -q -m "test: BUG-01 re-test passed (#$BUG)" && git push -q
    gh issue close "$BUG" -R "$REPO" --comment "Verified: original check re-run passed — $RUN2_URL. Regression: the same run's \`traceability\` job (coverage, generated files, approval hashes) passed." >/dev/null
    stage "$BUG_ITEM" Done; echo "  BUG-01 #$BUG closed with evidence"
  else
    stage "$BUG_ITEM" Blocked; echo "  re-test failed: BUG-01 stays open (LIFECYCLE §2)"
  fi
fi

step "Evidence to record in DECISION-LOG D-36 and in G3-review.md §6"
echo "  board: https://github.com/users/$OWNER/projects/$PNUM · task: $TASK_URL · PR: $PR_URL · CI: $RUN_URL ${BUG_URL:+· bug: $BUG_URL · re-test: $RUN2_URL}"
