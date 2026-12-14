---
name: phase-03-solution-design
description: Use when making technical decisions: architecture, ADRs, data model, API contract, implementation plan and test strategy (Phase 03).
---
# Phase 03 — Engineering Planning & Solution Design

> **Before you start:** read `docs/00-methodology/PROJECT-PROFILE.md` (project specifics, approvers, risk areas) and `docs/00-methodology/QUALITY-RULES.md` (rules learned; apply those marked for this skill).

## Goal
The simplest architecture that satisfies the approved SRS and design, with every decision justified and every FR mapped to a task.

## Steps
1. **Drivers**: list NFRs and constraints that shape architecture (users, data volume, geo queries, hosting, offline, auth).
2. **Options & ADRs**: for each significant choice (stack, database, map library, auth, deployment) compare ≥2 options on fit, simplicity, cost, risk. Record in `adr/ADR-nnn-<title>.md` (Context · Options · Decision · Consequences).
   - Bias: one deployable unit, one database, mainstream libraries, no microservices, no extra infra unless an NFR requires it.
   - Every external fact (version, limit, price, licence, support date) gets a source link and the date checked, collected in `research/` — QR-05. Compare against the **company's existing technologies** (PROJECT-PROFILE) and record the decision owner; if the AI recommends differently, record both — QR-10.
   - When a decision changes, rewrite the ADR body; do not only append a "changes" section — QR-09.
3. **Architecture**: C4 context + container diagrams (Mermaid).
4. **Data model**: ERD, tables/columns/types/constraints, geometry storage, indexes (spatial index if geo queries).
5. **API contract**: endpoints, request/response, status codes, validation errors (OpenAPI or Markdown table).
6. **Security**: authN/authZ by role, input validation, OWASP top-10 relevant items.
7. **Implementation plan**: tasks (`T-nn`) each ≤ half a day, referencing FR IDs, with dependencies and estimate. State the estimation basis and unit, add explicit code-review and fix/re-test allowances, and generate totals, critical path and coverage with `scripts/github/gen-plan-coverage.py` — QR-04, QR-06. Optional enhancements (`OE`) planned separately.
8. **Test strategy**: unit / API / E2E split, tools, coverage target, what is automated.
9. **Task-level technical specifications — before the gate** (BO feedback 4, GeoAssets D-38 — QR-15): for every task write its section in `docs/03-engineering/task-specs.md` from [`task-spec-template.md`](task-spec-template.md). Point to ADRs, API contract, data model, business rules and TCs instead of copying them; fix every engineering choice they leave open; split large tasks into **parts** (one commit each, each ending with a check); review the dependencies and record changes in a "Dependency review" table. Apply the **sufficiency test** of the template to each task. Run `python3 scripts/trace/check-task-specs.py`.
10. **Independent review of the specs**: run `review-08-task-specs` in a fresh context before the gate (risk: an agent inventing decisions during the build).

## Deliverables (`docs/03-engineering/`)
`architecture.md`, `adr/`, `data-model.md`, `api-contract.md`, `implementation-plan.md`, `task-specs.md`, `test-strategy.md`.

## Self-review checklist
- [ ] Every required FR → ≥1 task; every task → ≥1 FR, NFR or ADR **and** a parent FEAT (FEAT-00 for platform work). Checked by `gen-plan-coverage.py`.
- [ ] Every NFR has a design response.
- [ ] Every task has a complete spec section (`check-task-specs.py` PASS) and passes the sufficiency test; review-08 has no open Blocker/Major.
- [ ] Each dependency is justified; nothing added "just in case".
- [ ] Setup can be run by a reviewer with ≤3 commands.
- [ ] Sources and dates for every external fact (QR-05); decision owner named on every ADR (QR-10).
- [ ] Every capability or figure labelled proven / expected (with the task and TC that will prove it) / estimate (QR-13); real-database tests planned for spatial rules, concurrency and transactions.
- [ ] Estimation basis, allowances and critical path present and generated (QR-06).

## Gate G3
BO approves plan. Tag `phase-03-approved`.

## Independent reviews before the gate
Before presenting the gate, run the reviewer skills marked for this phase in `docs/00-methodology/WORKFLOW.md` (section "Independent reviews"), in a fresh context, and attach their reports from `docs/reviews/`. The gate is not presented while a required review is missing or has an open Blocker. `review-01-gate` runs last.
