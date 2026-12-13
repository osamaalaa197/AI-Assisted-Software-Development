# ADR-004 — Database: PostgreSQL 17 + PostGIS
**Status:** Proposed for G3 · **v3.0 (2026-12-13)** — decision steps made explicit (first: is a database imposed? — Q76 answered "no"), total cost of ownership added (BO feedback 3 §1, §5) · v2.0 (2026-12-12) — comparison includes **Oracle** and the team's experience, every fact sourced · **Decided by:** Osama Alaa (AI Lead), 2026-12-12 · **AI recommendation was different** (SQL Server 2025) — both recorded below · **Drivers:** FR-22, FR-26, FR-27/28, NFR-03, NFR-04, NFR-08, Q19, Q71, ADR-012 · **Evidence:** [technology research](../research/2026-12-12-technology-research.md)

## Context
GeoAssets needs two spatial rules (inside KSA, same-category assets within 10 m), partial Arabic search, and room to grow (NFR-03: no hard upper limit). No paid item without BO approval (Q71). **The team works with .NET, React, Oracle and SQL Server; it has no PostgreSQL experience.** Estimated data: ≈ 10 MB at 10,000 assets, ≈ 100 MB at 100,000 (photos are files, ADR-010).

## How the database is chosen (company practice, BO guidance 2026-12-13)
1. **First ask whether the client/entity already requires a database** (an approved standard, existing licences, a DBA team). If yes, that database is used and this ADR only records how the spatial and search needs are met on it.
2. **Only if nothing is imposed**, choose the best fit on requirements, team, operations, maintenance, cost and growth.
**For GeoAssets:** asked as Q76; the BO answered on 2026-12-13 that **no database is imposed** and the choice is ours after studying these factors. So step 2 applies.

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

### Total cost of ownership (for this system, 10k → 100k assets)
| Cost | PostgreSQL + PostGIS | SQL Server | Oracle |
|---|---|---|---|
| Licence now | 0 | 0 (Express) — or an existing company licence if one is assigned | 0 only with Free edition (no patches) — otherwise an existing company licence |
| Licence at growth (ADR-012 stage 2) | 0 | Standard per core (Express caps: 50 GB, ~1.4 GB buffer pool, 4 cores) | SE2 per socket |
| Running it | Docker image; same container in dev, test and CI | Docker image (Linux) available | Heavier image; Free edition limits |
| Maintenance / skills | **New for the team**: backup, restore, upgrades to learn (guide in T-16) | Known | Known (DBA practice) |
| Spatial + search fit | Best (indexed `%term%`, richest GIS) | Good (no index for `%term%`) | Good (EF spatial mapping in preview) |
Sources and list prices: [technology research](../research/2026-12-12-technology-research.md). **Existing company licences:** the company runs SQL Server and Oracle on other projects. Per the BO's guidance (2026-12-13), whether a licence is available is part of step 1 — does the entity require or provide a database? — and the answer for this system is "nothing imposed". **Assumption A-07:** no SQL Server/Oracle licence is assigned to this system; if one is, step 1 changes the choice and ADR-013 v3.0 lists the work.
**Learning and operations cost (estimate):** ≈ 4 h for one team member to learn backup/restore, upgrades and monitoring with the T-16 guide (pg_dump/pg_restore, Docker image upgrade, `pg_stat_statements`); day-to-day schema work is EF Core migrations, the same as with SQL Server. Not in the build time; a team cost.

## Decision
**PostgreSQL 17 + PostGIS 3.5** through EF Core + Npgsql + NetTopologySuite.

**Why PostgreSQL (step 2):** it is the best fit with nothing imposed, and it avoids licence questions and editions now and when the system grows.
1. **No licence ceiling at any size** — NFR-03 says there is no upper limit; Express's memory/CPU caps would force a paid edition at growth stage 2 (ADR-012), which needs BO approval (Q71).
2. **Indexed substring search** (`pg_trgm`) keeps FR-27 fast as data grows, where SQL Server and Oracle scan.
3. **GIS growth inside the database** (vector tiles `ST_AsMVT`, clustering) for stage 3 of ADR-012 without a separate tile server.
4. The database-specific code is kept small and in a few named places (ADR-013 v3.0), so the choice can be reversed if the company later requires SQL Server or Oracle.

**Why the AI recommended SQL Server instead:** team experience and first-party EF Core spatial support, with Express fitting today's data. That argument is valid; the decision accepts a **learning cost** in return for the four points above.

## Consequences
+ No licence decision when data or users grow. + Search and map stay indexed at 10–100× today's size.
− **New technology for the team.** Mitigation: Docker so nobody installs PostgreSQL by hand; EF Core so most code is the same as with SQL Server; the backup/restore guide (T-16) doubles as the team's operations guide. **No separate learning time is planned** — the AI Lead's decision (2026-12-12): the team's SQL experience is expected to transfer. Risk: first PostgreSQL tasks (T-02, T-08) may run over; this shows up in the measurement of release v0.1 (plan §7).
− If a future client requires SQL Server or Oracle, step 1 applies to that client and ADR-013 v3.0 lists what changes (≈ 27 h, **estimate**). Production hosting is outside the current task (Q53).

## Verification
TC-038, TC-040–TC-045 (spatial rules on real PostGIS), TC-055/TC-056 (search), TC-053/TC-060 (performance at 10,000 and 100,000 assets).
