# GeoAssets — Solution Architecture
**Version 2.0 · 2026-12-11 — submitted for Gate G3** (v2.0: Clean Architecture back-end, database independence, feature-by-feature delivery; v1.1: scalability §7) · Inputs: SRS v1.0 (G1), product design v1.4 (G2) · Decisions: [adr/](adr/)

## 1. Architecture drivers
What actually shapes the design, taken from the approved requirements — not from preference.

| Driver | Source | What it forces |
|---|---|---|
| Small start, no hard cap: 50 accounts, ~10,000 active assets initially | NFR-03, Q50, Q51 | One server and one database are enough today; the design must grow to 10–100× without a rewrite (stateless instances, swappable storage, indexes) — ADR-012 |
| Spatial work: assets in view, same-category neighbours ≤ 10 m, point inside KSA | FR-22, FR-23, FR-26 | A database with real spatial types and indexes (distance in metres on the earth, polygon containment). |
| Speed: pages ≤ 3 s, search/filter ≤ 2 s at 10,000 assets | NFR-04 | Indexed search, compact map payload, compression. |
| Arabic-aware partial search | FR-27, FR-28 | A stored normalised search column + trigram index. |
| Two roles, changes effective on the next request | FR-02, FR-07, FR-08 | Server-side authorisation on every endpoint; session re-checked against the user row on each request. |
| Bilingual RTL/LTR, mobile + desktop | FR-32, NFR-01 | A single-page web app with i18n and logical CSS (already designed in the prototype). |
| Free components, no paid licences | NFR-08, Q71 | Open-source stack; free map tiles; free boundary data. |
| Runnable and testable hand-over, not enterprise production | Q52, Q70, NFR-11 | One `docker compose up` brings up everything; production hosting decisions documented, not built. |
| Team = one participant, .NET/SQL background, limited time | Q69, Q72 | Mainstream tools the participant can own and explain; few moving parts. |

## 2. The shape: one deployable application + one database
```mermaid
flowchart LR
  U[Admin / Viewer<br/>desktop & mobile browser] -->|HTTPS| APP
  subgraph APP[GeoAssets container]
    SPA[React SPA<br/>static files] 
    API[ASP.NET Core 10 Web API]
  end
  APP -->|EF Core + Npgsql| DB[(PostgreSQL 17 + PostGIS)]
  APP -->|files| PH[(Photo volume)]
  U -->|map tiles| TILES[OpenStreetMap tiles<br/>dev/test]
```
**Why this shape:** at this scale every extra service is cost without benefit. The API serves the built SPA from the same origin, so there is no CORS, the session cookie is same-site, and the hand-over is one image plus one database. (ADR-001, ADR-007)

### Container view
```mermaid
flowchart TB
  subgraph Browser
    R[React 19 + TypeScript<br/>Router · TanStack Query · i18next<br/>Leaflet + markercluster]
  end
  subgraph Server[ASP.NET Core 10 — Clean Architecture]
    direction TB
    API[GeoAssets.Api<br/>controllers · cookie auth · middleware · composition root]
    APP[GeoAssets.Application<br/>use cases · validation · ports]
    DOM[GeoAssets.Domain<br/>entities · value objects · rules]
    INF[GeoAssets.Infrastructure<br/>photo store · hasher · clock]
    PER[GeoAssets.Persistence.PostgreSql<br/>EF Core · PostGIS · pg_trgm · migrations]
    API --> APP --> DOM
    INF -.implements ports.-> APP
    PER -.implements ports.-> APP
    API --> INF
    API --> PER
  end
  R -->|JSON /api/*| API
  PER --> DB[(PostgreSQL + PostGIS)]
  INF --> V[(Photo volume)]
```
**Clean Architecture (ADR-003 v2.0):** business rules live in Domain and Application and know nothing about the database, the web or the UI. Everything database-specific (spatial queries, Arabic search index, number sequence) sits in one project, `Persistence.PostgreSql`, behind interfaces — so the database can be replaced by adding another persistence project that passes the same contract tests (ADR-013). Inside Application, each use case has its own folder (vertical slice), which keeps features easy to find and lets us deliver them one by one.

## 3. Key flows
**Register an asset (FR-09…FR-13, FR-21, FR-22, FR-26)**
1. Admin taps the map → SPA calls `GET /api/assets/nearby?lat&lng&categoryId[&excludeId]` → PostGIS `ST_DWithin(location, point, 10)` on the same category, active only → warning list (never blocks).
2. Save → `POST /api/assets` (multipart: fields + optional photo). Server validates fields, checks the point with planar `ST_Covers` against the boundary (ADR-008 v1.1), decodes and re-encodes the photo (type, size, dimensions, metadata stripped — ADR-010 v1.1), takes the next number from a DB sequence (`AST-000123`), stores the photo on the volume, returns the new asset.

**Search / filter (FR-27…FR-30, FR-23)** — the SPA keeps filters in the URL. The list calls `GET /api/assets?q&categoryIds&statuses&from&to&page` (20 per page, newest first). The map calls `GET /api/assets/points?<same filters>` which returns only `[id, lat, lng, status, categoryId]` for every match (≈ 25 bytes/asset after compression), clustered in the browser. Same filters → same result set (Q40).

**Every protected request (FR-02, FR-08)** — the encrypted auth cookie carries the user id and a **session id**. On each request the server reads the session row and the user row by primary key (never cached): the request is rejected with 401 if the session is revoked or expired (8 h idle / 12 h absolute), the user is inactive, or the security stamp changed (role change, deactivation, password reset — which also revoke all the user's sessions). Sign-out revokes the session on the server (ADR-007 v1.1). Cost: two indexed lookups per request — trivial at 50 users.

## 4. How each NFR is met
| NFR | Design response | Verified by |
|---|---|---|
| NFR-01 Responsive | Layouts from the prototype (CSS logical properties, breakpoints 820/1100 px) | E2E at 390 px and 1366 px |
| NFR-02 Browsers | Standard web platform only; no browser-specific APIs except optional camera capture | Manual pass on Chrome, Edge, Firefox, Safari (iOS) |
| NFR-03 Capacity | Indexed tables, server-side paging, compact map payload; nothing loads "all rows with photos" | Seed 10,000 assets (T-30, TC-053, TC-060) |
| NFR-04 Performance | GiST spatial index, pg_trgm GIN on search column, B-tree on filters, Brotli/Gzip compression, SPA code-splitting | Performance test T-30 with documented conditions (TC-053, TC-060) |
| NFR-05 Security | PBKDF2 password hashing; server-side session table with revocation; cookie `HttpOnly` + `Secure` + `SameSite=Strict` over HTTPS; antiforgery token on writes; deny-by-default authorisation + role policies; validation table for every input; parameterised queries; no `dangerouslySetInnerHTML`/HTML-string popups + CSP from S0; photos decoded and re-encoded (metadata stripped, size and dimension limits); rate limiting per user and IP; generic sign-in error; supply-chain gates in CI (ADR-007/010/011 v1.1) | Integration + security tests (TC set in Phase 05) |
| NFR-06 Logging | Serilog structured logs: sign-in success/failure, access denied, validation of uploads, unhandled errors (no personal data beyond username) | Log assertions in integration tests |
| NFR-07 Data protection | Only user name/username/role stored; soft-deactivation; photos behind authorised endpoint | Review + tests |
| NFR-08 Cost | All components open source; OSM tiles for dev/test; Natural Earth boundary (public domain) | ADR-006, ADR-008 |
| NFR-09 Backup | `scripts/backup` = `pg_dump` + copy of the photo volume; `scripts/restore` documented and tested once | T-31, TC-069 |
| NFR-10 Usability/a11y | Prototype components and states; shape + colour + text for status; labelled inputs, focus management | Accessibility checks in Phase 05 |
| NFR-11 Maintainability | `docker compose up --build` (one command); CI runs every test on each push | README run guide; GitHub Actions |
| NFR-12 Online only | No offline caching or sync | — |

## 5. What is deliberately *not* in the architecture
Microservices, message brokers, Redis/caching servers, a separate GIS server, server-side map clustering, SSO, background jobs, a CDN, MediatR/AutoMapper (commercial licences since 2025). Each was considered and rejected because no approved requirement needs it at this scale (see ADR "Options" sections). They remain possible later because the app is a standard ASP.NET Core + PostGIS system.

## 6. Proposals (CR-01…05) — fit, not built
None of the proposals changes this architecture. If approved they add endpoints (dashboard aggregates, viewport stats), one boundary table for regions, and front-end components. Estimates are in the [implementation plan §5](implementation-plan.md#5-optional-work-packages-for-proposals).

## 7. Scalability
Full reasoning and growth stages: [ADR-012](adr/ADR-012-scalability.md). In short:
- **Now:** one app container + one PostgreSQL, sized for 50 users / 10,000 assets with large margin.
- **Built in now so we can grow:** stateless app instances (auth in the cookie, Data Protection keys in the DB), photo storage behind an interface, an index for every query, paging everywhere, compact map payload.
- **Next steps, only when the performance test shows the need:** more app instances behind a load balancer → connection pooling and object storage → map as vector tiles generated by PostGIS + read replica.
```mermaid
flowchart LR
  subgraph Stage1[Stage 1 · now]
    A1[App] --> D1[(PostGIS)]
  end
  subgraph Stage2[Stage 2]
    LB[Load balancer] --> A2[App ×N] --> PB[PgBouncer] --> D2[(PostGIS)]
    A2 --> OS[(Object storage<br/>photos)]
  end
  subgraph Stage3[Stage 3]
    A3[App ×N] --> P[(Primary)] --> R[(Read replica<br/>search · dashboard · tiles)]
    A3 --> VT[Vector tiles ST_AsMVT + CDN]
  end
  Stage1 --> Stage2 --> Stage3
```
