# Test Cases (designed before implementation)
**Version 1.6 — 2026-12-14 · Status: designed, not executed; submitted for Gate G3.** (1.6: TC-038/085 per ADR-008 v3.1, TC-057 Riyadh day boundaries, TC-074 `Shared/Domain`, TC-083 photo replace — D-37, D-39; 1.4: TC-074 for the one-project rules, TC-082/083 real-database cases, TC-084 map payload, TC-085 boundary source check, TC-072 browsers, TC-009/078 security cases — D-34, D-36.) (1.1: strengthened and new cases after the independent reviews of phase 03; 1.2: optional cases marked, AC links — D-26/D-29; 1.3: re-review fixes TC-009/038/055/057/064/067/071/073, coverage block generated — D-33.) Written in the planning stage so every task knows its "done" criteria before code exists (process: … Tasks ➔ Design ➔ **Testing** ➔ Implementation …). Each TC traces to a user-story acceptance criterion (US), an NFR or an ADR, and to its feature (FEAT). Execution results are added in Phase 05.

**Levels:** U = unit (Domain/Application) · I = integration (API/persistence against real PostGIS) · E = end-to-end browser (Playwright) · P = performance · M = manual · A = architecture test.
**Priority:** H/M only orders the work. **Every required TC must pass, whatever its priority**; a not-run TC is not passed (LIFECYCLE §2). Only optional TCs (OE) never block acceptance.

## FEAT-01 Authentication & sessions
| TC | Case (Given / When / Then, short) | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-001 | Active user, username typed in another letter case + correct password → signed in, lands on Dashboard | US-01, FR-01, C-02 | I, E | H |
| TC-002 | Correct username + password in different letter case → generic "invalid username or password"; **unknown username → the same generic message and timing class** | US-01, FR-01, NFR-05 | I | H |
| TC-003 | Deactivated user → sign-in fails with the same generic message | US-01, R-07 | I | H |
| TC-004 | Fresh installation → initial admin from `.env` exists and signs in; not re-created on restart; **missing variables or password < 8 with no admin → app refuses to start with a clear message** | US-01, FR-03, NFR-05 | I | H |
| TC-005 | Sign out → protected pages/API require sign-in; **replaying the old cookie after sign-out → 401 (session revoked on the server)**; return URL after sign-in accepts only same-origin relative paths | US-01, NFR-05 | E, I | H |
| TC-006 | Viewer → add/edit/delete buttons, Categories and Users menus not shown | US-02, FR-02 | E | H |
| TC-007 | Viewer calls **every** Admin-only endpoint (writes and `GET /users`, `GET /assets/nearby`) directly → 403, data unchanged; endpoints not listed as anonymous are denied by default | US-02, FR-02 | I | H |
| TC-008 | No session → every protected endpoint returns 401 | FR-02, NFR-05 | I | H |
| TC-009 | 5 failed sign-ins for one username (**counted on the normalised username — "Admin", "ADMIN" and "admin" count together**) **from one client** within 15 min, or 20 attempts from one client within 1 min → 429 for that client only; the same username still signs in from another client (no account lock-out that an attacker could use against an admin) | NFR-05 | I | H |
| TC-010 | Write request without antiforgery token, with a token issued **before** sign-in, or with another user's token → rejected; token from `GET /auth/antiforgery` / login response → accepted (JSON and multipart) | NFR-05 | I | H |

## FEAT-02 User management
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-011 | Create user (full name, unique username, role, password ≥ 8) → user can sign in; password of 7 characters → `INVALID_VALUE` | US-03, FR-04, A-04 | I, E | H |
| TC-012 | Username exists in any letter case → refused `USERNAME_TAKEN` | US-03, C-02 | I | H |
| TC-013 | Edit name, username and role → saved | US-03, FR-04 | I | H |
| TC-014 | Deactivate then reactivate → sign-in blocked then allowed; no delete endpoint exists | US-03, FR-05 | I | H |
| TC-015 | Set new password → old fails, new works; **all existing sessions of that user → 401 on their next request** | US-03, FR-06, FR-08 | I | H |
| TC-016 | Admin edits own row → role and deactivate disabled in UI; server refuses with `SELF_ROLE_CHANGE` / `SELF_DEACTIVATE` | US-03, FR-07 | U, I, E | H |
| TC-017 | Change that would leave zero active admins → refused `LAST_ACTIVE_ADMIN`; **two admins deactivating each other concurrently → exactly one succeeds, one active admin remains** | US-03, FR-07, R-05 | U, I | H |
| TC-018 | User X signed in; admin deactivates X → X's next request 401 | US-03, FR-08 | I | H |
| TC-019 | User X (Admin) signed in; admin changes X to Viewer → X's next request **401**; after signing in again X has Viewer rights (write → 403) | US-03, FR-08 | I | H |

## FEAT-06 Categories
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-020 | Add with both names → saved; missing either → `REQUIRED` | US-10, FR-17 | I, E | H |
| TC-021 | Duplicate name in the same language (EN any case; AR after normalisation) → `CATEGORY_NAME_TAKEN` | US-10, FR-17 | U, I | H |
| TC-022 | Rename → its assets show the new name | US-10, FR-17 | I | H |
| TC-023 | Delete category used by an active or an archived asset → `CATEGORY_IN_USE` with count | US-10, FR-18, R-04 | I | H |
| TC-024 | Delete unused category → removed | US-10, FR-18 | I | H |
| TC-025 | Fresh installation → Street lights, Trees, Signboards exist (AR + EN) | US-10, FR-19 | I | H |

## FEAT-03 Asset registration & editing
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-026 | Valid asset → number = next `AST-nnnnnn`, registration date = now (Riyadh display) | US-04, FR-10, FR-11 | U, I | H |
| TC-027 | Missing name / category / status / location → blocked, each field explains | US-04, FR-09 | I, E | H |
| TC-028 | Name 100 chars OK, 101 refused; notes 1,000 OK, 1,001 refused | US-04, C-05 | U, I | H |
| TC-029 | Photo that does not decode as JPEG/PNG (renamed .exe/.gif, polyglot) → `PHOTO_TYPE`; image > 8,000 px per side or > 40 MP → `PHOTO_DIMENSIONS`; stored file is a re-encoded image | US-04, FR-13, NFR-05 | U, I | H |
| TC-030 | Photo exactly 5 MB accepted; 5 MB + 1 byte → `PHOTO_SIZE`; request > 6 MB → 413 | US-04, FR-13 | I | H |
| TC-031 | Same name as another asset → allowed | US-04, C-06 | I | M |
| TC-032 | Edit name, category, status, location, notes → saved; number and registration date sent by client are ignored | US-06, FR-12 | I | H |
| TC-033 | Status change → new status in list, map points and dashboard | US-06, FR-20 | I, E | H |
| TC-034 | Replace photo; remove photo → details show new photo / "no photo" | US-06, FR-13 | I, E | H |
| TC-082 | **Real database, concurrency:** 20 assets created in parallel get 20 distinct consecutive numbers (no duplicate, no gap visible to users); two admins editing the same asset → the later save is refused with `CONFLICT` (row version), nothing lost silently | US-04, US-06, FR-10, FR-12 | I | H |
| TC-083 | **Real database, transactions:** if saving the asset fails after the photo was stored (forced DB error), no asset row remains and the stored photo is removed; if storing the photo fails, no asset row is created; an archive and a status change in parallel leave one consistent row; **replace photo, then a forced DB error → the old photo is still stored and served**, and after a successful replace or remove the old file is gone (D-39) | US-04, US-06, FR-13, FR-15 | I | H |
| TC-035 | **[Optional OE-02]** On a phone, photo field offers the camera | US-09, FR-16 | M | Optional |

## FEAT-07 Location & Saudi boundary
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-036 | Tap map → marker moves; drag marker → coordinates update | US-04, FR-21 | E | H |
| TC-037 | **[Optional OE-01]** "Use my location" (mocked geolocation): requests high accuracy, moves marker, shows accuracy ±N m; accuracy worse than 10 m → advice to drag the marker; permission denied → message | US-04, FR-21, ADR-008 | E | Optional |
| TC-038 | **Boundary on the server**, sent directly to `POST` **and** `PUT /api/assets`, bypassing the UI (refused = `422 OUTSIDE_KSA`); the same points through `/assets/nearby` return `insideKsa` true/false with 200. Accept: Riyadh 24.7136, 46.6753 · Jeddah 21.4858, 39.1925 · Dammam 26.4207, 50.0888 · Farasan island 16.7031, 42.1167 · dataset-derived points 50 m inside the border and a point **exactly on** a boundary vertex. Refuse `OUTSIDE_KSA`: Red Sea 21.0000, 38.5000 · Amman 31.9539, 35.9106 · Manama 26.2285, 50.5860 · Kuwait City 29.3759, 47.9774 · Dubai 25.2048, 55.2708 · dataset-derived point 50 m outside a land border · Riyadh with lat/lng **swapped** (46.6753, 24.7136). **Coastal and maritime (ADR-008 v3.1, A-02 revised — approved extent incl. maritime, no tolerance, no water exclusion):** a point on a pier at Jeddah Islamic Port and points 1 km inside the relation's sea limit off Jeddah, Dammam and Farasan → accept; points 1 km outside that limit at the same places, and a point in Bahrain's waters between the two coasts → refuse. **Land borders:** besides the vertex points, one mid-edge pair (50 m in / out along the edge normal) on the long straight Saudi–Iraq and Saudi–Jordan borders. Every fixed point is asserted against the pinned file in T-02 before the fixtures are frozen. **Every land border** (Jordan, Iraq, Kuwait, Qatar, UAE, Oman, Yemen): a point 50 m inside → accept and 50 m outside → refuse, generated with `ST_Project` from the nearest border vertex. Fixtures are regenerated from the pinned file if the source changes (e.g. a GASGI file); the T-02 two-source check is TC-085. | US-04, FR-22, R-06, A-02, ADR-008 | I | H |
| TC-039 | No location chosen → blocked with "select the location on the map" | US-04, FR-09 | E | H |

## FEAT-08 Proximity warning
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-040 | Active Street light at P; new Street light at points generated with `ST_Project` at 9.9 m and **10.0 m** (full precision) → warning lists number, name, `distanceM` (same metric as the filter); highlighted on map. Fixtures are asymmetric (lat ≠ lng scale) so a swapped coordinate order returns no match and fails the test | US-05, FR-26, ADR-008 | I, E | H |
| TC-041 | With warning shown → can save without a reason; can cancel. API: POST and PUT onto the **exact** coordinates (0 m) of a same-category asset → 201/200; `/nearby` lists it with `distanceM = 0` | US-05, Q30, Q31 | I, E | H |
| TC-042 | Tree ≤ 10 m, new Street light → no warning | US-05, Q29 | I | H |
| TC-043 | Archived Street light ≤ 10 m → no warning | US-05, R-02 | I | H |
| TC-044 | Street light at `ST_Project` 10.1 m and 11 m → no warning | US-05, R-03 | I | H |
| TC-045 | Edit asset: change location or category → check runs and never lists the asset itself | US-05, C-01 | I, E | H |

## FEAT-04 Archive (soft delete)
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-046 | Delete → confirmation names the asset; after confirm it is gone from list, map, search, dashboard | US-07, FR-14 | I, E | H |
| TC-047 | After archiving AST-000010, the next asset never gets AST-000010 | US-07, R-01 | I | H |
| TC-048 | Archived asset: `GET /assets/{id}`, `/photo`, `/thumbnail`, `PUT`, `DELETE` → 404 | US-07, FR-14, R-02, NFR-05 | I | H |

## FEAT-05 Asset details
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-049 | Admin and Viewer open details → number, name, category, status, date DD/MM/YYYY (Riyadh), notes, photo, mini map; Viewer sees no actions | US-08, FR-15 | E | H |

## FEAT-09 Interactive map
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-050 | Map opens centred on Saudi Arabia with all active assets matching current filters | US-11, FR-23 | E | H |
| TC-051 | Three statuses have distinct marker shapes + legend with text labels | US-11, FR-24 | E | H |
| TC-052 | Select marker → number, name, category, status, thumbnail, link to details | US-12, FR-25 | E | H |
| TC-053 | 10,000 active assets → map page usable ≤ 3 s (documented conditions); query plans recorded | US-11, NFR-03, NFR-04 | P | H |

## FEAT-10 Search & filter
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-054 | Part of a name or of an asset number → matching active assets | US-13, FR-27 | I | H |
| TC-055 | Arabic variants: "اشارة"→"إشارة", "مدرسه"→"مدرسة", diacritics and tatweel ignored, ى/ي, ؤ/و, ئ/ي; stored text unchanged; **digits:** searching `١٢` or `۱۲` finds the same assets as `12`, and `AST-٠٠٠٠١٢` finds AST-000012 | US-13, FR-28 | U, I | H |
| TC-056 | Latin search is case-insensitive | US-13, FR-28 | U, I | H |
| TC-057 | Category + status + date range + text combined → intersection; dates typed as `01/03/2026`, `1.3.2026`, `01-03-2026`, `01032026` or with Arabic-Indic digits are accepted; `31/02/2026` is refused with a message linked to the field; **day boundaries in Riyadh time:** an asset registered at 00:30 Riyadh time on 01/03/2026 (21:30 UTC on 28/02) is in the range `01/03/2026–01/03/2026` and not in `28/02/2026–28/02/2026` (api-contract v1.3) | US-13, FR-29 | I, E | H |
| TC-058 | List and map return the same result set for the same filters | US-13, FR-29, Q40 | I, E | H |
| TC-085 | **Boundary source check (T-02):** the pass rule (a)–(d) of **ADR-008 v3.1 §Source check** — land borders within 1 km of geoBoundaries; maritime extent present off Jeddah and Farasan; no overlap with a neighbour's land in narrow waters, with the Haql / Nuweiba / Manama points; every fixed TC-038 point on its expected side. On fail: recorded, T-02 stops, the AI Lead decides as ADR-008 says | US-04, FR-22 | A | H |
| TC-084 | **Map payload (measured):** with 10,000 active assets and no filter, the map-points response is ≤ 300 KB compressed (gzip or brotli) and the server answers in ≤ 1 s; size and time recorded in the results file. Threshold is an engineering target (ADR-006 v2.1) | US-11, FR-23, NFR-03 | P | H |
| TC-059 | 20 per page, newest registration first, stable across pages | US-13, FR-30 | I | H |
| TC-060 | 10,000 assets → search/filter ≤ 2 s (documented conditions); query plans recorded | US-13, NFR-03, NFR-04 | P | H |

## FEAT-11 Dashboard
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-061 | Total, per category and per status equal DB counts at load; archived excluded | US-14, FR-31 | I | H |
| TC-062 | **[Optional OE-03]** Selecting a count opens the assets list/map filtered accordingly | US-14, FR-31, DD-01 | E | Optional |

## FEAT-12 Language & formatting
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-063 | First visit Arabic RTL; switch to English LTR, all labels translated; choice persists after reload | US-15, FR-32 | E | H |
| TC-064 | Category names follow UI language; dates DD/MM/YYYY and times in Riyadh time; digits follow UI language, asset numbers/coordinates Latin; **Arabic plurals** for counts 0, 1, 2, 3, 11, 100 (لا توجد نتائج / نتيجة واحدة / نتيجتان / ٣ نتائج / ١١ نتيجة / ١٠٠ نتيجة); user-typed mixed Arabic/English names display in the right order (isolated) | US-15, FR-33, D-11 | U, E | H |

## Non-functional and architecture
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-065 | `<script>`/`<img onerror>` in asset name, notes, category names, user full name and username is shown as text, never executed — in lists, details, **map popups, cluster labels, proximity panel**, dialogs and toasts | NFR-05 | I, E | H |
| TC-066 | Photo and API endpoints refuse unauthenticated access; ids of other records cannot bypass roles | NFR-05 | I | H |
| TC-067 | Responses carry CSP (incl. tile host in `img-src`), `X-Content-Type-Options: nosniff`, `frame-ancestors 'none'`, `Referrer-Policy: strict-origin-when-cross-origin`; HSTS when the request host is not `localhost` (the test calls `https://geoassets.test`, because ASP.NET Core leaves localhost out of HSTS by design); cookie HttpOnly/Secure/SameSite=Strict; photo endpoints send correct Content-Type, Content-Disposition, `Cache-Control: private` | NFR-05 | I | H |
| TC-068 | Sign-in success/failure and access-denied events are logged; passwords, cookies, `Set-Cookie` and `X-XSRF-TOKEN` never logged | NFR-06 | I | H |
| TC-069 | Backup then restore into an empty environment → same assets, categories, users and photos | NFR-09 | M | H |
| TC-070 | Key flows usable at 390 px width (register, search, map, details) | NFR-01 | E | H |
| TC-071 | Keyboard only: register an asset end to end, **including choosing the photo and placing the marker (Enter)**; mobile filter sheet keeps focus inside and Esc returns focus; Enter in a dialog runs its main action; focus never falls to the page after paging, closing a dialog, **Tab/Shift+Tab out of a date filter, or "Remove photo"** (RV-AR-28); text contrast ≥ 4.5:1, control borders ≥ 3:1; touch targets ≥ 44 px on 390 px; no duplicate ids | NFR-10 | M, E | H |
| TC-072 | Smoke test on latest Chrome, Edge, Firefox, Safari (iOS): Chrome, Edge and Firefox by Playwright (branded `chrome` and `msedge` channels, Firefox) in CI; **Safari on a real iPhone** by hand (sign-in, register with photo and location, search, map) | NFR-02 | M, E | H |
| TC-073 | Fresh machine: the README run guide works with three commands — `cp .env.example .env`, `bash scripts/dev/setup`, `docker compose up --build` — and the app opens on `https://localhost:8443` | NFR-11 | M | H |
| TC-074 | Architecture rules (ADR-003 v4.0): (1) rule classes in `Features/*` and `Shared/` reference no `Microsoft.AspNetCore*` or `Npgsql*`; (2) a feature folder references no other feature folder, only `Shared/` (entities read by several features are in `Shared/Domain/`), `Data/`, `Infrastructure/`. Fails the build | ADR-003 v4.1 | A | H |
| TC-075 | Upload a JPEG with EXIF GPS, device make/model and timestamps → stored original and thumbnail contain **no** metadata; orientation preserved | NFR-07, ADR-010 | I | H |
| TC-076 | No response (any endpoint, any role) contains password hash, security stamp, session ids, file paths or exception details; production errors are ProblemDetails with a code only | NFR-05, NFR-07 | I | H |
| TC-077 | Input validation table (api-contract v1.1): invalid lat/lng (NaN, 91, -181, missing) → `INVALID_COORDINATE`; username with spaces/bidi characters, `q` > 100 chars, page 0, `from > to`, 51 category ids → `INVALID_VALUE`; `q` = `%`, `_`, `' OR 1=1 --` matched literally (no error, no extra rows) | NFR-05 | U, I | H |
| TC-078 | Session lifetime (controlled clock): idle 8 h → 401; active use beyond 12 h after sign-in → 401; **a user active every 30 min is still signed in at 7 h 59 min and at 11 h 59 min** (RV-SEC-34) | NFR-05, A-04 | I | M |
| TC-079 | CI supply-chain gates: secret scan clean, no High/Critical vulnerability in NuGet/npm/images, licence inventory contains only allowed licences (no ImageSharp-style paid licence without BO approval) | NFR-05, NFR-08, Q71 | A | H |
| TC-080 | Online only: no service worker or offline cache is registered; when the network drops, screens show the error state with Retry | NFR-12 | E | M |
| TC-081 | **Visual conformance:** every screen (AR and EN, 1366 px and 390 px, light) is captured and compared with the G2 prototype (v1.4.5) screen; differences above the threshold are listed and either fixed or accepted by the design approver with a reason | NFR-10, ADR-014, DD-01…DD-18 | E | H |

## Coverage
<!-- generated by scripts/trace/check-coverage.py --write -->
- Test cases: **85** — **82 required for system acceptance** (79 High, 3 Medium — all must pass, LIFECYCLE §2) and **3 optional** (TC-035, TC-037, TC-062; they never block acceptance).
- Automated: 82; manual-only: 3 (TC-035, TC-069, TC-073).
- Acceptance criteria: 50 (2 optional); FR (excluding optional-only FR-16): 32/32 verified by a required TC; Business rules: 7/7 verified by a required TC; NFR: 12/12 verified by a required TC; Optional enhancements: 3; optional TCs: 3; required TCs: 82.
<!-- end generated -->
