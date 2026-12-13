---
name: phase-04-implementation
description: Use when writing code from the approved implementation plan, task by task with tests (Phase 04).
---
# Phase 04 — Implementation

> **Before you start:** read `docs/00-methodology/PROJECT-PROFILE.md` (project specifics, approvers, risk areas) and `docs/00-methodology/QUALITY-RULES.md` (rules learned; apply those marked for this skill).

## Rules
- Work **one task (`T-nn`) at a time**, in plan order, on a short-lived branch `feat/T-nn-<slug>`.
- Read the FR, acceptance criteria, UI spec and API contract before coding. If they conflict, stop and log a question; do not guess.
- Write the test with (or before) the code. Acceptance criteria become test cases.
- Match the data model and API contract exactly; any deviation needs an ADR update.
- Validate all input on the server. Never trust the client.
- No secrets in code; use `.env` with `.env.example`.
- Keep functions small and names from the glossary.
- **UI only from the design system** (`docs/02-product-design/design-system/`, `web/src/shared/ui`): no new colours, sizes or components without a design-system change request — QR-11.
- Name every automated test with its TC id (`TC038_…`) so results reach the report (LIFECYCLE §5).
- Statuses, Definition of Done, bugs and reopening follow `docs/00-methodology/LIFECYCLE.md`.

## Per-task loop
1. Restate the task and its acceptance criteria.
2. Implement + tests.
3. Run lint and the test suite.
4. Self-check, then the review due at this point per WORKFLOW "Independent reviews — lean set" (a sampled review-07 if this PR is picked); log the run in `docs/reviews/review-log.md`.
5. Commit `feat(<area>): <summary> (T-nn, FR-nn)`; merge via PR.
6. Move the issue to Done on the Project board; log hours with the task id in TIME-LOG.md (the plan is not edited by hand).

## Definition of Done
- [ ] Every TC listed for the task **passes** in CI (failed or not run = not done, QR-14); axe accessibility check clean in the E2E
- [ ] Screens converted from the approved prototype screen named in the issue (ADR-014 v2.0); a new component inside the design system needs no separate approval, a substantial change does (design-system README §5)
- [ ] Acceptance criteria covered by passing tests
- [ ] Lint clean, no TODOs left without an issue
- [ ] README/run guide updated if setup changed
- [ ] Traceability: commit/PR references T-nn and FR-nn

## Gate G4
All tasks done, full test suite green.

## Independent reviews before the gate
Before presenting the gate, run the reviewer skills marked for this phase in `docs/00-methodology/WORKFLOW.md` (section "Independent reviews"), in a fresh context, and attach their reports from `docs/reviews/`. The gate is not presented while a required review is missing or has an open Blocker. `review-01-gate` runs last.
