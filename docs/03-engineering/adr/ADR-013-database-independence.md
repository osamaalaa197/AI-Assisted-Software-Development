# ADR-013 — Database independence
**Status:** Proposed for G3 · **Requested by:** participant (2026-12-11) · **Drivers:** ADR-003 v2.0, ADR-004, ADR-012 · **Date:** 2026-12-11

## Context
PostgreSQL + PostGIS is the chosen database (ADR-004). The participant requires that it can be replaced (most likely by SQL Server) without rewriting the system. Plain CRUD is portable through EF Core; three things are **not** portable by nature: spatial queries (inside KSA, ≤ 10 m), Arabic partial search (trigram index), and the asset-number sequence.

## Options
| Option | For | Against |
|---|---|---|
| A. Use EF Core directly everywhere | Simple | Provider-specific SQL scattered; swap = hunt through the code |
| **B. Ports in Application, one persistence project per database** | Everything DB-specific lives in one project; swap = add `Persistence.SqlServer`, change one config value | Two implementations to maintain *if* a second DB is ever added |
| C. Lowest common denominator (no spatial/trigram features) | Portable | Loses the reasons we chose PostGIS; fails NFR-04 at scale |

## Decision
**B.**
- Ports in `GeoAssets.Application/Abstractions`: repositories + `ISpatialService`, `IAssetSearch`, `IAssetNumberGenerator`, `IUnitOfWork`.
- `GeoAssets.Persistence.PostgreSql` implements them (EF Core, PostGIS, pg_trgm, sequence). Its EF migrations live inside it.
- The API selects the provider by configuration: `Database:Provider = PostgreSql` (only value implemented now).
- **Provider contract tests:** one shared test suite (TC-036…TC-047, TC-054…TC-061) runs against the persistence project through Testcontainers. A future `Persistence.SqlServer` must pass the **same** suite before it can be used — this is what makes the swap safe, not just possible.
- Domain types never expose EF or NetTopologySuite types; locations are a `GeoPoint(lat, lng)` value object.

## What a swap to SQL Server would cost (estimate, not planned)
New project with DbContext mapping, `geography` spatial queries, search via full-text or normalised LIKE, a SEQUENCE for numbers, its own migrations — ≈ 2–3 days, plus running the contract suite. Domain, Application, API and UI unchanged.

## Consequences
+ Swap is bounded, estimated and testable. − Slightly more abstraction code now.

## Verification
How this decision is proven in practice: TC-074 (Domain/Application never reference EF Core or Npgsql); provider contract tests TC-036…TC-047 and TC-054…TC-061 run against `Persistence.PostgreSql` in CI.

## Changes after independent review (v1.1 · 2026-12-12)
The provider contract suite contains **only persistence-level tests** (integration tests of TC-038, TC-040–TC-048, TC-054–TC-061), not E2E/UI tests (TC-036, TC-037, TC-039 removed from it) (RV-GIS-14). It pins the semantics a second provider must reproduce: points on the boundary are inside; boundary edges are straight lines in lon/lat; distances on the ellipsoid; 10.0 m is inside the rule; the admin lock of ADR-007 v1.1; Arabic search equivalences of FR-28.
