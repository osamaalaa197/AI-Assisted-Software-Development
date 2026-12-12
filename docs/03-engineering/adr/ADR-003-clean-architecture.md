# ADR-003 — Back-end structure: simplified Clean Architecture
**Status:** Proposed for G3 · **v3.0 (2026-12-12)** supersedes v2.0 (five projects, full provider independence) · **Decided by:** Osama Alaa (AI Lead), 2026-12-12, after the BO asked whether the same goals can be reached more simply · **Drivers:** NFR-11, ADR-012, ADR-013 · **Date:** 2026-12-12

## Context
The goals are: business rules that can be tested without a database, a database that can be replaced if the company requires it, and code that new features and new developers can find their way in. v2.0 reached these with five projects, a port for every repository and a provider contract-test suite for a second database that does not exist. For a system of ~30 endpoints and 6 tables that is more structure than the goals need.

## Options
| Option | How it works | For | Against |
|---|---|---|---|
| **Layered (3-tier)** | UI → Business layer → Data layer; the business layer **depends on** the data layer | Familiar, few files | Rules depend on EF/SQL details; testing a rule needs a database; changing the DB touches the business layer |
| **Clean Architecture, full (v2.0)** | Domain ← Application ← Infrastructure/Persistence ← Api; everything outside behind interfaces | Strong separation; DB swap fully bounded | 5 projects, many interfaces and mapping classes; contract suite for a hypothetical second DB |
| **Clean Architecture, simplified (chosen)** | Same inward dependency rule, **3 projects**; ports only where an implementation really varies | Keeps the benefits that matter here; fewer files | Discipline needed (an architecture test enforces it) |
| **Vertical Slice only** | Each feature owns its endpoint + data access; no layers | Fastest per feature | Shared rules (KSA, proximity, Arabic search) get copied; DB code spreads across features |

## Decision
**Simplified Clean Architecture: 3 projects, feature folders inside, dependencies point inward.**
```
src/
├─ GeoAssets.Core/            business rules + use cases — NO reference to EF Core, ASP.NET or PostgreSQL
│   ├─ Assets/        Asset, AssetNumber, AssetStatus, GeoPoint, CreateAsset, EditAsset, ArchiveAsset, SearchAssets
│   ├─ Categories/    Category, rules R-04, use cases
│   ├─ Users/         User, Role, AdminPolicy (R-05), use cases
│   ├─ Dashboard/     counts query
│   └─ Common/        ArabicText (FR-28), Result/DomainError, ports: ISpatialService, IAssetSearch, IPhotoStore, IClock
├─ GeoAssets.Infrastructure/  EF Core DbContext + migrations, PostGIS spatial and trigram search implementations,
│                             asset-number sequence, file photo store, password hasher, session store
└─ GeoAssets.Api/             minimal-API endpoints per feature, auth, middleware, composition root, serves the SPA
tests/  Core.Tests (no DB, fast) · Infrastructure.Tests (Testcontainers PostGIS) · Api.Tests · e2e (Playwright)
```

### Responsibility of each layer
| Layer | Owns | Must not |
|---|---|---|
| **Core** | Entities and value objects with their rules (name ≤ 100, status set, admin rules), use cases (validate → apply rules → save through EF-neutral interfaces), the ports | Reference EF Core, Npgsql, ASP.NET, files, HTTP |
| **Infrastructure** | How things are stored and computed by external tools: EF Core mapping, SQL/PostGIS queries, the file store, hashing | Contain business decisions (it answers "which assets are within 10 m", Core decides what that means) |
| **Api** | HTTP: routes, auth, input/output shapes, error codes, wiring | Contain business rules |

### How business logic is kept apart from infrastructure
Rules live in Core entities and use cases. Where a rule needs the database (inside KSA, nearby assets, Arabic search, next number) Core calls a **port**; Infrastructure implements it. Ordinary reads and writes use EF Core's `DbContext` through a thin Core interface (`IAppDb`) rather than a repository per entity — the main simplification against v2.0.

### Adding a feature
1. Core: folder `Features/<Name>/` with entity changes, use case, any new port. 2. Infrastructure: mapping/migration and port implementation if needed. 3. Api: endpoint file. 4. Web: feature folder (ADR-014). 5. Tests at each level. No existing feature changes unless it shares a rule.

### Effect on maintenance and testing
Rules are tested in milliseconds without a database (Core.Tests); database behaviour is tested once, against real PostGIS (Infrastructure.Tests). A bug report points to one feature folder. **Extra cost compared with plain layered:** the ports and the mapping between Core types and EF/HTTP shapes — estimated at **≈ 6–8 h over the whole plan** (recomputed in implementation plan v3), down from the ≈ 12 h of v2.0.

### Enforcement
Architecture test (TC-074): Core must not reference `Microsoft.EntityFrameworkCore*`, `Npgsql*`, `Microsoft.AspNetCore*`; Infrastructure must not reference Api. Fails the build.

**Libraries:** no MediatR/AutoMapper (commercial licences since 2025, Q71); FluentValidation (Apache-2.0).

## Consequences
+ Same goals as v2.0 with roughly 40 % fewer projects/interfaces. + A database change stays inside Infrastructure (ADR-013 v2.0).
− Core depends on an `IAppDb` abstraction that exposes EF-style queries; a full DB swap still needs those queries to work on the new provider (EF Core handles that for plain CRUD).

## Verification
TC-074 (dependency rule), Core.Tests run without Docker, review-07 on each PR.
