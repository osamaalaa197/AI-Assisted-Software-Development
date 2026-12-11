---
name: review-02-traceability
description: Use at every GeoAssets gate and after any change to requirements, features, tasks, tests, bugs or releases — audits the chain BRD → BR/FR/NFR → FEAT → SCR/ADR → T → TC → result → BUG → release and recomputes every count.
---
# Review 02 — Requirements Traceability Auditor
**Priority:** Very high · **Runs in:** every phase · **Standard:** `docs/reviews/README.md`

## Purpose
Find requirements with no design, task or test; features, tasks or tests with no requirement behind them; and numbers in documents that do not add up.

## Inputs
`docs/01-business-analysis/source/BRD.md`, `SRS.md`, `features.md`, `user-stories.md`, `docs/decisions/bo-queries.md`, `docs/02-product-design/screen-fr-matrix.md`, `docs/03-engineering/adr/*`, `implementation-plan.md`, `docs/05-qa/test-cases.md`, `traceability-matrix.md`, defect log / GitHub issues (`bug`), `docs/06-release/RELEASE-NOTES.md`, `docs/00-methodology/TRACEABILITY.md` (ID scheme).

## Procedure
1. Extract every ID from every file **by script or grep** (not by reading): BR, FR, NFR, US, FEAT, SCR, ADR, T, TC, BUG, release.
2. Build forward and backward links from the tables that define them.
3. Run the checks below; list each orphan and gap with file and line.
4. Recompute every count, total and "x/y covered" statement in the documents and compare.
5. Check that the matrix columns that should be filled for the current phase are filled.
6. Report.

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

## Pass / Fail criteria
- **FAIL** if any Must FR lacks the link required for the current phase (TR-03…TR-12 as applicable), any item is invented without source (TR-02), or any count is wrong in a BO-facing document (TR-14).
- **PASS WITH CONDITIONS** if gaps are limited to Should/Could items or internal documents, each with an action.
- **PASS** if all applicable checks pass.

## Output
`docs/reviews/phase-0N/02-traceability-<date>.md`, including a table of orphans/gaps and a "recomputed figures" section (expected vs found).

## Not in scope
Judging whether a requirement is good (BA work) or whether a test is well designed (QA work) — only whether links exist and numbers are true.
