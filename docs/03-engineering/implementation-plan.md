# Implementation Plan
Every task is ≤ half a day (≤ 4 h, AI-assisted), references the requirement it delivers and the design/decision it follows, and becomes one GitHub issue (`T-nn: …`, label `task`, linked to its FEAT issue). Done = code + tests green + traceability row updated.

## 1. Milestones
| M | Goal | Tasks | Est. |
|---|---|---|---|
| M1 | Skeleton running end to end (sign-in, empty dashboard) | T-01–T-05, T-15, T-16 | 24 h |
| M2 | Inventory: categories, users, assets with map picker, photo, proximity | T-06–T-11, T-21–T-25 | 37 h |
| M3 | Finding: search, list, map, details, dashboard | T-12–T-14, T-17–T-20 | 21 h |
| M4 | Hardening & proof: security, performance, backup, E2E, responsive/a11y | T-26–T-30 | 16 h |
| | **Total baseline** | 30 tasks | **≈ 98 h (≈ 12–13 working days)** |

## 2. Tasks
| T | Task | FR / NFR | SCR / ADR | Est. | Depends |
|---|---|---|---|---|---|
| T-01 | Solution scaffold: API project, web project, docker-compose (app + PostGIS), multi-stage Dockerfile, GitHub Actions CI; Data Protection keys in DB, `IPhotoStore` interface (scalability enablers) | NFR-11, NFR-03 | ADR-001, 011, 012 | 4 h | — |
| T-02 | EF Core model + migrations: users, categories, assets, sequence, extensions, indexes; load KSA boundary; seed 3 categories | FR-10, FR-19, FR-22 | data-model, ADR-004, 008 | 4 h | T-01 |
| T-03 | First-admin provisioning from environment on start-up | FR-03 | ADR-007 | 2 h | T-02 |
| T-04 | Sign-in / sign-out / me: cookie auth, password hashing, generic error, rate limit, sign-in logs | FR-01, NFR-05, NFR-06 | ADR-007 | 4 h | T-02 |
| T-05 | Authorisation policies + per-request user/stamp re-validation; 401/403 ProblemDetails | FR-02, FR-08 | ADR-007 | 3 h | T-04 |
| T-06 | Users API: list, create, edit, (de)activate, set password; R-05 rules | FR-04–FR-07 | api-contract | 4 h | T-05 |
| T-07 | Categories API: CRUD, uniqueness per language, delete guard | FR-17, FR-18 | api-contract | 3 h | T-05 |
| T-08 | Assets create/edit API: validation, number from sequence, registered_at, status, KSA check, search_text | FR-09–FR-12, FR-20, FR-22 | ADR-008, 009 | 4 h | T-07 |
| T-09 | Photo upload/replace/remove: signature + size check, storage, thumbnail, authorised download | FR-13, NFR-05 | ADR-010 | 4 h | T-08 |
| T-10 | Archive (soft delete) + exclusion everywhere | FR-14, R-02 | data-model | 2 h | T-08 |
| T-11 | Nearby endpoint (same category, ≤ 10 m, active, excluding self) | FR-26 | ADR-008 | 3 h | T-08 |
| T-12 | Search/filter/list API: normaliser, trigram search, filters, paging, default order | FR-27–FR-30 | ADR-009 | 4 h | T-08 |
| T-13 | Map points endpoint (compact, same filters, compression) | FR-23 | ADR-006 | 2 h | T-12 |
| T-14 | Dashboard API (total, by status, by category; active only) | FR-31 | api-contract | 1 h | T-08 |
| T-15 | Web scaffold: Vite + React + TS, router, i18n AR/EN + RTL/LTR + digits rule, design tokens from prototype, header/tab bar, API client | FR-32, FR-33, D-11 | ADR-005, ui-spec | 4 h | T-01 |
| T-16 | Sign-in page, session guard, sign-out, 401 → sign-in, 403/404 pages | FR-01, FR-02, FR-08 | SCR-01 | 3 h | T-04, T-15 |
| T-17 | Dashboard page with drill-down to filtered assets | FR-31 | SCR-02 | 3 h | T-14, T-18 |
| T-18 | Assets list: toolbar (search, category, status chips, date range), mobile filter sheet, URL state, pagination, empty state | FR-27–FR-30 | SCR-04 | 4 h | T-12, T-15 |
| T-19 | Assets map: Leaflet, clusters (worst status), status markers, legend, popup, list↔map sync | FR-23–FR-25 | SCR-03, ADR-006 | 4 h | T-13, T-18 |
| T-20 | Asset details page (fields, photo, mini map) + delete dialog | FR-14, FR-15 | SCR-05, SCR-07 | 3 h | T-09, T-10 |
| T-21 | Asset form: fields, counters, status tiles, validation messages, photo picker + camera | FR-09–FR-13, FR-16 | SCR-06 | 4 h | T-09, T-15 |
| T-22 | Map picker in form: tap/drag marker, GPS button, KSA feedback | FR-21, FR-22 | SCR-06 | 3 h | T-21 |
| T-23 | Proximity panel: call nearby on location/category change, list + highlight, warn-only | FR-26 | SCR-08 | 3 h | T-11, T-22 |
| T-24 | Categories page + dialogs | FR-17, FR-18 | SCR-09 | 3 h | T-07, T-15 |
| T-25 | Users page + dialogs (self-row rules) | FR-04–FR-07 | SCR-10, SCR-11 | 4 h | T-06, T-15 |
| T-26 | Security hardening: antiforgery, security headers + CSP, cookie flags, log review | NFR-05, NFR-06 | ADR-007 | 3 h | T-05 |
| T-27 | Demo seed 10,000 assets + performance test with documented conditions; stretch run at 100,000 assets to locate scaling stage 2 | NFR-03, NFR-04 | test-strategy, ADR-012 | 4 h | T-19 |
| T-28 | Backup/restore scripts + guide, tested once | NFR-09 | ADR-010 | 2 h | T-09 |
| T-29 | E2E tests (Playwright) for the G2 review scenarios | NFR-11 | test-strategy | 4 h | M3 |
| T-30 | Responsive + accessibility pass (390 px, keyboard, contrast) | NFR-01, NFR-02, NFR-10 | ui-spec §8 | 3 h | M3 |

## 3. Coverage check
| FR | Tasks | FR | Tasks | FR | Tasks |
|---|---|---|---|---|---|
| FR-01 | T-04, T-16 | FR-12 | T-08, T-21 | FR-23 | T-13, T-19 |
| FR-02 | T-05, T-16 | FR-13 | T-09, T-21 | FR-24 | T-19 |
| FR-03 | T-03 | FR-14 | T-10, T-20 | FR-25 | T-19 |
| FR-04 | T-06, T-25 | FR-15 | T-20 | FR-26 | T-11, T-23 |
| FR-05 | T-06, T-25 | FR-16 | T-21 | FR-27 | T-12, T-18 |
| FR-06 | T-06, T-25 | FR-17 | T-07, T-24 | FR-28 | T-12, T-18 |
| FR-07 | T-06, T-25 | FR-18 | T-07, T-24 | FR-29 | T-12, T-18 |
| FR-08 | T-05, T-16 | FR-19 | T-02 | FR-30 | T-12, T-18 |
| FR-09 | T-08, T-21 | FR-20 | T-08 | FR-31 | T-14, T-17 |
| FR-10 | T-02, T-08 | FR-21 | T-22 | FR-32 | T-15 |
| FR-11 | T-08 | FR-22 | T-02, T-08, T-22 | FR-33 | T-15 |
**33/33 FRs have ≥ 1 task; every task names ≥ 1 FR or NFR.** NFR-01…NFR-12 each map to a task or a design response (architecture §4).

## 4. Way of working
Branch per task `feat/T-nn-slug` → PR "Closes #issue" → CI green → AI code-review pass → merge. Conventional Commits with feature scope (`feat(assets): …`). The traceability matrix gets the T column now and the TC column in Phase 05.

## 5. Optional work packages for proposals
Built **only** after the BO approves the CR (decision log). They do not change the architecture.
| CR | Work | Est. |
|---|---|---|
| CR-01 Dark mode | theme tokens, toggle, contrast check | 4 h |
| CR-02 Dashboard explorer & insights | region boundaries (ADM1), aggregate endpoint, 5 widgets, drill-down | 16 h |
| CR-03 Satellite + density | imagery source decision (licence, Q71), base switch, heat layer | 8 h (+ provider approval) |
| CR-04 Advanced analysis | hot-spot, duplicates, region × category, completeness endpoints + widgets | 14 h |
| CR-05 Map layers | viewport stats endpoint, layers panel, legend | 12 h |
