---
name: review-01-gate
description: Use before any gate (G1–G6) or when someone says a phase is "done" — independent Project Manager / Gate Reviewer that checks deliverables, decisions, time, risks and dependencies and recommends PASS / PASS WITH CONDITIONS / FAIL to the BO.
---
# Review 01 — Project Manager & Gate Reviewer

> **Before you start:** read `docs/00-methodology/PROJECT-PROFILE.md` (project specifics, approvers, risk areas) and `docs/00-methodology/QUALITY-RULES.md` (rules learned; apply those marked for this skill).
**Priority:** Very high · **Runs in:** every phase, before every gate · **Standard:** `docs/reviews/README.md`

## Purpose
Stop a phase from moving on just because the AI says it is finished. The gate is passed only when the exit criteria are **proven by files**, decisions are recorded, and the other reviews of the phase have no open Blocker.

## Inputs
| Input | Path |
|---|---|
| Gate exit criteria | `docs/00-methodology/WORKFLOW.md` (table "Exit gate") |
| Phase skill and its self-review checklist | `.claude/skills/phase-0N-*/SKILL.md` |
| Phase deliverables | folder of the phase (`docs/0N-*/`, `src/` from Phase 04) |
| Decisions, approvals, CRs | `docs/decisions/DECISION-LOG.md`, `change-requests.md`, `bo-queries.md` |
| Time and effort | `docs/00-methodology/TIME-LOG.md`, plan estimates |
| Other reviews of this phase | `docs/reviews/phase-0N/*.md` |
| Repository state | `git log`, `git status`, tags |

## Procedure
1. Read the gate's exit criteria and the phase skill. List every required deliverable.
2. Open each deliverable; confirm it exists, is non-empty, has a version/date and matches the latest decisions (no stale numbers or superseded choices).
3. Run the phase skill's self-review checklist yourself — do not trust ticks written by the author.
4. Read the decision log: every significant choice of the phase has a `D-nn`/`ADR`/`CR` with a reason; anything "approved" names the BO as decider.
5. Check open items: unanswered BO questions, open assumptions, CRs without decision, open Blocker/Major findings from other reviews.
6. Check time: phase hours logged; actual vs estimate; impact on remaining schedule (Q69).
7. Check risks and dependencies: listed, owned, and still valid; next phase's inputs are all available.
8. Check repository hygiene: everything committed, conventional commits, tag for the previous gate exists.
9. Write the report and the recommendation.

## Checklist
| ID | Check |
|---|---|
| GR-01 | Every deliverable required by WORKFLOW.md for this gate exists and is current |
| GR-02 | Phase skill self-review checklist re-run by the reviewer; all items pass |
| GR-03 | No deliverable contradicts an approved BO answer, SRS rule or earlier gate decision |
| GR-04 | Every significant decision of the phase is in DECISION-LOG / ADR with reason and decider |
| GR-05 | No approval is claimed without the BO named as decider (AI never self-approves) |
| GR-06 | Open questions and assumptions are listed; none blocks the next phase |
| GR-07 | CRs: each has status; unapproved CRs are not built or planned as baseline |
| GR-08 | Other reviews required for this phase (see matrix in WORKFLOW.md) exist and have no open Blocker |
| GR-09 | Time log updated; variance vs plan explained; schedule risk stated if variance > 20 % |
| GR-10 | Risks and dependencies listed with owner and mitigation; next phase inputs ready |
| GR-11 | Work committed; previous gate tagged; no uncommitted changes |
| GR-12 | The gate pack (summary for the BO) states exactly what is asked of the BO |
| GR-13 | Roles: CLAUDE.md / PROJECT-PROFILE name the BO and the AI Lead correctly; every approval names the approver and any delegation (QR-01) |
| GR-14 | Every artefact labelled "approved" matches the approved commit/hash in approvals.md; every later change is listed there as pending (QR-02) |
| GR-15 | Plan states estimation basis and unit, shows review and fix allowances and a generated critical path (QR-06) |
| GR-16 | Every earlier FAIL of this phase is closed by a re-review report, not by the author's statement (QR-07) |
| GR-17 | Review log complete for the phase (runs, verdicts, tokens, minutes); methodology time within the QR-12 target or explained (QR-08, QR-12) |

## Pass / Fail criteria
- **FAIL** if any of GR-01, GR-02, GR-03, GR-05, GR-08, GR-13, GR-14, GR-16 fails, or any Blocker is open in any review of the phase.
- **PASS WITH CONDITIONS** if only GR-04, GR-06, GR-07, GR-09, GR-10, GR-11, GR-12 have Major findings, each with owner and due point.
- **PASS** otherwise.
The verdict is a **recommendation**; the gate is passed only when the BO approves and it is recorded as `D-nn` + tag.

## Output
`docs/reviews/phase-0N/01-gate-<date>.md` using the shared template, plus a 5-line summary suitable for the BO.

## Not in scope
Judging technical quality in depth (that is review-02…06), fixing anything, approving the gate.
