# Implementation Plan (v2.0 — feature by feature)
| Version | Date | Status | Summary | Decision |
|---|---|---|---|---|
| 1.0 | 2026-12-11 | Superseded | Back-end first, feature folders, 30 tasks, ≈ 97–98 h | D-17, D-18 |
| **2.0** | 2026-12-11 | **Current — submitted for G3** | Clean Architecture, feature by feature (S0–S10), test-first, 34 tasks, 110 h | D-19, D-20 |

**Supersedes v1.0** (back-end first, then UI). Decided by the participant on 2026-12-11: build **one feature at a time from database to screen, with its tests**, on a **Clean Architecture** back-end (ADR-003 v2.0).

**Why feature by feature:** after every slice there is something that runs and can be shown; integration problems surface in the first days, not at the end; each slice closes its own test cases, so progress is measured by passing tests, not by files written.

## 1. Rules for every task
- ≤ 4 h (AI-assisted), one GitHub issue `T-nn`, linked to its feature issue `FEAT-nn`.
- Before coding: a short **technical design note** in the issue (use case, endpoint, tables touched, screen) — the "Design" step of the process.
- The task is **done** only when its listed test cases (written in [test-cases.md](../05-qa/test-cases.md) before implementation) pass in CI and the traceability row is updated.
- Layer order inside a task: Domain → Application (use case + validator + port) → Persistence/Infrastructure (adapter) → API → UI → tests.

## 2. Slices
| Slice | Feature(s) | Result you can see at the end | Release |
|---|---|---|---|
| S0 | Foundation | Empty app runs with `docker compose up`; CI green; Arabic/English shell | — |
| S1 | FEAT-01 Auth (+ FEAT-12 basics) | Sign in as first admin, see empty dashboard, sign out; Viewer restrictions | **v0.1** |
| S2 | FEAT-06 Categories | Manage categories | |
| S3 | FEAT-02 Users | Manage users; deactivation applies on next request | **v0.2** |
| S4 | FEAT-03 + FEAT-07 Registration & location | Register/edit an asset with photo and map location inside KSA | |
| S5 | FEAT-08 Proximity | Duplicate warning while placing the marker | |
| S6 | FEAT-05 + FEAT-04 Details & archive | Open, view and delete an asset | **v0.3** |
| S7 | FEAT-10 Search & filter | Find assets with Arabic-aware search and filters | |
| S8 | FEAT-09 Map | All assets on the map with clusters, legend, popup | |
| S9 | FEAT-11 Dashboard | Real counts with drill-down | **v0.4** |
| S10 | NFR hardening & release | Security, performance at 10k (+100k stretch), backup, full E2E, browsers | **v1.0** |

## 3. Tasks
| T | Slice | Task | FEAT | FR / NFR | TC closed | Est. |
|---|---|---|---|---|---|---|
| T-01 | S0 | Solution with Clean Architecture projects (Domain, Application, Infrastructure, Persistence.PostgreSql, Api) and test projects; architecture test | — | NFR-11 | TC-074 | 4 h |
| T-02 | S0 | Docker Compose (app + PostGIS), multi-stage Dockerfile, configuration, health check; GitHub Actions CI | — | NFR-11 | TC-073 (partial) | 3 h |
| T-03 | S0 | Persistence foundation: DbContext, provider selection by config, migrations (extensions, sequence), KSA boundary load, seed categories, Data Protection keys in DB | FEAT-06, FEAT-07 | FR-19, FR-22, ADR-012/013 | TC-025 | 4 h |
| T-04 | S0 | Web shell: React + Vite + TS, router, i18n AR/EN + RTL/LTR + digits rule, prototype design tokens and components, header/tab bar, typed API client | FEAT-12 | FR-32, FR-33 | TC-063, TC-064 | 4 h |
| T-05 | S1 | Domain + Application: User, Role, security stamp; SignIn/SignOut/Me use cases; ports `IUserRepository`, `IPasswordHasher` | FEAT-01 | FR-01 | TC-002, TC-003 (unit) | 3 h |
| T-06 | S1 | Adapters + API: user repository, PBKDF2 hasher, cookie auth, per-request re-validation, antiforgery, rate limit, first-admin provisioning, auth logs | FEAT-01 | FR-01–FR-03, FR-08, NFR-05, NFR-06 | TC-001–TC-005, TC-008–TC-010, TC-068 | 4 h |
| T-07 | S1 | UI: sign-in page, session guard, sign-out, 401 → sign-in, 403/404 pages, role-based navigation | FEAT-01 | FR-01, FR-02 | TC-005, TC-006 | 3 h |
| T-08 | S1 | Role matrix tests for all endpoints (grows with each slice) + E2E sign-in | FEAT-01 | FR-02 | TC-007 | 2 h |
| T-09 | S2 | Categories: domain name rules, use cases, repository, API (CRUD, uniqueness, delete guard) | FEAT-06 | FR-17, FR-18 | TC-020–TC-024 | 4 h |
| T-10 | S2 | Categories UI (table, add/edit dialog, delete with reason) + E2E | FEAT-06 | FR-17, FR-18 | TC-020 (E2E) | 3 h |
| T-11 | S3 | Users: `AdminPolicy` (R-05), use cases (create, edit, (de)activate, set password), API | FEAT-02 | FR-04–FR-08 | TC-011–TC-019 | 4 h |
| T-12 | S3 | Users UI (table, dialogs, self-row rules) + E2E | FEAT-02 | FR-04–FR-07 | TC-011, TC-016 (E2E) | 4 h |
| T-13 | S4 | Domain: Asset, AssetNumber, AssetStatus, GeoPoint, text limits; Create/Edit use cases; ports `ISpatialService`, `IAssetNumberGenerator` | FEAT-03, FEAT-07 | FR-09–FR-12, FR-20 | TC-026, TC-028 (unit) | 4 h |
| T-14 | S4 | Persistence: asset repository, number sequence, `IsInsideKsa` (PostGIS), search_text maintenance | FEAT-03, FEAT-07 | FR-10, FR-22, FR-28 | TC-026, TC-038 | 3 h |
| T-15 | S4 | Photos: `IPhotoStore` (file system), signature + size check, thumbnail, authorised download | FEAT-03 | FR-13, NFR-05 | TC-029, TC-030, TC-066 | 4 h |
| T-16 | S4 | Assets API: create, edit (number/date ignored), photo replace/remove | FEAT-03 | FR-09–FR-13 | TC-027, TC-028, TC-031, TC-032, TC-034 | 3 h |
| T-17 | S4 | Asset form UI: fields, counters, status tiles, photo picker + camera, validation messages | FEAT-03 | FR-09–FR-13, FR-16 | TC-027, TC-034 (E2E), TC-035 | 4 h |
| T-18 | S4 | Map picker: tap/drag marker, GPS button, KSA feedback; E2E registration | FEAT-07 | FR-21, FR-22 | TC-036, TC-037, TC-039 | 3 h |
| T-19 | S5 | `FindNearby` (PostGIS `ST_DWithin`, same category, active, exclude self) + API | FEAT-08 | FR-26 | TC-040, TC-042–TC-045 | 3 h |
| T-20 | S5 | Proximity panel UI (list, highlight, warn-only) + E2E | FEAT-08 | FR-26 | TC-040, TC-041, TC-045 (E2E) | 3 h |
| T-21 | S6 | Get-details and Archive use cases + API; number never reused | FEAT-05, FEAT-04 | FR-14, FR-15 | TC-046–TC-048 | 2 h |
| T-22 | S6 | Details page (fields, photo, mini map) + delete dialog + E2E | FEAT-05, FEAT-04 | FR-14, FR-15 | TC-046, TC-049, TC-065 | 3 h |
| T-23 | S7 | `ArabicText` normaliser (all FR-28 rules) + `IAssetSearch` (pg_trgm, filters, paging, order) + API | FEAT-10 | FR-27–FR-30 | TC-054–TC-057, TC-059 | 4 h |
| T-24 | S7 | List UI: toolbar, status chips, date range, mobile filter sheet, URL state, pagination, empty state | FEAT-10 | FR-27–FR-30 | TC-057, TC-059 (E2E) | 4 h |
| T-25 | S8 | Map points query (same filters, compact, compressed) + API | FEAT-09 | FR-23 | TC-058 | 2 h |
| T-26 | S8 | Map UI: Leaflet, clusters (worst status), status markers, legend, popup, list ↔ map sync + E2E | FEAT-09 | FR-23–FR-25 | TC-050–TC-052, TC-058 | 4 h |
| T-27 | S9 | Dashboard query + API | FEAT-11 | FR-31 | TC-061 | 1 h |
| T-28 | S9 | Dashboard UI with drill-down + E2E; status change visible everywhere | FEAT-11 | FR-31, FR-20 | TC-062, TC-033 | 3 h |
| T-29 | S10 | Security hardening: headers + CSP, cookie flags, log review | — | NFR-05, NFR-06 | TC-067, TC-065 | 3 h |
| T-30 | S10 | Seed 10,000 assets; performance test (+100,000 stretch); record conditions | FEAT-09, FEAT-10 | NFR-03, NFR-04 | TC-053, TC-060 | 4 h |
| T-31 | S10 | Backup/restore scripts and guide, tested once | — | NFR-09 | TC-069 | 2 h |
| T-32 | S10 | Full E2E regression (all G2 review scenarios), mobile 390 px | all | NFR-01, NFR-11 | TC-070 + all E2E | 4 h |
| T-33 | S10 | Accessibility + browser pass | — | NFR-02, NFR-10 | TC-071, TC-072 | 3 h |
| T-34 | S10 | Release v1.0: run guide, release notes listing features, tag, GitHub Release | all | NFR-11 | TC-073 | 2 h |

## 4. Totals
| Slice | Tasks | Hours |
|---|---|---|
| S0 | 4 | 15 h |
| S1 | 4 | 12 h |
| S2 | 2 | 7 h |
| S3 | 2 | 8 h |
| S4 | 6 | 21 h |
| S5 | 2 | 6 h |
| S6 | 2 | 5 h |
| S7 | 2 | 8 h |
| S8 | 2 | 6 h |
| S9 | 2 | 4 h |
| S10 | 6 | 18 h |
| **Total** | **34** | **110 h ≈ 14 working days** |

v1.0 of this plan (back-end first, no Clean Architecture) was 98 h; the difference is the extra layers and mapping code of Clean Architecture and per-slice E2E tests.


## 5. Coverage check
| FR | Tasks |
|---|---|
| FR-01 | T-05, T-06, T-07, T-32 |
| FR-02 | T-06, T-07, T-08, T-33 |
| FR-03 | T-06, T-30 |
| FR-04 | T-11, T-12, T-30 |
| FR-05 | T-06, T-11, T-12, T-15, T-29 |
| FR-06 | T-06, T-11, T-12, T-29 |
| FR-07 | T-11, T-12 |
| FR-08 | T-06, T-11 |
| FR-09 | T-13, T-16, T-17, T-31 |
| FR-10 | T-13, T-14, T-16, T-17, T-33 |
| FR-11 | T-01, T-02, T-13, T-16, T-17, T-32, T-34 |
| FR-12 | T-13, T-16, T-17 |
| FR-13 | T-15, T-16, T-17 |
| FR-14 | T-21, T-22 |
| FR-15 | T-21, T-22 |
| FR-16 | T-17 |
| FR-17 | T-09, T-10 |
| FR-18 | T-09, T-10 |
| FR-19 | T-03 |
| FR-20 | T-13, T-28 |
| FR-21 | T-18 |
| FR-22 | T-03, T-14, T-18 |
| FR-23 | T-25, T-26 |
| FR-24 | T-26 |
| FR-25 | T-26 |
| FR-26 | T-19, T-20 |
| FR-27 | T-23, T-24 |
| FR-28 | T-14, T-23, T-24 |
| FR-29 | T-23, T-24 |
| FR-30 | T-23, T-24 |
| FR-31 | T-27, T-28 |
| FR-32 | T-04 |
| FR-33 | T-04 |

**33/33 FRs have ≥ 1 task**; every task names ≥ 1 FR, NFR or architecture decision; every task lists the test cases it closes.


## 6. Optional work packages for proposals
Built only after the BO approves the CR (decision log); scheduled as extra slices after S9 and before release.
| CR | Work | Est. |
|---|---|---|
| CR-01 Dark mode | theme tokens, toggle, contrast check | 4 h |
| CR-02 Dashboard explorer & insights | region boundaries (ADM1), aggregate endpoint, widgets, drill-down | 16 h |
| CR-03 Satellite + density | imagery source decision (licence, Q71), base switch, heat layer | 8 h (+ provider approval) |
| CR-04 Advanced analysis | hot-spots, duplicates, region × category, completeness | 14 h |
| CR-05 Map layers | viewport stats endpoint, layers panel, legend | 12 h |
