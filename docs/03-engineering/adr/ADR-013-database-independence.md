# ADR-013 — Database independence: what is portable and what is not
**Status:** Proposed for G3 · **v3.0 (2026-12-13)**: one-project structure (ADR-003 v4.0); spatial queries through EF Core + NetTopologySuite; every figure marked proven or estimated · v2.0 (2026-12-12) superseded v1.x (separate persistence project per database + provider contract-test suite) · **Drivers:** ADR-003 v4.0, ADR-004 v3.0 · **Decided by:** Osama Alaa (AI Lead)

## Context
The company also runs SQL Server and Oracle, so a later move must stay possible. v1.x prepared for it with a second-provider structure and a contract suite **before any second database existed** — cost now for a benefit that may never come. The BO asked how independence is guaranteed *in practice* and what the "2–3 days" estimate was based on. Honest answer: it had no written basis. This version replaces it with a per-area analysis.

## Decision
1. Plain CRUD goes through EF Core (portable by the provider).
2. Spatial queries are written with NetTopologySuite types and methods, which the EF Core providers for PostgreSQL and SQL Server both translate to their own spatial SQL. Everything that is **not** portable is kept in a small number of named places, listed below (`Infrastructure/`, `Data/`, one query in `Features/Users`).
3. No second provider and no separate contract suite now. The **existing integration tests** (Testcontainers) are the acceptance test for any future provider: a new provider is done when they pass unchanged.

## Area by area
| Area | Today (PostgreSQL) | Isolated in | Portable? | What a move to SQL Server / Oracle needs |
|---|---|---|---|---|
| **Spatial queries** (inside KSA, within 10 m) | `ST_Covers` on subdivided boundary, `ST_DWithin` on `geography` | NTS queries in `Features/Assets` and `Features/Proximity` (EF translates) | ⚠️ query portable; types and edge semantics differ | Map the types: boundary on SQL Server **`geometry`** with `STIntersects` (planar, same straight edges as today — not `geography`, whose edges are great-circle curves) and distance on `geography` with `STDistance`; on Oracle `SDO_RELATE` / `SDO_WITHIN_DISTANCE`; re-load the boundary in the new format; re-validate the 0 / 9.9 / 10.0 / 10.1 m fixtures |
| **Arabic search** | Normalised `search_text` column filled by `Shared/ArabicText`, `pg_trgm` index | `IAssetSearch` implementation | ✅ rules · ❌ index | Rules move unchanged (plain C# in `Shared/`). Replace the trigram index by a plain `LIKE` scan (or full-text); **measure** TC-060 again |
| **Asset number** | Database `SEQUENCE` | EF mapping + 1 method | ✅ mostly | Both SQL Server and Oracle have sequences; change the mapping |
| **Transactions & concurrency** | EF transactions; `pg_advisory_xact_lock` for "last active admin" (ADR-007) | one locked query in `Features/Users` | ⚠️ lock is DB-specific | `sp_getapplock` (SQL Server) / `DBMS_LOCK` (Oracle); re-run TC-017 concurrency test |
| **Edit conflicts** | `xmin` as EF concurrency token (TC-082) | `Data/` configuration | ⚠️ | SQL Server `rowversion`, Oracle a version column; one mapping line |
| **Sessions table, Data Protection keys** | Ordinary tables | EF | ✅ | — |
| **Migrations** | EF Core migrations for Npgsql | `Data/` | ❌ per provider | Generate a new migration set for the new provider |
| **Data migration** (existing data) | — | — | ❌ | Export/import script incl. geometry conversion (WKB/WKT) and sequence restart above the highest number (R-01) |
| **Indexes & performance** | GiST (spatial), GIN (trigram), B-tree | Migrations | ❌ | Spatial index on the new type; re-run TC-053/TC-060 and tune |

## Estimate for a move to SQL Server — basis (**estimate, not proven**: no move has been done; BO feedback 3 §1; hands-on hours if done by hand — with the AI agent of plan v5.0 the AI Lead's own time would be much lower, not estimated)
| Work item | Hours |
|---|---|
| Provider switch, mapping review, new migration set | 3 |
| Spatial: type mapping (`geometry` boundary, `geography` distance), boundary re-load, check the translated SQL | 3 |
| `IAssetSearch` without trigram + performance check | 2 |
| Sequence and admin lock | 2 |
| Run and fix integration tests + E2E | 5 |
| Data migration script with geometry conversion, tested once | 6 |
| Performance re-run (TC-053/060) and index tuning | 3 |
| Run/backup scripts and guide for the new DB | 3 |
| **Total** | **≈ 27 h ≈ 3.5 working days** |
**Includes:** code, tests, one rehearsed data migration. **Excludes:** licences, provisioning the production server, DBA hardening, the production cut-over window, re-approval. Oracle: add ≈ 1 day because its EF Core spatial mapping is in preview (raw SQL likely). The estimate is a reasoned list, not experience-based; its accuracy is checked if a move ever happens.

## Consequences
+ The places that would change are named and counted (≈ 6 methods, migrations, one script). + No code written now for a database we don't use.
− A move is **not** free; ≈ 3.5 days plus operations work, as listed.

## Verification
Architecture test TC-074 (rule classes reference no provider); the integration tests cover every row of the table above. **What would prove the estimate:** running the integration suite against SQL Server — not planned, because no move is requested (Q76).
