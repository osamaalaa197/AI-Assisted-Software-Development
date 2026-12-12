---
name: review-05-arabic-ux
description: Use in product design and QA to review Arabic-first UX and accessibility — RTL/LTR, mixed-direction text, Arabic search, digits and dates, plurals, contrast, keyboard use and mobile usability — so Arabic is a complete experience, not translated labels.
---
# Review 05 — Arabic UX & Accessibility Reviewer

> **Before you start:** read `docs/00-methodology/PROJECT-PROFILE.md` (project specifics, approvers, risk areas) and `docs/00-methodology/QUALITY-RULES.md` (rules learned; apply those marked for this skill).
**Priority:** High · **Runs in:** Phase 02 (prototype), 04 (each UI slice), 05 (before G5) · **Standard:** `docs/reviews/README.md`

## Purpose
Make sure Arabic is the original experience (Q60, Product Principle) and the product is usable by everyone, on phones in the field and on desktops.

## Inputs
SRS FR-28, FR-32, FR-33, NFR-01, NFR-02, NFR-10; BO answers Q39, Q56–Q62; decision D-11 (digits); `ui-spec.md` §1–§8; prototype or built app; `test-cases.md` TC-055, TC-063, TC-064, TC-070, TC-071; i18n resource files (Phase 04+).

## Procedure
1. Walk every screen in **Arabic first**, then English, on 1366 px and 390 px; screenshot each.
2. Check each checklist item with a screenshot or file/line as evidence.
3. Keyboard-only pass of the main flows (sign in, register asset, search, open details).
4. Measure contrast of text, badges and map overlays (WCAG 2.1 AA).
5. Run the Arabic search cases (TC-055) through the UI.

## Checklist
| ID | Check |
|---|---|
| AR-01 | `<html lang dir>` set per language; layout mirrors fully (logical CSS), directional icons flip, non-directional don't |
| AR-02 | Mixed text displays correctly: asset numbers, coordinates, usernames and English names inside Arabic sentences are isolated (`<bdi>`/`dir="ltr"`) and not scrambled |
| AR-03 | Digits follow D-11: Arabic-Indic in the Arabic UI, Western in English; asset numbers and coordinates always Latin |
| AR-04 | Dates `DD/MM/YYYY`, Gregorian, Riyadh time in both languages (Q62) |
| AR-05 | Arabic plurals correct (١ أصل، ٢ أصلان، ٣ أصول، ١١ أصلًا…) — no "1 assets"-style strings |
| AR-06 | No untranslated keys or English leaking into the Arabic UI (and vice versa); one terminology (glossary.md) |
| AR-07 | Arabic search: hamza forms, taa marbuta, alef maqsura, diacritics, tatweel behave as FR-28 in the real UI |
| AR-08 | Validation and error messages are bilingual, specific and next to the field (ui-spec §6) |
| AR-09 | Arabic font renders all glyphs; line height and truncation do not cut Arabic letters or diacritics |
| AR-10 | Language choice persists on the device; default Arabic on first visit (Q60) |
| AR-11 | Contrast ≥ 4.5:1 for text, ≥ 3:1 for UI shapes; status never by colour alone (shape + text) |
| AR-12 | Full keyboard operation with visible focus; focus order follows reading direction; dialogs trap and return focus |
| AR-13 | Form fields have labels; errors linked with `aria-describedby`; map has a list alternative |
| AR-14 | Mobile: touch targets ≥ 44 px; correct keyboards (`inputmode`); bottom navigation reachable; usable in sunlight (contrast) |
| AR-15 | Category names and all lists follow the UI language (FR-33) |

## Pass / Fail criteria
- **FAIL** if AR-01, AR-02, AR-03, AR-07, AR-11 or AR-12 fails on a core flow (sign in, register, search, map, details).
- **PASS WITH CONDITIONS** if failures are limited to secondary screens or AR-05, AR-06, AR-09, AR-13, AR-14 with an owner.
- **PASS** otherwise.

## Output
`docs/reviews/phase-0N/05-arabic-ux-<date>.md` with screenshots (AR + EN, desktop + mobile) and contrast measurements.

## Not in scope
Visual taste and new features (those are product-design decisions or CRs).
