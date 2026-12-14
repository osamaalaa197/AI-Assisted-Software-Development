# ADR-008 — "Inside Saudi Arabia" and the 10 m proximity rule
**Status:** Proposed for G3 · **v3.1 (2026-12-14)**: extraction method pinned; pass rule rewritten for open sea vs narrow waters, one decider (review-08 RV-TS-08/09, D-39) · **v3.0 (2026-12-14)**: approved extent of the Kingdom including its maritime extent, no tolerance, no exclusion of water (BO decision, D-37) · **v2.1 (2026-12-13)**: land only, as approved A-02 says; accuracy check with a pass rule (TC-085) — gate and GIS delta reviews · **v2.0 (2026-12-13)**: boundary source chosen as an engineering decision with licence and accuracy study, no added sea tolerance (Q73, BO feedback 3 §5) · v1.1 changes are listed at the end · **Drivers:** FR-22 (C-08, A-02), FR-26 (Q28–Q31, C-01), R-03, R-06 · **Date:** 2026-12-11

## Context
Two spatial rules are approved: the location must lie inside Saudi Arabia, checked against the country polygon, not a rectangle (C-08, A-02); and same-category active assets within 10 m must raise a warning that never blocks saving, also on edit, excluding the asset itself (Q28–Q31, C-01). Both must be enforced by the **server**, because a browser check can be bypassed.

## Options — boundary
| Option | For | Against |
|---|---|---|
| **A. Country polygon in the DB, `ST_Covers(boundary, point)`** | Exact rule (A-02); one indexed query; server is the authority | Needs a boundary dataset |
| B. Bounding rectangle | Trivial | Accepts points in neighbouring countries and the sea — violates A-02 |
| C. External geocoding API | Precise | Paid/keys/network dependency (Q71) |

**Dataset — engineering decision (Q73, BO feedback 3 §5: choose a reliable, suitable source and study its accuracy and licence; no new geographic tolerance as a business rule without approval).**

| Source | Licence (proven, sourced) | Accuracy / authority | Verdict |
|---|---|---|---|
| **GASGI** (General Authority for Survey and Geospatial Information) official map with the approved international borders, announced 2023 | Not published as an open download; government use rules apply | **Authoritative** | Preferred whenever the entity provides the file; loaded by the same migration (below) |
| **OpenStreetMap** country relation of Saudi Arabia (admin_level 2), as published | ODbL 1.0: use, including commercial, with attribution "© OpenStreetMap contributors"; share-alike applies only if a derived database is published | Community-maintained, detailed coastline and ports; **agreement with a second source checked** (T-02, TC-085) | **Chosen** for now |
| geoBoundaries gbOpen ADM0 | Open, but the licence differs per country file and must be read from its metadata | Depends on the underlying source | Fallback if the OSM file fails the T-02 check |
| GADM | Free only for academic and non-commercial use; commercial use or redistribution needs permission | Detailed | **Excluded** (licence) |
| Natural Earth 1:10m | Public domain | Generalised; coastline off by hundreds of metres (RV-GIS-03) | **Excluded** (accuracy) |

**Rule applied (v3.0 — BO decision 2026-12-14, A-02 revised):** a point is inside when it lies within the **approved geographic extent of the Kingdom**: the national boundary as published by the chosen source, **including its maritime extent**. The OSM country relation follows the Kingdom's territorial-sea limit along the coast, so piers, coastal and marine structures inside the Kingdom's waters are accepted, and anything beyond that limit or in a neighbouring country is refused. **No tolerance is added and no water is excluded** — both would be business rules the BO has not approved. *(History: v1.0 named Natural Earth; v1.1 proposed a 500 m sea band; v2.0 used the relation as published; v2.1 clipped it to land; the BO decided on 2026-12-14 for the approved extent with no extra exclusion — v3.0 returns to the relation as published.)*

**Extraction (pinned, D-39 — so the maritime extent cannot be lost by a coastline-clipping tool):** Overpass API, query `[out:json][timeout:180]; relation(307584); out meta geom;`, saved unchanged as `data/boundary/osm-307584.json`; `scripts/data/build-boundary.py` assembles the polygon from **all** member ways of role `outer`/`inner` (maritime ways included) with shapely `polygonize`, and fails if a ring does not close. No land-polygon dataset and no coastline-clipping extractor is used. The relation `version` and `timestamp` (from `out meta`), the extract date, ODbL and the SHA-256 of both files go into `boundary_source`. **Second source:** geoBoundaries gbOpen ADM0 files for Saudi Arabia and its neighbours (Jordan, Iraq, Kuwait, Bahrain, Qatar, UAE, Oman, Yemen, Egypt), downloaded once in T-02 and committed in `data/boundary/geoboundaries/`, with the geoBoundaries repository commit and each SHA-256 in `data/boundary/SOURCES.md`; CI never downloads.

**Source check (T-02, TC-085, pass/fail) — the one definition; TC-085 points here.** Until GASGI provides an official file, the check measures **agreement with an independent source** and the **presence and plausibility of the maritime extent**, not absolute accuracy. Distances are metres on the ellipsoid. **Pass** =
(a) **land borders:** on every land border the OSM line and geoBoundaries SAU ADM0 are within **1 km** (largest distance per border segment);
(b) **maritime extent present (open sea):** from Jeddah 21.4858, 39.1925 and from Farasan 16.7031, 42.1167, the nearest point of the relation's boundary that lies at sea (more than 1 km from geoBoundaries land) is **12–60 km** away — a land-only polygon would give about 0–3 km; 60 km allows for straight baselines; and the point 21.4858, 39.0500 (about 10 km off Jeddah) is inside;
(c) **narrow waters (Gulf of Aqaba, Bahrain, Qatar) and neighbours:** the relation covers **no** part of a neighbour's geoBoundaries land farther than 1 km from a land border; Haql 29.2900, 34.9400 is inside, Nuweiba (Egypt) 28.9700, 34.6500 and Manama 26.2285, 50.5860 are outside. No fixed distance is required in narrow waters, because there the limit is set between the two coasts, not at 12 nautical miles;
(d) every fixed TC-038 point (the named coordinates only) lies on its expected side.
**Before the fixtures are frozen (T-02 part 3, review RV-TS-28):** the check is run once as a trial. Differences that come only from the second source are recorded, not treated as a source fault: islands whose status differs between sources (Tiran, Sanafir), a generalised neighbour coastline (Bahrain) and desert borders where geoBoundaries itself is coarse (Yemen, Oman, UAE). For those segments the land-border test uses the fixed TC-038 points instead of the 1 km distance; the list is written into `boundary_source.notes`. **Fail →** the failing item is recorded in `boundary_source.notes` and T-02 stops. **The AI Lead decides** whether the extraction or the check is wrong and has it fixed. If passing would need a different source or a change to the A-02 rule, the AI Lead sends it to the BO as a query with both maps, and T-08 does not start until he decides. The pinned files are replaced by a GASGI file with one migration and regenerated fixtures. Region boundaries (ADM1) only if CR-02/CR-04 are approved. **Only the server decides** inside/outside; the browser shows the server's answer.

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
How this decision is proven in practice: **TC-038** calls `POST` **and** `PUT /api/assets` (and `/nearby`) directly with the real coordinates listed in test-cases.md (Riyadh, Jeddah, Dammam, Farasan accepted; Red Sea, Amman, Manama, Kuwait City, Dubai and a swapped Riyadh refused; points 50 m either side of **every** land border and one exactly on a vertex). **TC-040–TC-045** use fixtures generated with `ST_Project` at 0 / 9.9 / 10.0 / 10.1 / 11 m, other category, archived and self-exclusion. Coastal fixtures: points just inside and just outside the relation's sea limit, and a point on a pier (v3.0). review-03 GIS-02…GIS-06.

## Changes after independent review (v1.1 · 2026-12-12)
Findings from `docs/reviews/phase-03/03-gis-2026-12-12.md`:
| Finding | Decision | Test |
|---|---|---|
| RV-GIS-04 geodesic edges | The boundary is stored as **`geometry(MultiPolygon, 4326)`** and checked with planar `ST_Covers(geom, point::geometry)`, so edges are straight lines in lon/lat exactly as the dataset defines them (a `geography` polygon would bend long desert borders by kilometres). It is split with `ST_Subdivide` (≤ 256 vertices per piece) with a GiST index so the check stays fast. Distances stay on `geography` (ellipsoid). | TC-038 |
| RV-GIS-08 on-border | `ST_Covers` (not `ST_Contains`) so a point exactly on the boundary is **accepted**. The browser does **no** boundary check of its own (the prototype's rectangle is dropped): on every map tap the UI calls `/assets/nearby`, which returns `insideKsa: false` (200) from the same server rule; only `POST`/`PUT` refuse with `422 OUTSIDE_KSA` — one source of truth. | TC-038 |
| RV-GIS-03 dataset | Natural Earth 1:10m is generalised (coastline error of hundreds of metres) and is **not** an "official" boundary as A-02 says. Proposed: an OpenStreetMap-derived country polygon (ODbL, detailed coastline incl. reclaimed corniches and ports) **plus a 500 m seaward tolerance** *(withdrawn in v2.0: no added tolerance)*, unless the authority provides an official boundary (e.g. from the national survey authority). **This needs a BO decision — question Q73** (bo-queries.md). Whatever is chosen is pinned in the data model with source, edition, date and SHA-256 and loaded by migration. | TC-038 |
| RV-GIS-05 GPS accuracy | The location button requests `enableHighAccuracy`, shows the fix accuracy (±N m) as a circle and text, and if accuracy is worse than 10 m warns "Location accuracy ±N m: drag the marker to the exact spot". Recorded as a known limitation: duplicate detection is only as good as the marker position. | TC-037 |
| RV-GIS-06 coordinate order | One mapper converts `GeoPoint(Latitude, Longitude)` ↔ NetTopologySuite `Point(x = Longitude, y = Latitude)`; SQL uses `ST_MakePoint(lng, lat)`; the API and map payload use explicit `lat`/`lng` names (the positional points array is `[id, lat, lng, status, categoryId]`, documented). No other code builds points. | TC-038, TC-040 (asymmetric fixtures that fail if swapped) |
| RV-GIS-07 edit | `PUT /assets/{id}` applies the same boundary rule (`422 OUTSIDE_KSA`). | TC-038 |
| RV-GIS-02 precision & ties | Coordinates are **not rounded** on input or storage (full double precision; JSON output 7 decimals ≈ 1 cm). Test fixtures are generated in the DB with `ST_Project(point::geography, d, azimuth)` at 9.9 m, 10.0 m and 10.1 m; 10.0 m must warn (inclusive). | TC-040, TC-044 |
| RV-GIS-10 distance | `distanceM = ST_Distance(location, point)` on `geography` (spheroid) — the same metric as `ST_DWithin`; rounded to 0.1 m only for display. | TC-040 |
| RV-GIS-09 indexes | Queries state `NOT is_archived` literally so the partial GiST index is used; T-15 records `EXPLAIN (ANALYZE, BUFFERS)` for the proximity and boundary queries at 10,000 assets. | TC-053, TC-060 |
| RV-GIS-12 validation | Latitude ∈ [-90, 90], longitude ∈ [-180, 180], finite numbers → otherwise `400 INVALID_COORDINATE`, before the boundary check. | TC-077 |
| RV-GIS-13 warning only | API test: POST and PUT onto the exact coordinates of a same-category asset succeed (0 m), and `/nearby` lists it with `distanceM = 0`. | TC-041 |
