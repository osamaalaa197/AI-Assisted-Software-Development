---
name: phase-05-qa
description: Use when verifying the build against the SRS: test plan, test cases, execution, defects and traceability (Phase 05).
---
# Phase 05 — Testing & Quality Assurance

> **Before you start:** read `docs/00-methodology/PROJECT-PROFILE.md` (project specifics, approvers, risk areas) and `docs/00-methodology/QUALITY-RULES.md` (rules learned; apply those marked for this skill).

## Steps
1. **Test plan**: scope, approach (functional, negative, boundary, geo-specific, security basics, accessibility, RTL if applicable), environment, entry/exit criteria.
2. **Test cases** `TC-nn` derived from every acceptance criterion: preconditions, steps, expected result, FR ref.
   - Geo-specific: invalid coordinates (lat > 90, lng > 180), empty geometry, very large datasets on the map, map interaction.
3. **Execute**: automated suite + manual/E2E runs. Record every result in `docs/05-qa/results/<release>.csv` (CI JUnit via `scripts/trace/test-report.py`; manual rows with date, tester, commit, evidence) — LIFECYCLE §4–5.
4. **Defects** `BUG-nn` (GitHub issue, bug template): severity (Critical/Major/Minor/Trivial), steps to reproduce, expected vs actual, linked TC and FR. Fix → retest → close.
5. **Traceability matrix**: BR → FR → screen → task → test case → result.
6. **Quality report**: coverage, **execution** and pass rate per feature from `test-report.py`, open defects, residual risk. Optional (`OE`) tests reported separately and never block acceptance.

## Deliverables (`docs/05-qa/`)
`test-plan.md`, `test-cases.md`, `execution-report.md`, `defect-log.md`, `traceability-matrix.md`.

## Self-review checklist
- [ ] Every required TC has result **Pass** on the release build — priority never excuses a failure; not run = not passed (QR-14, LIFECYCLE §2).
- [ ] 100% of FRs have ≥1 executed test case.
- [ ] Each acceptance criterion has a positive and a negative test where meaningful.
- [ ] No open Critical/Major defects.
- [ ] Every defect fix has a regression test; a bug is closed only after its original re-test **and** the affected regression pass on the same build (QR-14).

## Gate G5
Exit criteria met; quality report signed off.

## Independent reviews before the gate
Before presenting the gate, run the reviewer skills marked for this phase in `docs/00-methodology/WORKFLOW.md` (section "Independent reviews"), in a fresh context, and attach their reports from `docs/reviews/`. The gate is not presented while a required review is missing or has an open Blocker. `review-01-gate` runs last.
