# ADR-008 — "Inside Saudi Arabia" and the 10 m proximity rule
**Status:** Proposed for G3 · **Drivers:** FR-22 (C-08, A-02), FR-26 (Q28–Q31, C-01), R-03, R-06 · **Date:** 2026-12-11

## Context
Two spatial rules are approved: the location must lie inside Saudi Arabia, checked against the country polygon, not a rectangle (C-08, A-02); and same-category active assets within 10 m must raise a warning that never blocks saving, also on edit, excluding the asset itself (Q28–Q31, C-01). Both must be enforced by the **server**, because a browser check can be bypassed.

## Options — boundary
| Option | For | Against |
|---|---|---|
| **A. Country polygon in the DB, `ST_Covers(boundary, point)`** | Exact rule (A-02); one indexed query; server is the authority | Needs a boundary dataset |
| B. Bounding rectangle | Trivial | Accepts points in neighbouring countries and the sea — violates A-02 |
| C. External geocoding API | Precise | Paid/keys/network dependency (Q71) |

**Dataset:** Natural Earth Admin-0 1:10m — **public domain**, no attribution duty. geoBoundaries (CC BY 4.0) kept as alternative if finer coastline is needed; region boundaries (ADM1) only if CR-02/CR-04 are approved. The browser repeats a light check for instant feedback; the server decides.

## Options — proximity
| Option | For | Against |
|---|---|---|
| **A. `ST_DWithin(location::geography, point, 10)` with GiST index, same category, not archived, excluding self** | Metres on the ellipsoid; index-backed; exactly R-03 | — |
| B. Haversine in C# over all assets | No spatial DB | Full scan per click; duplicates rule logic |

## Decision
A + A. Locations stored as `geography(Point, 4326)` (WGS84).

## Consequences
+ Both rules are single, testable queries. − Boundary file must be loaded by a migration (automated).

## Verification
How this decision is proven in practice: **Server-side proof:** TC-038 calls `POST /api/assets` **directly (no UI)** with points in the Red Sea, Jordan and the UAE and expects `422 OUTSIDE_KSA`, and with Riyadh/Jeddah/Dammam points and expects success. TC-040–TC-045 cover 9.9 / 10.0 / 10.1 / 11 m, other category, archived and self-exclusion through the API. review-03 GIS-02…GIS-06.
