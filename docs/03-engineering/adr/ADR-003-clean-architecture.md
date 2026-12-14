# ADR-003 — Back-end structure: one project organised by feature
**Status:** Proposed for G3 · **v4.1 (2026-12-14)**: entities that several features read live in `Shared/Domain/` so rule (2) of TC-074 can hold (review-08 RV-TS-13, D-39) · **v4.0 (2026-12-13)** supersedes v3.0 (simplified Clean Architecture, 3 projects) · **Decision owner:** Osama Alaa (AI Lead), 2026-12-13, after the BO asked whether the current architecture gives the required quality at the lowest build and maintenance cost (BO feedback 3 §3) — AI proposal accepted · **Drivers:** NFR-11, ADR-012, ADR-013 · **Date:** 2026-12-13 · File name kept so earlier links work.

## Context
The goals are unchanged: business rules testable without a database, a database that can be replaced if a client requires it, code that new people can find their way in. The system is small: ~30 endpoints, 6 tables, one main entity, 11 screens. In v3.0 every feature crossed three projects (Core → Infrastructure → Api) with a port for each outside service and mapping between them; the plan showed this as the largest single cost of the back-end (implementation plan §0a).

## Options
| Option | How it works | For | Against |
|---|---|---|---|
| **Layered (3-tier)** | UI → Business → Data; business depends on data | Familiar | Rules depend on EF/SQL details |
| **Clean Architecture, simplified (v3.0)** | 3 projects, inward dependencies, ports | Strong separation | ≈ 12 h more over the plan; most ports have one implementation and wrap what EF Core already abstracts |
| **One project by feature (chosen)** | `Features/<Name>/` holds the entity with its rules, the endpoints and the queries of that feature; shared rules in `Shared/`; EF Core is the database boundary | Fewest files per feature; a change touches one folder; rules stay plain C# classes | Needs two architecture rules (below) so features and rules stay apart |
| **Microservices / separate modules per project** | — | — | Far beyond the size of the system (ADR-001) |

## Decision
```
src/GeoAssets.Api/
├─ Features/
│   ├─ Assets/       create/edit/archive/details endpoints and queries, `/assets/nearby` inside check
│   ├─ Proximity/    FindNearby (ST_DWithin through NetTopologySuite)
│   ├─ Search/       list query, filters, paging (IAssetSearch)
│   ├─ Map/          points query
│   ├─ Categories/   rules R-04, endpoints
│   ├─ Users/        rules R-05, AdminPolicy, endpoints
│   ├─ Auth/         ASP.NET Core Identity setup, session store (ADR-007)
│   └─ Dashboard/    counts query
├─ Shared/           Domain/ (entities read by several features: Asset with number/status/text-limit rules, Category, User, GeoPoint), ArabicText (FR-28), KsaBoundary check, Result/error codes, ports: IPhotoStore, IAssetSearch, IClock
├─ Data/             AppDbContext, EF configurations, migrations, seed
└─ Infrastructure/   FilePhotoStore, PgTrigramAssetSearch, SystemClock
tests/GeoAssets.Tests/   Unit/ (rules, no DB) · Integration/ (Testcontainers PostGIS) · Architecture/
web/                     React app (ADR-014)
```

| Part | Owns | Must not |
|---|---|---|
| Entity classes in `Shared/Domain/` and rules in `Features/*` and `Shared/` | Business rules as plain C# (no EF, no HTTP) | Reference `Microsoft.AspNetCore*` or `Npgsql*` |
| Endpoints and queries in `Features/*` | HTTP shape, EF Core queries for that feature | Reach into another feature's folder (only `Shared/`, incl. `Shared/Domain/`) |
| `Data/`, `Infrastructure/` | Storage and outside tools | Contain business decisions |

**Ports kept only where an implementation really varies:** `IPhotoStore` (file system now, object storage later — ADR-012), `IAssetSearch` (pg_trgm is PostgreSQL-specific — ADR-013), `IClock` (tests). Spatial checks use NetTopologySuite through EF Core, which both PostgreSQL and SQL Server providers translate.

### Adding a feature
One folder under `Features/`, one under `web/src/features/` (ADR-014), tests next to it. Nothing else changes unless a rule is shared, and then it moves to `Shared/`.

### Enforcement (deterministic, CI)
Architecture test (TC-074): (1) rule classes do not reference ASP.NET Core or Npgsql; (2) a feature folder references no other feature folder, only `Shared/` (incl. `Shared/Domain/`), `Data/`, `Infrastructure/`. Fails the build. An entity used by one feature only may stay in its feature folder; once a second feature needs it, it moves to `Shared/Domain/`.

**Libraries:** no MediatR/AutoMapper (commercial licences since 2025, Q71); FluentValidation (Apache-2.0).

## Consequences
+ About 12 h less hands-on work (plan §0a, v4.0 unit — **estimate**), and simpler PRs for the AI agent to write and the AI Lead to review (plan v5.0), fewer files to read in every PR. + Rules are still tested in milliseconds without a database.
− The database boundary is EF Core rather than our own interfaces: a change of database needs the EF provider to translate our queries; what does not translate is listed in ADR-013 v3.0. − Feature folders must not grow shared logic silently; the architecture test and PR review guard that.

## Verification
TC-074 (both rules), unit tests run without Docker, integration tests on real PostGIS (test strategy).
