# Test Cases (designed before implementation)
**Version 1.0 — 2026-12-11 · Status: designed, not executed.** Written in the planning stage so every task knows its "done" criteria before code exists (process: … Tasks ➔ Design ➔ **Testing** ➔ Implementation …). Each TC traces to a user-story acceptance criterion (US) or an NFR, and to its feature (FEAT). Execution results are added in Phase 05.

**Levels:** U = unit (Domain/Application) · I = integration (API/persistence against real PostGIS) · E = end-to-end browser (Playwright) · P = performance · M = manual · A = architecture test.
**Priority:** H = must pass for release · M = should pass.

## FEAT-01 Authentication & sessions
| TC | Case (Given / When / Then, short) | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-001 | Active user, username typed in another letter case + correct password → signed in, lands on Dashboard | US-01, FR-01, C-02 | I, E | H |
| TC-002 | Correct username, password in different letter case → generic "invalid username or password" | US-01, FR-01 | I | H |
| TC-003 | Deactivated user → sign-in fails with the same generic message | US-01, R-07 | I | H |
| TC-004 | Fresh installation → initial admin from environment exists and signs in; not re-created on restart | US-01, FR-03 | I | H |
| TC-005 | Sign out → any protected page/API requires sign-in again | US-01 | E, I | H |
| TC-006 | Viewer → add/edit/delete buttons, Categories and Users menus not shown | US-02, FR-02 | E | H |
| TC-007 | Viewer calls each write endpoint directly → 403, data unchanged | US-02, FR-02 | I | H |
| TC-008 | No session → every protected endpoint returns 401 | FR-02, NFR-05 | I | H |
| TC-009 | > N failed sign-ins from one client in a minute → 429 | NFR-05 | I | M |
| TC-010 | Write request without antiforgery token → rejected | NFR-05 | I | H |

## FEAT-02 User management
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-011 | Create user (full name, unique username, role, password ≥ 8) → user can sign in | US-03, FR-04 | I, E | H |
| TC-012 | Username exists in any letter case → refused `USERNAME_TAKEN` | US-03, C-02 | I | H |
| TC-013 | Edit name, username and role → saved | US-03, FR-04 | I | H |
| TC-014 | Deactivate then reactivate → sign-in blocked then allowed; no delete endpoint exists | US-03, FR-05 | I | H |
| TC-015 | Set new password → old fails, new works | US-03, FR-06 | I | H |
| TC-016 | Admin edits own row → role and deactivate disabled in UI; server refuses with `SELF_ROLE_CHANGE` / `SELF_DEACTIVATE` | US-03, FR-07 | U, I, E | H |
| TC-017 | Change that would leave zero active admins → refused `LAST_ACTIVE_ADMIN` | FR-07, R-05 | U, I | H |
| TC-018 | User X signed in; admin deactivates X → X's next request 401 | US-03, FR-08 | I | H |
| TC-019 | User X (Admin) signed in; admin changes X to Viewer → X's next write request 403 | US-03, FR-08 | I | H |

## FEAT-06 Categories
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-020 | Add with both names → saved; missing either → `REQUIRED` | US-10, FR-17 | I, E | H |
| TC-021 | Duplicate name in the same language (EN any case; AR after normalisation) → `CATEGORY_NAME_TAKEN` | US-10, FR-17 | U, I | H |
| TC-022 | Rename → its assets show the new name | US-10, FR-17 | I | H |
| TC-023 | Delete category used by an active or an archived asset → `CATEGORY_IN_USE` with count | US-10, FR-18 | I | H |
| TC-024 | Delete unused category → removed | US-10, FR-18 | I | H |
| TC-025 | Fresh installation → Street lights, Trees, Signboards exist (AR + EN) | US-10, FR-19 | I | H |

## FEAT-03 Asset registration & editing
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-026 | Valid asset → number = next `AST-nnnnnn`, registration date = now (Riyadh display) | US-04, FR-10, FR-11 | U, I | H |
| TC-027 | Missing name / category / status / location → blocked, each field explains | US-04, FR-09 | I, E | H |
| TC-028 | Name 100 chars OK, 101 refused; notes 1,000 OK, 1,001 refused | US-04, C-05 | U, I | H |
| TC-029 | Photo that is not JPEG/PNG by content (e.g. renamed .exe/.gif as .jpg) → `PHOTO_TYPE` | US-04, FR-13, NFR-05 | U, I | H |
| TC-030 | Photo exactly 5 MB accepted; 5 MB + 1 byte → `PHOTO_SIZE` | US-04, FR-13 | I | H |
| TC-031 | Same name as another asset → allowed | US-04, C-06 | I | M |
| TC-032 | Edit name, category, status, location, notes → saved; number and registration date sent by client are ignored | US-06, FR-12 | I | H |
| TC-033 | Status change → new status in list, map points and dashboard | US-06, FR-20 | I, E | H |
| TC-034 | Replace photo; remove photo → details show new photo / "no photo" | US-06, FR-13 | I, E | H |
| TC-035 | On a phone, photo field offers the camera | US-09, FR-16 | M | M |

## FEAT-07 Location & Saudi boundary
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-036 | Tap map → marker moves; drag marker → coordinates update | US-04, FR-21 | E | H |
| TC-037 | "Use my location" with permission (mocked geolocation) → marker moves; denied → message | US-04, FR-21 | E | M |
| TC-038 | Points in Riyadh, Jeddah, Dammam accepted; points in the Red Sea, Jordan, UAE refused `OUTSIDE_KSA` — sent **directly to the API, bypassing the UI**, to prove the server enforces the rule | US-04, FR-22, A-02 | I | H |
| TC-039 | No location chosen → blocked with "select the location on the map" | US-04, FR-09 | E | H |

## FEAT-08 Proximity warning
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-040 | Active Street light at P; new Street light 9.9 m and 10.0 m away → warning lists number, name, distance; highlighted on map | US-05, FR-26 | I, E | H |
| TC-041 | With warning shown → can save without a reason; can cancel | US-05, Q30, Q31 | E | H |
| TC-042 | Tree ≤ 10 m, new Street light → no warning | US-05, Q29 | I | H |
| TC-043 | Archived Street light ≤ 10 m → no warning | US-05, R-02 | I | H |
| TC-044 | Street light 10.1 m and 11 m away → no warning | US-05, R-03 | I | H |
| TC-045 | Edit asset: change location or category → check runs and never lists the asset itself | US-05, C-01 | I, E | H |

## FEAT-04 Archive (soft delete)
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-046 | Delete → confirmation names the asset; after confirm it is gone from list, map, search, dashboard | US-07, FR-14 | I, E | H |
| TC-047 | After archiving AST-000010, the next asset never gets AST-000010 | US-07, R-01 | I | H |
| TC-048 | Opening an archived asset by id → 404 | FR-14, R-02 | I | M |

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
| TC-053 | 10,000 active assets → map page usable ≤ 3 s (documented conditions) | US-11, NFR-04 | P | H |

## FEAT-10 Search & filter
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-054 | Part of a name or of an asset number → matching active assets | US-13, FR-27 | I | H |
| TC-055 | Arabic variants: "اشارة"→"إشارة", "مدرسه"→"مدرسة", diacritics and tatweel ignored, ى/ي, ؤ/و, ئ/ي; stored text unchanged | US-13, FR-28 | U, I | H |
| TC-056 | Latin search is case-insensitive | FR-28 | U, I | H |
| TC-057 | Category + status + date range + text combined → intersection | US-13, FR-29 | I | H |
| TC-058 | List and map return the same result set for the same filters | US-13, FR-29, Q40 | I, E | H |
| TC-059 | 20 per page, newest registration first, stable across pages | US-13, FR-30 | I | H |
| TC-060 | 10,000 assets → search/filter ≤ 2 s (documented conditions) | US-13, NFR-04 | P | H |

## FEAT-11 Dashboard
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-061 | Total, per category and per status equal DB counts at load; archived excluded | US-14, FR-31 | I | H |
| TC-062 | Selecting a count opens the assets list/map filtered accordingly | FR-31, DD-01 | E | M |

## FEAT-12 Language & formatting
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-063 | First visit Arabic RTL; switch to English LTR, all labels translated; choice persists after reload | US-15, FR-32 | E | H |
| TC-064 | Category names follow UI language; dates DD/MM/YYYY Riyadh time; digits follow UI language, asset numbers/coordinates Latin | US-15, FR-33, D-11 | U, E | H |

## Non-functional and architecture
| TC | Case | Trace | Lvl | Pri |
|---|---|---|---|---|
| TC-065 | `<script>` in asset name/notes/category name is shown as text, never executed | NFR-05 | I, E | H |
| TC-066 | Photo and API endpoints refuse unauthenticated access; ids of other records cannot bypass roles | NFR-05 | I | H |
| TC-067 | Responses carry security headers (CSP, X-Content-Type-Options, frame-ancestors); cookie HttpOnly/Secure/SameSite | NFR-05 | I | H |
| TC-068 | Sign-in success/failure and access-denied events are logged; passwords never logged | NFR-06 | I | H |
| TC-069 | Backup then restore into an empty environment → same assets, categories, users and photos | NFR-09 | M | H |
| TC-070 | Key flows usable at 390 px width (register, search, map, details) | NFR-01 | E | H |
| TC-071 | Register an asset using keyboard only; contrast ≥ 4.5:1 on text | NFR-10 | M | M |
| TC-072 | Smoke test on latest Chrome, Edge, Firefox, Safari (iOS) | NFR-02 | M | H |
| TC-073 | Fresh machine: README run guide works with `docker compose up --build` | NFR-11 | M | H |
| TC-074 | Dependency rule: Domain → nothing; Application → Domain; adapters → Application; only Api references all | ADR-003 | A | H |

## Coverage
- 15/15 user stories and 33/33 FRs have ≥ 1 TC (see traceability matrix).
- 74 test cases: 67 High, 7 Medium. 69 automated (U/I/E/P/A), 5 manual-only (TC-035, TC-069, TC-071, TC-072, TC-073).
