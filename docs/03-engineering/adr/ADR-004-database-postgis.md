# ADR-004 — Database: PostgreSQL 17 + PostGIS (not SQL Server)
**Status:** Proposed for G3 (v1.1 — comparison expanded at participant's request) · **Drivers:** FR-22, FR-23, FR-26, FR-27/28, NFR-04, NFR-08, Q19, Q71, ADR-012 (scalability) · **Date:** 2026-12-11

## Context
The data is small today (10,000 assets) but must grow without a rewrite (ADR-012). The hard parts are spatial (≤ 10 m, inside KSA, assets in view) and **partial** Arabic search. No paid licence without BO approval (Q71). The participant knows SQL Server best.

## Options (comparison)
| Criterion | PostgreSQL + PostGIS | SQL Server |
|---|---|---|
| Licence as the system grows | Free, **no edition limits** at any size | Express (free) in SQL Server 2025: 50 GB per database **but** max 1 socket / 4 cores and ≈ 1.4 GB buffer-pool memory per instance; beyond that → **Standard (paid per core)**. Developer edition is not allowed in production |
| 10 m proximity & inside-KSA | `geography` + `ST_DWithin` for distance; boundary as planar `geometry` + `ST_Covers` (ADR-008 v1.1); GiST index | `geography` + `STDistance` / `STIntersects`, spatial index — **equivalent** |
| Partial search `…name contains "اشار"…` (FR-27) | `pg_trgm` GIN index serves `%term%` | A B-tree index cannot serve a leading `%`; full-text search is word-based, not substring → scans as data grows |
| Scaling the map past ~100k points | PostGIS builds vector tiles in SQL (`ST_AsMVT`) and clusters in SQL (`ST_ClusterDBSCAN`) | No built-in vector tiles; would need an extra tile server |
| Future GIS integration (Q19) | Native data source for QGIS, GeoServer, ArcGIS | Supported by ArcGIS; fewer open-source GIS tools |
| Read scaling | Streaming read replicas (free) | Readable secondaries need Enterprise (Always On) |
| Team familiarity | Medium (SQL is standard; EF Core hides most differences) | **High** (SSMS installed) |
| Container | `postgis/postgis` ~ 0.5 GB, small RAM | ~1.5 GB image, ≥ 2 GB RAM recommended |

## Decision
**PostgreSQL 17 + PostGIS 3.5**, through EF Core + Npgsql + NetTopologySuite.
The decisive reasons are the three that grow with the system: **no licence ceiling**, **indexed substring search** for Arabic, and **map scaling inside the database** (`ST_AsMVT`). For spatial rules alone, SQL Server would be equally good.

## Consequences
+ No licence decision when the data or users grow (Q71). + Search and map stay fast at 10–100× today's size.
− The participant learns psql/pgAdmin basics. A later move to SQL Server is designed in: everything database-specific sits in one persistence project behind interfaces, guarded by shared contract tests (ADR-003 v2.0, ADR-013).

## Verification
How this decision is proven in practice: TC-038, TC-040–TC-045 (spatial rules on real PostGIS), TC-055/TC-056 (trigram search), TC-053/TC-060 (performance at 10,000, stretch 100,000 — T-30).
