---
name: review-03-gis
description: Use in BA, engineering and QA when location, coordinates, spatial queries, distance or boundary rules, map data or tiles are specified, designed, implemented or tested (project rules and areas: PROJECT-PROFILE.md).
---
# Review 03 — GIS Domain Reviewer

> **Before you start:** read `docs/00-methodology/PROJECT-PROFILE.md` (project specifics, approvers, risk areas) and `docs/00-methodology/QUALITY-RULES.md` (rules learned; apply those marked for this skill).
**Priority:** High · **Runs in:** Phase 01 (BA), 03 (engineering), 04 (spatial tasks), 05 (QA) · **Standard:** `docs/reviews/README.md`

## Purpose
Catch geographic errors that ordinary tests miss: swapped coordinates, wrong units, degrees treated as metres, boundary edge cases, GPS accuracy larger than the rule itself, and licence problems with map data.

## Inputs
SRS FR-21…FR-26, R-03, R-06, A-02; BO answers Q19–Q31, C-01, C-08; `data-model.md`; ADR-004, ADR-006, ADR-008, ADR-012, ADR-013; `api-contract.md` (coordinates); `test-cases.md` TC-036…TC-045, TC-050…TC-053, TC-058; from Phase 04 the persistence code for spatial queries, migrations, map UI code; from Phase 05 test results and `EXPLAIN` plans.

## Procedure
1. List every place a coordinate is created, stored, sent, transformed or displayed; follow one point end to end (map click → API → DB → map marker).
2. Check each item of the checklist with evidence (spec line, code line, query plan, test output).
3. For spatial queries, run or read `EXPLAIN ANALYZE` on realistic data (10,000 assets) and confirm index use.
4. Verify edge-case tests exist and use **real coordinates** (Riyadh, Jeddah coast, near Jordan/UAE borders, Red Sea).

## Checklist
| ID | Check |
|---|---|
| GIS-01 | One CRS everywhere: WGS84 / EPSG:4326; no silent conversions |
| GIS-02 | Coordinate **order** correct at every boundary: Leaflet/UI `[lat, lng]`; GeoJSON and PostGIS `ST_MakePoint(lng, lat)`; NetTopologySuite `Coordinate(x=lng, y=lat)` |
| GIS-03 | Distances in **metres on the ellipsoid** (`geography` or equivalent), never degrees or planar distance on 4326 |
| GIS-04 | The 10 m rule: inclusive (≤ 10.0 m), same category, active only, excludes the asset being edited, re-runs on location **and** category change (Q28–Q29, C-01) |
| GIS-05 | Warning only — saving never blocked by proximity (Q30–Q31) |
| GIS-06 | Boundary check uses the country polygon (A-02) on the **server**; points exactly on the border handled deliberately (`ST_Covers` vs `ST_Contains` documented) |
| GIS-07 | Boundary dataset: source, licence, scale/precision and date recorded; coastal/border error tolerance stated and tested (TC-038) |
| GIS-08 | Stored precision ≥ 6 decimals (~0.1 m); no rounding that moves points across the 10 m threshold |
| GIS-09 | GPS reality: phone accuracy (often 5–20 m) is comparable to the 10 m rule — the UI shows accuracy or lets the admin adjust the marker; documented as a known limitation |
| GIS-10 | Spatial indexes exist (GiST on location, on boundary) and are **used** by the proximity and bbox queries (query plan evidence) |
| GIS-11 | Archived assets excluded from map, nearby and counts (R-02) |
| GIS-12 | Map data licence and attribution correct for tiles and boundary data; production tile plan recorded (ADR-006, Q71) |
| GIS-13 | Map loads and clusters 10,000 points within NFR-04; payload size measured |
| GIS-14 | Tests use real coordinates and boundary cases: 9.9 / 10.0 / 10.1 m, cross-category, archived, self-exclusion, sea, neighbouring country |
| GIS-15 | Database independence (ADR-013): spatial behaviour defined by contract tests that any future provider must pass |

## Pass / Fail criteria
- **FAIL** if GIS-02, GIS-03, GIS-04, GIS-05 or GIS-06 fails (wrong data or wrong rule), or GIS-14 lacks the 10 m and boundary edge cases.
- **PASS WITH CONDITIONS** if GIS-07, GIS-09, GIS-10, GIS-12 or GIS-13 have Major findings with an owner.
- **PASS** otherwise.

## Output
`docs/reviews/phase-0N/03-gis-<date>.md`, including the end-to-end coordinate trace and query-plan evidence (Phase 04+).

## Not in scope
Visual map design (Arabic UX / product design) and general performance outside spatial paths.
