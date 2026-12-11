# ADR-012 — Scalability: start simple, grow without a rewrite
**Status:** Proposed for G3 · **Requested by:** participant (2026-12-11) · **Drivers:** NFR-03 (no hard upper limit, Q51), NFR-04, Q50 · **Date:** 2026-12-11

## Context
Today: 50 accounts, ~10,000 assets. Q51 says this is the *initial* size, not a ceiling. "Scalable" here means: **the same design handles 10× and 100× by adding resources or swapping one component, without rewriting the application.** Building for 100× on day one (microservices, queues, caches) would add cost and risk with no user today (CLAUDE.md simplicity rule) — so we build the cheap enablers now and document the next steps.

## Options
| Option | For | Against |
|---|---|---|
| A. Build for 100× now (microservices, caches, queues, tile server) | Ready for any load | Cost and complexity with no current user; slower delivery (Q69) |
| **B. Simple start + cheap enablers + documented growth path** | Small system today; each scaling step known and local | Stage 3 needs real work when reached |
| C. Simple start, no enablers | Fastest now | Later growth may force a rewrite (sessions in memory, files on one disk) |

## Decision
**B.**

### Built in from day one (cheap, no extra infrastructure)
| Enabler | Why it matters later |
|---|---|
| **Stateless app instances**: no in-memory sessions; sessions in a DB table (ADR-007 v1.1) readable by every instance; Data Protection keys stored in the DB, encrypted | Run 2…N instances behind a load balancer with no code change |
| **Photo storage behind one interface** (`IPhotoStore`: local folder now) | Swap to S3-compatible/MinIO/Azure Blob when instances > 1 |
| **Indexes for every query path** (GiST spatial, trigram search, filter/order B-trees) | Query time grows slowly with data |
| **Server-side paging** for lists; **compact map payload** (5 numbers per asset) | No endpoint ever returns "everything with details" |
| **Feature-folder modular monolith** (ADR-003) | A busy feature can be split out later if ever justified |
| **Framework-neutral API + OpenAPI** | Mobile app or other clients can be added |
| Response compression, HTTP caching for static files | Lower bandwidth per user |

## Growth path (what to do when, measured by the T-30 performance test)
| Stage | Size | Action | Change to code |
|---|---|---|---|
| 1 (now) | ≤ 50 users, ≤ 50k assets | 1 app container + 1 PostgreSQL | — |
| 2 | ~500 users, ~100k–500k assets | 2+ app instances behind a load balancer; PgBouncer connection pooling; photos to object storage; dashboard counts cached 30–60 s | Config + `IPhotoStore` implementation |
| 3 | thousands of users, millions of assets | Map points served as **vector tiles from PostGIS (`ST_AsMVT`)** or server-side clustering by zoom/bbox instead of sending all points; PostgreSQL read replica for search/dashboard; tile CDN | Replace one endpoint + map data source |
| 4 | multi-authority / national | Partition assets by region; consider splitting search or tiles into separate services | Targeted refactor of one module |

## Verification
T-30 seeds 10,000 assets (NFR-04) **and** a stretch run with 100,000 assets to show where stage 2 begins; results recorded in Phase 05.

## Consequences
+ Day-one system stays small and cheap. + Every scaling step is known, measured and local. − Stage 3 requires real map-endpoint work (planned, not hidden).
