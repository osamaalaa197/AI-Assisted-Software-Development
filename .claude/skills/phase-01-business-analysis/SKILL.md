---
name: phase-01-business-analysis
description: Use when analysing the BRD and producing the SRS, user stories, acceptance criteria and open questions for Business Owner approval (Phase 01).
---
# Phase 01 — Business Analysis

> **Before you start:** read `docs/00-methodology/PROJECT-PROFILE.md` (project specifics, approvers, risk areas) and `docs/00-methodology/QUALITY-RULES.md` (rules learned; apply those marked for this skill).

## Goal
Turn the BRD into an unambiguous, testable, approved specification. Nothing outside the BRD enters scope without BO approval.

## Inputs
- The BRD (as provided by the BO, stored unchanged in `docs/01-business-analysis/source/`).

## Steps
1. **Read the BRD twice.** First pass: summarise the business goal, actors, and scope in ≤10 lines. Second pass: extract every statement that implies system behaviour.
2. **Requirement extraction.** Give each a stable ID:
   - `BR-nn` business requirement (why), `FR-nn` functional (what the system does), `NFR-nn` non-functional (quality, security, performance, localisation).
   - Quote the BRD source line for each to keep traceability.
   - Give every requirement and value a **source type** (customer / assumption / design / engineering / optional `OE-nn` / proposal `CR-nn`) — QR-03. Anything the BO calls optional is an `OE`, outside acceptance.
3. **Gap & ambiguity analysis.** For each requirement ask: who, what data, what validation, what happens on error, what permissions, what volume. Anything unanswered becomes either:
   - a **question** (`Q-nn`) in `docs/decisions/bo-queries.md`, marked blocking / non-blocking, or
   - an **assumption** (`A-nn`) with a proposed default the BO can accept.
4. **Domain model sketch.** List entities, key attributes, relationships (text or Mermaid). Geo-specific: coordinate system (default WGS84 / EPSG:4326), geometry types (point/line/polygon), map provider.
5. **User stories** with acceptance criteria numbered `AC-nn.k`, each linked to its test cases once they exist. `As a <role>, I want <capability>, so that <value>` with Gherkin acceptance criteria (Given/When/Then). Each story references its FR IDs. Prioritise with MoSCoW.
6. **Glossary** of business terms.
7. **Write `SRS.md`** using the template below.

## Deliverables (`docs/01-business-analysis/`)
- `BRD-analysis.md`, `SRS.md`, `features.md`, `user-stories.md`, `glossary.md`; queries in `docs/decisions/bo-queries.md`.

## SRS template
1. Purpose & scope (in / out) · 2. Actors & roles · 3. Business requirements · 4. Functional requirements (ID, description, priority, source, acceptance) · 5. Non-functional requirements · 6. Data/domain model · 7. Business rules & validations · 8. Assumptions · 9. Open questions · 10. Out of scope

## Self-review checklist
- [ ] Every BRD sentence with behaviour is mapped to ≥1 requirement ID.
- [ ] Every FR has at least one testable acceptance criterion.
- [ ] No requirement uses vague words ("fast", "easy", "etc.") without a measure.
- [ ] Assumptions and questions are explicit, none hidden in prose.
- [ ] Scope is the smallest that satisfies the BRD; "nice to have" is marked Could/Won't.
- [ ] Every FR is grouped into exactly one feature (`features.md`) and the traceability matrix is started.
- [ ] Source type stated for every requirement and every non-customer value (assumption list complete) — QR-03.
- [ ] Counts in documents produced by script; `scripts/trace/check-coverage.py` passes — QR-04.
- [ ] After the gate: any change is recorded in approvals.md and the document is labelled pending — QR-02.

## Gate G1
Present a one-page summary + open questions to the BO. Record approval as a `D-nn` row; tag `phase-01-approved`.

## Independent reviews before the gate
Before presenting the gate, run the reviewer skills marked for this phase in `docs/00-methodology/WORKFLOW.md` (section "Independent reviews"), in a fresh context, and attach their reports from `docs/reviews/`. The gate is not presented while a required review is missing or has an open Blocker. `review-01-gate` runs last.
