---
name: review-02-traceability
description: Use at every gate and after any change to requirements, features, tasks, tests, bugs or releases — audits the chain BRD → BR/FR/NFR → FEAT → SCR/ADR → T → TC → result → BUG → release, checks that documents agree with each other (numbers, versions, dates, statuses) and that GitHub issues, PRs, commits and releases really carry the links.
---
# Review 02 — Requirements Traceability, Documentation Consistency & GitHub Traceability Auditor

> **Before you start:** read `docs/00-methodology/PROJECT-PROFILE.md` (project specifics, approvers, risk areas) and `docs/00-methodology/QUALITY-RULES.md` (rules learned; apply those marked for this skill).
*(v1.1: absorbs the proposed "Documentation Consistency Auditor" and "GitHub Traceability Auditor" to avoid three overlapping skills.)*
**Priority:** Very high · **Runs in:** every phase · **Standard:** `docs/reviews/README.md`

## Purpose
Find requirements with no design, task or test; features, tasks or tests with no requirement behind them; numbers, versions and statuses that disagree between documents; and links that exist in Markdown but not in GitHub.

## Inputs
`docs/01-business-analysis/source/BRD.md`, `SRS.md`, `features.md`, `user-stories.md`, `docs/decisions/bo-queries.md`, `docs/02-product-design/screen-fr-matrix.md`, `docs/03-engineering/adr/*`, `implementation-plan.md`, `docs/05-qa/test-cases.md`, `traceability-matrix.md`, defect log / GitHub issues (`bug`), `docs/06-release/RELEASE-NOTES.md`, `docs/00-methodology/TRACEABILITY.md` (ID scheme), `docs/decisions/DECISION-LOG.md`, `approvals.md`, `README.md`, every gate pack; GitHub: issues (`feature`, `task`, `bug`), milestones, PRs, commits, tags and releases (`gh issue list`, `gh pr list`, `git log`).

## Procedure
1. Extract every ID from every file **by script or grep** (not by reading): BR, FR, NFR, US, FEAT, SCR, ADR, T, TC, BUG, release.
2. Build forward and backward links from the tables that define them.
3. Run the checks below; list each orphan and gap with file and line.
4. Recompute every count, total and "x/y covered" statement in the documents and compare.
5. Check that the matrix columns that should be filled for the current phase are filled, **with working links** (file anchors and GitHub URLs), not bare IDs.
6. **Documentation consistency:** list every statement of a count, total, version, date or status (e.g. "34 tasks", "110 h", "v2.0", "Approved", "Pending") across all documents; group by subject; every group must agree, or the older value must be explicitly marked superseded.
7. **GitHub traceability:** for every FEAT and T in the plan, find the GitHub issue; check labels, milestone, parent link, link to the task's section in task-specs.md and TC list; for implemented tasks check PR → issue → commits; for releases check tag → notes → FEAT list.
8. Report.

## Checklist
| ID | Check | From phase |
|---|---|---|
| TR-01 | Every behavioural BRD sentence maps to ≥ 1 BR/FR/NFR | 01 |
| TR-02 | Every FR/NFR cites a source (BRD line, Q, C) — none invented | 01 |
| TR-03 | Every FR belongs to exactly one FEAT; every FEAT traces to ≥ 1 BR | 01 |
| TR-04 | Every US references FRs; every Must FR is in ≥ 1 US or NFR test | 01 |
| TR-05 | Every FEAT has ≥ 1 screen; every screen traces to a FEAT | 02 |
| TR-06 | Every FR has ≥ 1 task; every task names ≥ 1 FR/NFR/ADR | 03 |
| TR-07 | Every US acceptance criterion and every NFR has ≥ 1 TC; every TC traces to a US/NFR/ADR | 03 |
| TR-08 | Every TC is closed by ≥ 1 task | 03 |
| TR-09 | Every implemented task links to commits/PR; no code commit without a task id | 04 |
| TR-10 | Every TC has an execution result; failed TC → BUG | 05 |
| TR-11 | Every BUG links to FEAT + TC + fix task; closed bugs have a regression test | 05 |
| TR-12 | Every release lists the FEATs and closed BUGs it ships; every Must FEAT is in a release | 06 |
| TR-13 | IDs are unique and consistent across files (same FR text/number everywhere; no deleted IDs still referenced) | all |
| TR-14 | All counts, totals and coverage statements recompute exactly | all |
| TR-15 | CR items are traced separately and never counted as approved scope until a BO decision exists | all |
| DC-01 | Every count/total/estimate stated in more than one document has one current value; older values are marked "superseded" with the decision that replaced them | all |
| DC-02 | Every plan/spec document shows version, date and status; status matches DECISION-LOG and approvals.md | all |
| DC-03 | Every gate decision in DECISION-LOG has an approval record (what, version/commit/hash, who, how, evidence level) | all |
| DC-04 | Historical documents with outdated IDs/numbers carry a banner pointing to the current source | all |
| GH-01 | Every FEAT and T in the plan has exactly one GitHub issue with the right label and milestone | 03 |
| GH-02 | Every task issue links its parent FEAT issue and lists its FR, TC and a link to its technical spec in task-specs.md (written before G3) | 03 |
| GH-03 | The traceability matrix links to the GitHub issues (URLs), not only IDs | 03 |
| GH-04 | Every merged PR closes a task issue; its commits reference the task id; CI ran on it | 04 |
| GH-05 | Every bug issue links FEAT + TC; every closed bug links its fix PR and regression test | 05 |
| GH-06 | Every release: tag + GitHub Release + milestone closed; notes list FEATs and bugs | 06 |

## Pass / Fail criteria
- **FAIL** if any Must FR lacks the link required for the current phase (TR-03…TR-12 as applicable), any item is invented without source (TR-02), any count is wrong or contradictory in a BO-facing document (TR-14, DC-01), a gate decision has no approval record (DC-03), or GitHub artefacts required for the phase are missing (GH-01…GH-06 as applicable).
- **PASS WITH CONDITIONS** if gaps are limited to Should/Could items or internal documents, each with an action.
- **PASS** if all applicable checks pass.

## Output
`docs/reviews/phase-0N/02-traceability-<date>.md`, including a table of orphans/gaps and a "recomputed figures" section (expected vs found).

## Not in scope
Judging whether a requirement is good (BA work) or whether a test is well designed (QA work) — only whether links exist and numbers are true.
