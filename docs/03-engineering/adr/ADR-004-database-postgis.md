# ADR-004 — Database: PostgreSQL 17 + PostGIS
**Status:** Proposed for G3 · **v2.0 (2026-12-12)** — comparison now includes **Oracle** and the team's experience, every fact sourced · **Decided by:** Osama Alaa (AI Lead), 2026-12-12 · **AI recommendation was different** (SQL Server 2025) — both recorded below · **Drivers:** FR-22, FR-26, FR-27/28, NFR-03, NFR-04, NFR-08, Q19, Q71, ADR-012 · **Evidence:** [technology research](../research/2026-12-12-technology-research.md)

## Context
GeoAssets needs two spatial rules (inside KSA, same-category assets within 10 m), partial Arabic search, and room to grow (NFR-03: no hard upper limit). No paid item without BO approval (Q71). **The team works with .NET, React, Oracle and SQL Server; it has no PostgreSQL experience.** Estimated data: ≈ 10 MB at 10,000 assets, ≈ 100 MB at 100,000 (photos are files, ADR-010).

## Options
| Criterion | PostgreSQL 17 + PostGIS | SQL Server 2025 | Oracle AI Database 26ai |
|---|---|---|---|
| Spatial rules FR-22 / FR-26 | ✅ `ST_Covers` on a planar `geometry` boundary (straight edges in lon/lat, ADR-008) and `ST_DWithin` on `geography` for metres, GiST indexes; extra tools (`ST_Subdivide`, `ST_Project`, `ST_AsMVT`) | ✅ `geography`, spatial index used by `STDistance`/`STIntersects` | ✅ Oracle Spatial, included in all editions at no extra cost |
| EF Core spatial mapping | ✅ Npgsql + NetTopologySuite (mature) | ✅ Microsoft, first-party | ⚠️ **preview** in Oracle EF Core 10 |
| Partial search `%term%` | ✅ indexed by `pg_trgm` | Scan (no index for a leading `%`) — fine at 10k, grows linearly | Scan or Oracle Text |
| Arabic rules of FR-28 | Application normaliser (no DB does them all) | same | same |
| Free production option | ✅ no edition caps | ✅ Express 2025: 50 GB/database, ~1.4 GB buffer pool, 4 cores | ❌ Free edition: no support, **no security patches**; 2 GB RAM, 12 GB data |
| Paid step when outgrown | none | Standard ≈ $1,973 per core (list) | SE2 $17,500 per socket (list) |
| Team experience | ❌ none | ✅ | ✅ |
| Operations tooling the team knows | psql / pgAdmin / pg_dump — **to learn** | SSMS, existing backups | Existing DBA practice |

## Decision
**PostgreSQL 17 + PostGIS 3.5** through EF Core + Npgsql + NetTopologySuite.

**Why (decision owner's reasons — Osama Alaa to confirm in his own words before G3):**
1. **No licence ceiling at any size** — NFR-03 says there is no upper limit; Express's memory/CPU caps would force a paid edition at growth stage 2 (ADR-012), which needs BO approval (Q71).
2. **Indexed substring search** (`pg_trgm`) keeps FR-27 fast as data grows, where SQL Server and Oracle scan.
3. **GIS growth inside the database** (vector tiles `ST_AsMVT`, clustering) for stage 3 of ADR-012 without a separate tile server.
4. The database-specific code is kept small and behind three ports (ADR-013 v2.0), so the choice can be reversed if the company later requires SQL Server or Oracle.

**Why the AI recommended SQL Server instead:** team experience and first-party EF Core spatial support, with Express fitting today's data. That argument is valid; the decision accepts a **learning cost** in return for the four points above.

## Consequences
+ No licence decision when data or users grow. + Search and map stay indexed at 10–100× today's size.
− **New technology for the team.** Mitigation: Docker so nobody installs PostgreSQL by hand; EF Core so most code is the same as with SQL Server; the backup/restore guide (T-31) doubles as the team's operations guide. **No separate learning time is planned** — the AI Lead's decision (2026-12-12): the team's SQL experience is expected to transfer. Risk: first PostgreSQL tasks (T-03, T-14) may run over; this shows up in the S1/S4 calibration (plan §7).
− Company DBAs may not support PostgreSQL in production → **asked as an open point at G3** (hosting is outside the current task, Q53).

## Verification
TC-038, TC-040–TC-045 (spatial rules on real PostGIS), TC-055/TC-056 (search), TC-053/TC-060 (performance at 10,000 and 100,000 assets).
