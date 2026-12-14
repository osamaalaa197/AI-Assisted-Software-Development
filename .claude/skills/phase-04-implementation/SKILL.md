---
name: phase-04-implementation
description: Use when writing code from the approved implementation plan, task by task with tests (Phase 04).
---
# Phase 04 — Implementation

> **Before you start:** read `docs/00-methodology/PROJECT-PROFILE.md` (project specifics, approvers, risk areas) and `docs/00-methodology/QUALITY-RULES.md` (rules learned; apply those marked for this skill).

## Who does what (plan §0b)
You (the AI agent) build each task end to end; the AI Lead directs and reviews and does **not** hand-code. Keep his time small: a clear PR summary, the risky parts pointed out, CI green before asking for review.

## Rules
- Work **one task (`T-nn`) per branch** `feat/T-nn-<slug>`, in plan order; independent tasks may run in parallel agents under the parallel rules of plan §0b (one migration at a time; `Shared/` and OpenAPI changes in their own small PR first; regenerate the API client after each merge).
- Read the FR, acceptance criteria, UI spec and API contract before coding. If they conflict, stop and log a question; do not guess.
- Write the test with (or before) the code. Acceptance criteria become test cases.
- Match the data model and API contract exactly; any deviation needs an ADR update.
- Validate all input on the server. Never trust the client.
- No secrets in code; use `.env` with `.env.example`.
- Keep functions small and names from the glossary.
- **UI only from the design system** (`docs/02-product-design/design-system/`, `web/src/shared/ui`), screens converted from the prototype screen named in the issue. A new component built only from existing tokens and patterns needs **no** separate approval; a new token, a new interaction pattern or a change to an approved screen needs a design-system change request (design-system README §5, QR-11).
- Name every automated test with its TC id (`TC038_…`) so results reach the report (LIFECYCLE §5).
- Statuses, Definition of Done, bugs and reopening follow `docs/00-methodology/LIFECYCLE.md`.

## Per-task loop (plan §0b)
1. **Read the task spec** (`docs/03-engineering/task-specs.md`, linked from the issue — QR-15) and the sources it points to. If a choice that changes behaviour, data, security, cost or the UI is not fixed there, **ask in the issue and wait** — never invent it; the AI Lead adds the answer to the spec (and review-08 runs scoped on that task). Build the parts in order; each ends with its check.
2. **Tests first** from the TCs listed in the issue (named `TCnnn_…`), then rules → endpoint → screen.
3. Run lint, unit, integration (real PostGIS) and the E2E of the slice until green locally and in CI.
4. **Open one PR** (template): summary, TCs now passing, the risky parts for the AI Lead to read (rules, security, queries, migrations), agent minutes and tokens used.
5. The AI Lead reads it and tries the feature once. Fix whatever he sends back in the same PR.
6. After merge: move the issue to Done; add the task row to TIME-LOG §Build with **every column** (Started = first commit, Merged, AI Lead min, PR review min, Agent min, CI min, send-backs, send-back review min, hand-fix min, defects after merge, tests added, tokens, cost — plan §0e). Independent reviews run only at the points of WORKFLOW (risk-based set), not per PR.

## Definition of Done
- [ ] Every TC listed for the task **passes** in CI (failed or not run = not done, QR-14); axe accessibility check clean in the E2E
- [ ] Screens converted from the approved prototype screen named in the issue (ADR-014 v2.0); design-system rule as above
- [ ] Acceptance criteria covered by passing tests
- [ ] Lint clean, no TODOs left without an issue
- [ ] README/run guide updated if setup changed
- [ ] Traceability: commit/PR references T-nn and FR-nn

## Gate G4
All tasks Done per LIFECYCLE §2, full test suite green.

## Independent reviews before the gate
Before presenting the gate, run the reviewer skills marked for this phase in `docs/00-methodology/WORKFLOW.md` (section "Independent reviews"), in a fresh context, and attach their reports from `docs/reviews/`. The gate is not presented while a required review is missing or has an open Blocker. `review-01-gate` runs last.
