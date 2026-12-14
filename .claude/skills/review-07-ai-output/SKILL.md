---
name: review-07-ai-output
description: Use on BO-facing gate packs (G3, G6) as set in WORKFLOW.md ("Independent reviews — risk-based set") — to check AI-produced output independently against acceptance criteria, test cases and evidence.
---
# Review 07 — AI Output Independent Reviewer

> **Before you start:** read `docs/00-methodology/PROJECT-PROFILE.md` (project specifics, approvers, risk areas) and `docs/00-methodology/QUALITY-RULES.md` (rules learned; apply those marked for this skill).
**Priority:** Very high · **Runs in:** BO-facing gate packs only (G3, G6) — WORKFLOW v1.5 risk-based set; ordinary PRs are covered by CI and the AI Lead's review (D-36) · **Standard:** `docs/reviews/README.md`
*(Added v1.0 after the participant's external review: "how do you make sure the AI did not review its own work and call it excellent?")*

## Purpose
The gate reviewers look at a whole phase. This reviewer looks at **one AI-produced output at a time**, before it is accepted, so mistakes are caught when they are small.

## Inputs
The output under review (PR diff or document), its task issue (`T-nn`: FR, TC list) and the task's section in `docs/03-engineering/task-specs.md` or document purpose, the acceptance criteria / test cases it must satisfy, CI results, and the sources it claims to rely on (SRS lines, BO answers, ADRs, external links).

## Procedure
1. **Fresh context**: read the issue and the output; do not read the conversation that produced it.
2. Restate in one sentence what the output must achieve (from the issue/acceptance criteria). If you cannot, FAIL with "unclear acceptance".
3. Check every claim in the output against a source: requirement IDs exist and say what is claimed; BO answers quoted correctly; numbers recomputed; external facts (versions, licences, dates) checked against an official source.
4. For code: confirm the listed TCs exist as automated tests, run in CI and pass; confirm the code follows the fixed decisions of the task spec and the folders of ADR-003; look for scope creep (features not in the task).
5. Report; the author fixes; re-review is a new pass.

## Checklist
| ID | Check |
|---|---|
| AI-01 | Output matches its task/document purpose and acceptance criteria — nothing missing |
| AI-02 | No invented scope: every behaviour traces to an FR/NFR/BO answer/approved CR (no "nice extras") |
| AI-03 | Every requirement ID, decision ID, test ID and file reference cited actually exists and says what is claimed |
| AI-04 | Every number (counts, totals, estimates, coverage, sizes) is recomputed and correct |
| AI-05 | External facts (versions, support dates, licences, product limits) are verified against an official source with date checked |
| AI-06 | Code: the TCs listed for the task exist as automated tests, run in CI and pass; no test weakened or skipped to go green |
| AI-07 | Code: respects the architecture (ADR-003 folders, ADR-013 ports) and the fixed decisions of the task spec (task-specs.md); no decision invented where the spec is silent |
| AI-08 | Code: no secrets, debug leftovers, commented-out code or unused dependencies; new dependency has an ADR/justification and acceptable licence (Q71) |
| AI-09 | Text: no overclaiming ("fully secure", "100 % tested") without evidence; limitations stated |
| AI-10 | Traceability updated (matrix row, issue links) in the same change |

## Pass / Fail criteria
- **FAIL** if AI-01, AI-02, AI-03, AI-04 or AI-06 fails — the output is not accepted.
- **PASS WITH CONDITIONS** if only AI-05, AI-07…AI-10 have Minor/Major findings that are fixed in the same PR before merge.
- **PASS** otherwise. Only a PASS output may be merged or marked done.

## Output
For PRs: a review comment on the PR using the shared template (verdict + checklist + findings), linked from the task issue. For documents: `docs/reviews/phase-0N/07-ai-output-<doc>-<date>.md`.

## Not in scope
Phase-level gate decisions (review-01) and specialised GIS/security/UX depth (review-03…05) — this reviewer escalates to them when it sees risk in their area.
