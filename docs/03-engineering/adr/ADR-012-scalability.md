# ADR-012 — Scalability: start simple, grow without a rewrite
**Status:** Proposed for G3 · **Decision owner:** Osama Alaa (AI Lead) — AI proposal, confirmed by the AI Lead when the G3 pack is sent (RV-GT-21) · **v2.0 (2026-12-12)**: basis of the stages, proven vs expected, limits and how they are measured (BO feedback §5) · **Requested by:** AI Lead (2026-12-11) · **Drivers:** NFR-03 (no hard upper limit, Q51), NFR-04, Q50 · **Date:** 2026-12-11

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
| **Feature folders in a simplified Clean Architecture** (ADR-003 v3.0) | A busy feature can be split out later if ever justified |
| **Framework-neutral API + OpenAPI** | Mobile app or other clients can be added |
| Response compression, HTTP caching for static files | Lower bandwidth per user |

## Growth path (what to do when, measured by the T-15 performance test)
| Stage | Size | Action | Change to code |
|---|---|---|---|
| 1 (now) | ≤ 50 users, ≤ 50k assets | 1 app container + 1 PostgreSQL | — |
| 2 | ~500 users, ~100k–500k assets | 2+ app instances behind a load balancer; PgBouncer connection pooling; photos to object storage; dashboard counts cached 30–60 s | Config + `IPhotoStore` implementation |
| 3 | thousands of users, millions of assets | Map points served as **vector tiles from PostGIS (`ST_AsMVT`)** or server-side clustering by zoom/bbox instead of sending all points; PostgreSQL read replica for search/dashboard; tile CDN | Replace one endpoint + map data source |
| 4 | multi-authority / national | Partition assets by region; consider splitting search or tiles into separate services | Targeted refactor of one module |

## Verification
T-15 seeds 10,000 assets (NFR-04) **and** a stretch run with 100,000 assets to show where stage 2 begins; results recorded in Phase 05.

## Consequences
+ Day-one system stays small and cheap. + Every scaling step is known, measured and local. − Stage 3 requires real map-endpoint work (planned, not hidden).

## v2.0 additions (2026-12-12)
### Basis of the stage sizes
Stage 1 is the BO's own figures (Q50: 50 accounts; Q51: 10,000 assets initially). Stages 2–4 are **design assumptions**, not forecasts from the business: they mark the points where a single resource is expected to become the bottleneck (one app instance's memory/threads, one database's connections and memory, sending every point to the browser). No usage forecast exists; the BO is asked for one only if growth becomes likely.

### Proven by test vs expected from the design
| Capability | Proven how | Status before Phase 04 |
|---|---|---|
| 10,000 assets: pages ≤ 3 s, search ≤ 2 s (NFR-04) | TC-053, TC-060 under documented conditions | **To be proven** in S10 |
| 100,000 assets: same queries stay indexed | Stretch run in T-15, query plans recorded | To be measured; result decides where stage 2 begins |
| 2+ app instances behind a load balancer | No in-memory state (sessions and keys in the DB) — **design**; proven only if a 2-instance run is added to T-15 (optional, +2 h) | Expected |
| Photos shared by several instances | `IPhotoStore` interface; a second implementation (object storage) is needed | Expected — needs code (1 class + config) |
| Millions of points on the map | Vector tiles / server clustering | Expected — needs development (stage 3) |

### What works without code changes vs what needs development
- **No code change:** more CPU/RAM for the app or database; more assets up to the measured limit; more users up to the measured limit; a second app instance **if** photos are on shared storage.
- **Small, local change:** object storage for photos (new `IPhotoStore`), connection pooling (PgBouncer, configuration), caching dashboard counts.
- **Real development:** map tiles/clustering on the server (stage 3), region partitioning (stage 4), new integrations (each through a new port + endpoint, ADR-003 "adding a feature").

### Several instances and shared files
Sessions, antiforgery and Data Protection keys are already in the database, so any instance can serve any request. Photos are the only per-instance state: before running a second instance, switch `IPhotoStore` to shared storage (S3-compatible such as MinIO, or a network share). Backups then cover database + bucket (NFR-09).

### Growing geographic data
Points stay small (one `geography` point per asset, GiST index). Growth risks are (1) sending all map points to the browser — limited today by filters, solved at stage 3 by server tiles/clusters; (2) the boundary polygon — subdivided once (`ST_Subdivide`) so each check touches a few small pieces regardless of asset count.

### Adding features, permissions and integrations
Features: ADR-003 "adding a feature". Permissions: the role matrix is one policy class + endpoint attributes; a new role = new enum value + policy rows + tests in the role-matrix test (TC-007). Integrations: a port in Core and an adapter in Infrastructure, never direct calls from use cases.

### Limits of this architecture and how we will know we are reaching them
| Signal (from logs/metrics in production) | Threshold that triggers the next stage |
|---|---|
| p95 response time of search/map endpoints | > 1.5 s (75 % of the NFR-04 budget) |
| Database CPU / connections in use | > 70 % sustained / pool exhausted |
| App memory per instance | > 75 % of the container limit |
| Map payload size | > 2 MB per request |
Until monitoring exists, the T-15 performance run is the measurement; its results are recorded in Phase 05.
