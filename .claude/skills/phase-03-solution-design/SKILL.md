---
name: phase-03-solution-design
description: Use when making GeoAssets technical decisions: architecture, ADRs, data model, API contract, implementation plan and test strategy (Phase 03).
---
# Phase 03 — Engineering Planning & Solution Design

## Goal
The simplest architecture that satisfies the approved SRS and design, with every decision justified and every FR mapped to a task.

## Steps
1. **Drivers**: list NFRs and constraints that shape architecture (users, data volume, geo queries, hosting, offline, auth).
2. **Options & ADRs**: for each significant choice (stack, database, map library, auth, deployment) compare ≥2 options on fit, simplicity, cost, risk. Record in `adr/ADR-nnn-<title>.md` (Context · Options · Decision · Consequences).
   - Bias: one deployable unit, one database, mainstream libraries, no microservices, no extra infra unless an NFR requires it.
3. **Architecture**: C4 context + container diagrams (Mermaid).
4. **Data model**: ERD, tables/columns/types/constraints, geometry storage, indexes (spatial index if geo queries).
5. **API contract**: endpoints, request/response, status codes, validation errors (OpenAPI or Markdown table).
6. **Security**: authN/authZ by role, input validation, OWASP top-10 relevant items.
7. **Implementation plan**: tasks (`T-nn`) each ≤ half a day, referencing FR IDs, with order and estimate.
8. **Test strategy**: unit / API / E2E split, tools, coverage target, what is automated.

## Deliverables (`docs/03-engineering/`)
`architecture.md`, `adr/`, `data-model.md`, `api-contract.md`, `implementation-plan.md`, `test-strategy.md`.

## Self-review checklist
- [ ] Every FR → ≥1 task; every task → ≥1 FR.
- [ ] Every NFR has a design response.
- [ ] Each dependency is justified; nothing added "just in case".
- [ ] Setup can be run by a reviewer with ≤3 commands.

## Gate G3
BO approves plan. Tag `phase-03-approved`.

## Independent reviews before the gate
Before presenting the gate, run the reviewer skills marked for this phase in `docs/00-methodology/WORKFLOW.md` (section "Independent reviews"), in a fresh context, and attach their reports from `docs/reviews/`. The gate is not presented while a required review is missing or has an open Blocker. `review-01-gate` runs last.
