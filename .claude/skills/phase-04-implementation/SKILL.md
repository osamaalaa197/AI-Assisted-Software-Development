---
name: phase-04-implementation
description: Use when writing GeoAssets code from the approved implementation plan, task by task with tests (Phase 04).
---
# Phase 04 — Implementation

## Rules
- Work **one task (`T-nn`) at a time**, in plan order, on a short-lived branch `feat/T-nn-<slug>`.
- Read the FR, acceptance criteria, UI spec and API contract before coding. If they conflict, stop and log a question; do not guess.
- Write the test with (or before) the code. Acceptance criteria become test cases.
- Match the data model and API contract exactly; any deviation needs an ADR update.
- Validate all input on the server. Never trust the client.
- No secrets in code; use `.env` with `.env.example`.
- Keep functions small and names from the glossary.

## Per-task loop
1. Restate the task and its acceptance criteria.
2. Implement + tests.
3. Run lint and the test suite.
4. AI code review pass (correctness, security, simplicity); fix findings.
5. Commit `feat(<area>): <summary> (T-nn, FR-nn)`; merge via PR.
6. Tick the task in `implementation-plan.md`.

## Definition of Done
- [ ] Acceptance criteria covered by passing tests
- [ ] Lint clean, no TODOs left without an issue
- [ ] README/run guide updated if setup changed
- [ ] Traceability: commit/PR references T-nn and FR-nn

## Gate G4
All tasks done, full test suite green.

## Independent reviews before the gate
Before presenting the gate, run the reviewer skills marked for this phase in `docs/00-methodology/WORKFLOW.md` (section "Independent reviews"), in a fresh context, and attach their reports from `docs/reviews/`. The gate is not presented while a required review is missing or has an open Blocker. `review-01-gate` runs last.
