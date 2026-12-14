# GeoAssets — Solution Architecture
**Version 4.1 · 2026-12-14 — submitted for Gate G3** (v4.1: entities in `Shared/Domain/`, ADR-008 v3.1 — D-39; v4.0: one project by feature, Identity, screens converted from the prototype — D-34; v3.0: simplified Clean Architecture, sourced database and map comparison incl. Oracle and ArcGIS, front-end and repository/deployment ADRs; v2.0: Clean Architecture, feature-by-feature; v1.1: scalability §7) · Inputs: SRS v1.0 (G1), product design v1.4 (G2) · Decisions: [adr/](adr/)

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
    R[React 19 + TypeScript — feature folders + shared design system ADR-014<br/>Router · TanStack Query · i18next · Leaflet + markercluster]
  end
  subgraph Server[ASP.NET Core 10 — one project organised by feature ADR-003 v4.1]
    direction TB
    API[GeoAssets.Api<br/>Features: Assets · Proximity · Search · Map · Categories · Users · Auth · Dashboard<br/>Shared rules · Data EF Core + NetTopologySuite · Infrastructure photo store / search]
  end
  R -->|JSON /api/*| API
  API --> DB[(PostgreSQL + PostGIS)]
  API --> V[(Photo volume)]
```
**One project organised by feature (ADR-003 v4.1):** each feature folder holds its rules (plain C# classes, testable without a database), endpoints and queries; shared rules (Arabic text, KSA check, error codes) live in `Shared/`. EF Core with NetTopologySuite is the database boundary; the few database-specific parts (Arabic search index, number sequence, admin-change lock, edit-conflict token, migrations) are listed in ADR-013 v3.0 with what a change would cost. Sign-in uses ASP.NET Core Identity (ADR-007 v2.0). Repository and deployment topology: ADR-015.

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
| NFR-03 Capacity | Indexed tables, server-side paging, compact map payload; nothing loads "all rows with photos" | Seed 10,000 assets (T-15, TC-053, TC-060) |
| NFR-04 Performance | GiST spatial index, pg_trgm GIN on search column, B-tree on filters, Brotli/Gzip compression, SPA code-splitting | Performance test T-15 with documented conditions (TC-053, TC-060) |
| NFR-05 Security | PBKDF2 password hashing; server-side session table with revocation; cookie `HttpOnly` + `Secure` + `SameSite=Strict` over HTTPS; antiforgery token on writes; deny-by-default authorisation + role policies; validation table for every input; parameterised queries; no `dangerouslySetInnerHTML`/HTML-string popups + CSP from S0; photos decoded and re-encoded (metadata stripped, size and dimension limits); rate limiting per user and IP; generic sign-in error; supply-chain gates in CI (ADR-007/010/011 v1.1) | Integration + security tests (TC set in Phase 05) |
| NFR-06 Logging | Serilog structured logs: sign-in success/failure, access denied, validation of uploads, unhandled errors (no personal data beyond username) | Log assertions in integration tests |
| NFR-07 Data protection | Only user name/username/role stored; soft-deactivation; photos behind authorised endpoint | Review + tests |
| NFR-08 Cost | All components open source; OSM tiles for dev/test; boundary dataset per Q73 (ADR-008 v1.1); production tile source per Q75 (ADR-006 v2.0) | ADR-006, ADR-008 |
| NFR-09 Backup | `scripts/backup` = `pg_dump` + copy of the photo volume; `scripts/restore` documented and tested once | T-16, TC-069 |
| NFR-10 Usability/a11y | Prototype components and states; shape + colour + text for status; labelled inputs, focus management | Accessibility checks in Phase 05 |
| NFR-11 Maintainability | Three commands: `cp .env.example .env`, `bash scripts/dev/setup`, `docker compose up --build` (ADR-011); CI runs every test on each push | README run guide; GitHub Actions |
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

## 8. What is proven, what is expected, what is estimated (QR-13, BO feedback 3 §1)
| Claim | Status | Proof (source, or the task and TC that will measure it) |
|---|---|---|
| .NET 10 supported to Nov 2028; PostgreSQL/PostGIS free; GADM non-commercial only; OSM data ODbL | **Proven** (sources) | [technology research](research/2026-12-12-technology-research.md), ADR-008 v2.0 |
| Map payload stays small after compression at 10,000 assets (≈ 250 KB, **estimate**) | **Expected** | TC-084 in T-13: ≤ 300 KB compressed, ≤ 1 s; T-15 load time (TC-053) |
| Search ≤ 2 s and pages ≤ 3 s at 10,000 assets; still indexed at 100,000 | **Expected** | T-15 (TC-060, TC-053), query plans recorded |
| Inside-KSA, 10 m proximity, concurrency, transactions behave correctly | **Expected → proven only on the real database** | Integration tests on PostGIS via Testcontainers: TC-038, TC-040–TC-045, TC-017, TC-082, TC-083. Isolated unit tests of rules do **not** prove these |
| Boundary file agrees with a second source on land borders and has a plausible maritime limit | **Expected** | T-02 source check TC-085 (ADR-008 v3.1) |
| Rules can be tested without a database; features do not depend on each other | **Expected (by design)** | Enforced by the architecture test TC-074 on every build |
| Moving to SQL Server costs ≈ 27 h | **Estimate** | ADR-013 v3.0 item list; proven only if the integration suite is run on SQL Server |
| Changing the map library touches only the map module, including how points are loaded and drawn | **Expected** (no estimate claimed) | ADR-014 v2.0 |
| Two or more app instances work behind a load balancer | **Expected (by design)** | ADR-012; proven only if a 2-instance run is added to T-15 |
| The AI agent builds each task with the AI Lead only directing and reviewing; AI Lead time ≈ 7.7 h (range 6.5–9 h) against a 4–5 h target | **Estimate** (D-35, D-36) | Implementation plan §0, §0b, §4; AI Lead minutes and agent run time measured separately with release v0.1 (§7) |

