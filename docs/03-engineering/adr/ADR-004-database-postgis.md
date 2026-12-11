# ADR-004 — Database: PostgreSQL 17 + PostGIS
**Status:** Proposed for G3 · **Drivers:** FR-22, FR-23, FR-26, NFR-04, NFR-08, Q19, Q71

## Context
We need distance in metres on the earth's surface (≤ 10 m), "point inside a country polygon", fast filtering of 10,000+ points, and Arabic partial search. Zero licence cost. Possible later GIS integration (Q19 says not now).

## Options
| Option | For | Against |
|---|---|---|
| **A. PostgreSQL + PostGIS** | The open standard for spatial data: `geography` type, `ST_DWithin`, `ST_Covers`, GiST index; `pg_trgm` for partial search; free with no edition limits; light Docker image; read natively by QGIS/ArcGIS if GIS integration comes later | Participant knows SQL Server better (SQL is similar; EF Core hides most differences) |
| B. SQL Server (Express/Developer) | Familiar (SSMS installed); `geography` + spatial index | Express is free but capped (10 GB DB, 1 socket/4 cores); Developer edition **not licensed for production**; heavier container; no trigram index — partial Arabic search would need full scans or full-text workarounds |
| C. SQLite + SpatiaLite | Zero setup | Weak concurrency, extension loading friction on Windows, poor fit for a multi-user server |

## Decision
**A. PostgreSQL 17 + PostGIS 3.5** (`postgis/postgis` image), accessed through EF Core + Npgsql + NetTopologySuite.

## Consequences
+ Spatial rules are one SQL predicate each, indexed. + No licence decision needed for production (Q71). − Participant learns pgAdmin/psql basics (small). EF Core keeps a later switch to SQL Server possible if the authority requires it.
