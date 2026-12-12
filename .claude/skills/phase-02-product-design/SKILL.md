---
name: phase-02-product-design
description: Use when designing UX/UI from the approved SRS: personas, flows, sitemap, wireframes and a clickable prototype (Phase 02).
---
# Phase 02 — Product Design

> **Before you start:** read `docs/00-methodology/PROJECT-PROFILE.md` (project specifics, approvers, risk areas) and `docs/00-methodology/QUALITY-RULES.md` (rules learned; apply those marked for this skill).

## Goal
A usable, consistent interface where every approved FR has a home, validated by the BO before any code.

## Inputs
Approved `SRS.md`, `user-stories.md`.

## Steps
1. **Personas** (1 per actor): goal, context, frequency of use, tech comfort, language (Arabic/English → RTL needs).
2. **User flows** per Must-have story (Mermaid flowcharts), including empty, error and permission-denied paths.
3. **Information architecture / sitemap.**
4. **Wireframes**: low-fidelity first, then a single HTML clickable prototype (`docs/02-product-design/prototype/`). Map-first layout for geo features: map + list/table + detail panel.
5. **UI spec**: design tokens (colour, type, spacing), components (table, form, map marker, filter bar, dialog), states (loading/empty/error/success), validation messages, accessibility (WCAG 2.1 AA contrast, keyboard), RTL support if required.
6. **Screen ↔ FR matrix.**
7. **Design system** (`design-system/`): tokens generated from the prototype, component catalogue with states, patterns; proposals kept out — QR-11.
8. **Screen specs** with rationale, alternatives and the five states — written **before** the gate, never after it (QR-02).

## Deliverables (`docs/02-product-design/`)
`personas.md`, `user-flows.md`, `sitemap.md`, `ui-spec.md`, `screen-fr-matrix.md`, `prototype/index.html`.

## Self-review checklist
- [ ] Every Must/Should FR appears in the screen ↔ FR matrix.
- [ ] Every form field has type, required flag, validation and error message.
- [ ] Every screen defines loading, empty and error states.
- [ ] Destructive actions have confirmation.
- [ ] Contrast and keyboard navigation considered.
- [ ] No feature designed that is not in the SRS; proposals visibly separated and excluded from the design system.
- [ ] Contrast ratios **computed** for every token pair (≥ 4.5:1 text, ≥ 3:1 components), not estimated.
- [ ] Arabic rules applied: bidi isolation of user text, digits, plurals, dates (review-05 checklist).
- [ ] Visual QA record (desktop + mobile, both languages) stored in `docs/reviews/`.

## Gate G2
BO reviews the prototype; feedback logged as `D-nn` or `CR-nn`. Tag `phase-02-approved`.

## Independent reviews before the gate
Before presenting the gate, run the reviewer skills marked for this phase in `docs/00-methodology/WORKFLOW.md` (section "Independent reviews"), in a fresh context, and attach their reports from `docs/reviews/`. The gate is not presented while a required review is missing or has an open Blocker. `review-01-gate` runs last.
