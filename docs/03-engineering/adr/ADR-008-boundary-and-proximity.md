# ADR-008 — "Inside Saudi Arabia" and the 10 m proximity rule
**Status:** Proposed for G3 · **Current version: v1.1** — the body below is kept consistent with the v1.1 changes at the end · **Drivers:** FR-22 (C-08, A-02), FR-26 (Q28–Q31, C-01), R-03, R-06 · **Date:** 2026-12-11

## Context
Two spatial rules are approved: the location must lie inside Saudi Arabia, checked against the country polygon, not a rectangle (C-08, A-02); and same-category active assets within 10 m must raise a warning that never blocks saving, also on edit, excluding the asset itself (Q28–Q31, C-01). Both must be enforced by the **server**, because a browser check can be bypassed.

## Options — boundary
| Option | For | Against |
|---|---|---|
| **A. Country polygon in the DB, `ST_Covers(boundary, point)`** | Exact rule (A-02); one indexed query; server is the authority | Needs a boundary dataset |
| B. Bounding rectangle | Trivial | Accepts points in neighbouring countries and the sea — violates A-02 |
| C. External geocoding API | Precise | Paid/keys/network dependency (Q71) |

**Dataset:** decided by the BO in **Q73**. Proposal until answered: an OpenStreetMap-derived KSA polygon (ODbL, attribution) with a **500 m** seaward tolerance; an official boundary file replaces it if the BO provides one. The dataset file and its SHA-256 are pinned in the migration so tests are repeatable. *(v1.0 named Natural Earth 1:10m; rejected in v1.1 because its coastline error is hundreds of metres — RV-GIS-03.)* Region boundaries (ADM1) only if CR-02/CR-04 are approved. **Only the server decides** inside/outside; the browser shows the server's answer (no client-side rectangle — v1.1).

**Precise default until Q73 is answered (RV-GIS-17):** accepted area = `ST_Intersection(ksa_admin, ST_Buffer(ksa_land::geography, 500)::geometry)`, where `ksa_admin` is the OSM country boundary relation of Saudi Arabia (admin_level 2, which already reaches about 12 nautical miles out to sea and excludes neighbouring countries) and `ksa_land` is that relation clipped to the OSM coastline land polygons. Effect: points on land are inside; points at sea within 500 m of the Saudi coast are inside; anything outside the Saudi relation — including land of a neighbouring country — is outside, so the tolerance never crosses a land border. Both source files are pinned by SHA-256 in the migration and recorded in `boundary_source`. **Accuracy (RV-GIS-21):** PostGIS buffers a country-sized geography in Mercator, so the band would be ≈ 440–480 m; T-03 buffers the coastline piece by piece in a local metric projection and checks the band width with TC-038 fixtures.

## Options — proximity
| Option | For | Against |
|---|---|---|
| **A. `ST_DWithin(location::geography, point, 10)` with GiST index, same category, not archived, excluding self** | Metres on the ellipsoid; index-backed; exactly R-03 | — |
| B. Haversine in C# over all assets | No spatial DB | Full scan per click; duplicates rule logic |

## Decision
A + A. Locations stored as `geography(Point, 4326)` (WGS84) for distances; the boundary is stored as **`geometry(MultiPolygon, 4326)`** (see v1.1 below).

## Consequences
+ Both rules are single, testable queries. − Boundary file must be loaded by a migration (automated).

## Verification
How this decision is proven in practice: **TC-038** calls `POST` **and** `PUT /api/assets` (and `/nearby`) directly with the real coordinates listed in test-cases.md (Riyadh, Jeddah, Dammam, Farasan accepted; Red Sea, Amman, Manama, Kuwait City, Dubai and a swapped Riyadh refused; points 50 m either side of a land border and one exactly on a vertex). **TC-040–TC-045** use fixtures generated with `ST_Project` at 0 / 9.9 / 10.0 / 10.1 / 11 m, other category, archived and self-exclusion. Coastal fixtures follow the Q73 answer. review-03 GIS-02…GIS-06.

## Changes after independent review (v1.1 · 2026-12-12)
Findings from `docs/reviews/phase-03/03-gis-2026-12-12.md`:
| Finding | Decision | Test |
|---|---|---|
| RV-GIS-04 geodesic edges | The boundary is stored as **`geometry(MultiPolygon, 4326)`** and checked with planar `ST_Covers(geom, point::geometry)`, so edges are straight lines in lon/lat exactly as the dataset defines them (a `geography` polygon would bend long desert borders by kilometres). It is split with `ST_Subdivide` (≤ 256 vertices per piece) with a GiST index so the check stays fast. Distances stay on `geography` (ellipsoid). | TC-038 |
| RV-GIS-08 on-border | `ST_Covers` (not `ST_Contains`) so a point exactly on the boundary is **accepted**. The browser does **no** boundary check of its own (the prototype's rectangle is dropped): on every map tap the UI calls `/assets/nearby`, which returns `OUTSIDE_KSA` from the same server rule — one source of truth. | TC-038 |
| RV-GIS-03 dataset | Natural Earth 1:10m is generalised (coastline error of hundreds of metres) and is **not** an "official" boundary as A-02 says. Proposed: an OpenStreetMap-derived country polygon (ODbL, detailed coastline incl. reclaimed corniches and ports) **plus a 500 m seaward tolerance**, unless the authority provides an official boundary (e.g. from the national survey authority). **This needs a BO decision — question Q73** (bo-queries.md). Whatever is chosen is pinned in the data model with source, edition, date and SHA-256 and loaded by migration. | TC-038 |
| RV-GIS-05 GPS accuracy | The location button requests `enableHighAccuracy`, shows the fix accuracy (±N m) as a circle and text, and if accuracy is worse than 10 m warns "Location accuracy ±N m: drag the marker to the exact spot". Recorded as a known limitation: duplicate detection is only as good as the marker position. | TC-037 |
| RV-GIS-06 coordinate order | One mapper converts `GeoPoint(Latitude, Longitude)` ↔ NetTopologySuite `Point(x = Longitude, y = Latitude)`; SQL uses `ST_MakePoint(lng, lat)`; the API and map payload use explicit `lat`/`lng` names (the positional points array is `[id, lat, lng, status, categoryId]`, documented). No other code builds points. | TC-038, TC-040 (asymmetric fixtures that fail if swapped) |
| RV-GIS-07 edit | `PUT /assets/{id}` applies the same boundary rule (`422 OUTSIDE_KSA`). | TC-038 |
| RV-GIS-02 precision & ties | Coordinates are **not rounded** on input or storage (full double precision; JSON output 7 decimals ≈ 1 cm). Test fixtures are generated in the DB with `ST_Project(point::geography, d, azimuth)` at 9.9 m, 10.0 m and 10.1 m; 10.0 m must warn (inclusive). | TC-040, TC-044 |
| RV-GIS-10 distance | `distanceM = ST_Distance(location, point)` on `geography` (spheroid) — the same metric as `ST_DWithin`; rounded to 0.1 m only for display. | TC-040 |
| RV-GIS-09 indexes | Queries state `NOT is_archived` literally so the partial GiST index is used; T-30 records `EXPLAIN (ANALYZE, BUFFERS)` for the proximity and boundary queries at 10,000 assets. | TC-053, TC-060 |
| RV-GIS-12 validation | Latitude ∈ [-90, 90], longitude ∈ [-180, 180], finite numbers → otherwise `400 INVALID_COORDINATE`, before the boundary check. | TC-077 |
| RV-GIS-13 warning only | API test: POST and PUT onto the exact coordinates of a same-category asset succeed (0 m), and `/nearby` lists it with `distanceM = 0`. | TC-041 |
