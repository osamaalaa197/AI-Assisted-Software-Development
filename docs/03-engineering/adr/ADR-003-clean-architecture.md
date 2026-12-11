# ADR-003 — Back-end structure: Clean Architecture
**Status:** Proposed for G3 · **v2.0 supersedes v1.0** ("feature folders, EF Core used directly") · **Decided by:** participant (2026-12-11), reasons recorded below · **Drivers:** ADR-012 (scalability), ADR-013 (database independence), NFR-11 · **Date:** 2026-12-11

## Context (why v1.0 was replaced)
v1.0 optimised for the smallest codebase. The participant set two requirements that v1.0 does not meet well:
1. **The database must be replaceable** (e.g. PostgreSQL → SQL Server if the authority mandates it) without touching business rules or the API.
2. **The system must stay maintainable as it and the team grow** (ADR-012).
With EF Core used directly in controllers, database-specific code (spatial and search queries) would be spread across features. Clean Architecture puts it behind interfaces in one place.

## Options
| Option | For | Against |
|---|---|---|
| A. Feature folders, EF Core in controllers (v1.0) | Fewest files | DB-specific code spread out; swapping DB touches every feature; rules mixed with HTTP code |
| **B. Clean Architecture: Domain → Application → Infrastructure → API**, dependencies point inward | Business rules independent of DB, web and UI; DB swap = new Infrastructure project; each layer testable alone; familiar to .NET teams | More projects and files; some mapping code |
| C. Hexagonal / Onion | Same idea | Same as B with different names — B is the most widely known in .NET |

## Decision
**B. Clean Architecture**, with **vertical slices inside the Application layer** (one folder per use case) so each feature is still easy to find and build end to end.

```
src/
├─ GeoAssets.Domain/            entities, value objects, domain rules — no dependencies
│   ├─ Assets/   Asset, AssetNumber, AssetStatus, GeoPoint
│   ├─ Categories/ Category, CategoryName
│   ├─ Users/    User, Role, AdminPolicy (R-05)
│   └─ Common/   ArabicText (FR-28 normaliser), DomainError
├─ GeoAssets.Application/       use cases + ports (interfaces) — depends on Domain only
│   ├─ Assets/CreateAsset/ … CreateAssetCommand, Handler, Validator
│   ├─ Assets/SearchAssets/ … query, handler, paged result
│   ├─ Abstractions/ IAssetRepository, ICategoryRepository, IUserRepository, IUnitOfWork,
│   │                 ISpatialService (IsInsideKsa, FindNearby), IAssetSearch, IPhotoStore,
│   │                 IPasswordHasher, ICurrentUser, IClock
├─ GeoAssets.Infrastructure/    adapters not tied to the DB: file photo store, password hasher, clock
├─ GeoAssets.Persistence.PostgreSql/   EF Core + Npgsql + NetTopologySuite: DbContext, repositories,
│                                      spatial & search implementations, migrations
└─ GeoAssets.Api/               controllers, cookie auth, middleware, composition root
tests/
├─ Domain.Tests  · Application.Tests (fakes for ports) · Persistence.Tests (Testcontainers PostGIS)
├─ Api.Tests (WebApplicationFactory) · Architecture.Tests (dependency rule) · e2e (Playwright)
```

**Dependency rule** (checked by an automated architecture test, TC-074): Domain references nothing; Application references Domain; Infrastructure/Persistence reference Application; Api is the only project that references everything (composition root).

**Libraries — kept minimal and free:**
- *No MediatR / AutoMapper.* Both moved to a commercial licence in July 2025 (free only under conditions such as company revenue < US$5M) — a licence question we avoid under Q71. Handlers are plain classes resolved by the built-in DI container; mapping is explicit code.
- FluentValidation (Apache-2.0) for input validation in the Application layer.

## Consequences
+ Database, web framework and UI can change independently of the rules. + Each rule tested without a DB; each adapter tested against the real DB.
− About 30 % more files than v1.0 and some mapping code; estimates in the implementation plan include this.

## Verification
How this decision is proven in practice: TC-074 architecture test fails the build if a layer references an outer layer; review-02/07 check each PR.
