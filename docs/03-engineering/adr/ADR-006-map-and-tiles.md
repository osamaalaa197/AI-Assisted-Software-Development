# ADR-006 — Map library, tiles and clustering
**Status:** Proposed for G3 · **v2.2 (2026-12-14)**: CSP details fixed for the build (D-39) · **v2.1 (2026-12-13)**: tile source for the trial decided by the AI Lead (Q75 answered: our responsibility, nothing paid without approval, enterprise production out of scope); map payload size marked as expected until measured · v2.0 (2026-12-12): ArcGIS compared, map library vs GIS platform explained, tile costs and terms sourced (BO feedback 4.4) · **Evidence:** [technology research §2](../research/2026-12-12-technology-research.md) · **Drivers:** FR-21, FR-23–FR-25, NFR-04, NFR-08, Q20, Q22, Q25 · **Date:** 2026-12-11

## Context
The map is the core of the product (FR-21–FR-25). Tiles must be free with good Saudi coverage (Q20, Q71); ~10,000 points must stay fast (NFR-03, NFR-04); clustering is left to the engineering choice (Q25).

## Options — map library
| Option | For | Against |
|---|---|---|
| **A. Leaflet + leaflet.markercluster** | Proven in the G2 prototype (v1.4.4); light; clusters 10,000 points in the browser with chunked loading | Raster tiles only (fine here) |
| B. MapLibre GL | Vector tiles, smooth zoom | Heavier; style authoring; more than we need |
| C. Google Maps / Mapbox | Polished | Paid beyond free tiers, API keys, terms — conflicts with Q71 |
| D. ArcGIS Maps SDK for JavaScript | Rich 2D/3D, analysis widgets, direct use of Esri layers; strong if the company runs ArcGIS Online/Enterprise | Proprietary terms; needs an ArcGIS Location Platform account + API key; basemaps free up to 2 M tiles/month then $0.15 per 1,000; larger bundle; capabilities GeoAssets does not need (Q19: no GIS integration required) |

## Options — clustering
| Option | For | Against |
|---|---|---|
| **A. Client-side** (send compact points for the filtered set) | Simple; one request; 10,000 × ~25 B compressed ≈ 250 KB | Very large data (≫100k) would need change |
| B. Server-side clustering per zoom/bbox | Scales further | Complex queries and caching for no current need |

## Options — tiles
| Environment | Choice | Why |
|---|---|---|
| Development / test / demo / **trial (decided, Q75)** | OpenStreetMap standard tiles with attribution — **or the Esri hybrid basemap**, which the BO also allowed on 2026-12-14 (D-37), used within its free tier with attribution; the choice is a configuration value, so either can be used without code changes | Free, no account or key, good Saudi coverage; the OSM tile usage policy allows low-volume use with a valid Referer and attribution — a trial with a few users is low volume. No service guarantee: if tiles are unavailable the map shows its error state and the rest of the app keeps working |
| Enterprise production (**out of the current scope** — BO feedback 3 §5) | Not decided now. Options kept below for when hosting is planned; any paid option needs BO approval (Q71). The CSP `img-src` lists exactly the chosen tile host | Free, no third-party dependency, no heavy-use policy issue. To confirm when hosting is decided |

## Decision
Leaflet + client-side clustering; OSM standard tiles for development and the trial; an enterprise production tile source is outside the current scope.

**Proven vs expected (BO feedback 3 §1):** the map payload (points as `[id, lat, lng, status, categoryId]`, gzip/brotli) is **expected** to stay small at 10,000 assets — **not measured yet**; T-13 measures the compressed size against a 300 KB threshold (TC-084) and T-15 the load time at 10,000 and 100,000 assets (TC-053). Until then only the estimate above is given.

## Consequences
+ Same map code as the prototype. − A production tile decision remains open (recorded, not blocking).

## Verification
How this decision is proven in practice: TC-050–TC-053 (map behaviour and load time with 10,000 points); review-03 GIS-12 (tile and data licences, attribution).

## Changes after independent review (v1.1 · 2026-12-12)
- **Attribution on every map** including the small map on the details page (RV-GIS-11).
- **Referrer-Policy `strict-origin-when-cross-origin`** and CSP `img-src 'self' https://tile.openstreetmap.org` so OSM receives the Referer it requires (BUG-P01 must not return) (RV-GIS-11, RV-SEC-15).
- **CI and performance tests never call OSM:** E2E and T-15 use a local stub tile server (blank tiles), complying with the OSM tile usage policy (RV-GIS-11).
- Leaflet, markercluster and fonts are **bundled/self-hosted** by Vite — no third-party CDN at runtime (RV-SEC-15).
- **CSP details fixed for the build (2026-12-14, review-08 RV-TS-14, D-39):** `img-src 'self' data:` plus the tile hosts taken from configuration (`Map__TileUrl`, and the Esri hybrid hosts only if that basemap is configured; the local stub host in CI). `data:` is needed for the photo preview, which is read with `FileReader` as a `data:` URL (no `blob:`). `style-src 'self'` stays: Leaflet and cluster HTML use CSS classes per status, never inline `style` attributes.

## v2.0 additions (2026-12-12)
### Map library vs GIS platform
A **GIS platform** (ArcGIS Online / Enterprise, GeoServer) stores, edits, analyses and publishes geographic data and services for many applications. A **map library** (Leaflet, MapLibre, or the ArcGIS SDK used only for display) draws a map inside one application. GeoAssets' GIS work is two rules (inside KSA, within 10 m) and both run in our database (ADR-004, ADR-008). Q19 says no existing GIS must be integrated, so no platform is needed now. If the company later wants GeoAssets data in ArcGIS, PostGIS tables can be added as a layer in ArcGIS Pro/Enterprise without changing the app.

### Why Leaflet and not the ArcGIS Maps SDK
The SDK's strengths (3D, analysis, Esri content) are not requirements; its costs are an account, key management, vendor terms and a larger bundle. Leaflet can still **display Esri basemaps** (through the free tier) if the company wants an SLA-backed basemap, so the choice does not lock ArcGIS content out.

### Tiles: terms and real operating cost
| Source | Cost | Terms that matter | Use |
|---|---|---|---|
| OpenStreetMap tile server | $0 | Attribution, valid Referer, stable User-Agent, no bulk/prefetch; **no SLA, access can be withdrawn** | Development, demo, tests use a local stub |
| Esri basemaps (Location Platform) via Leaflet | $0 up to 2 M tiles/month, then $0.15 / 1,000 | Account + API key, Esri attribution | Production option (a) |
| Commercial OSM-based provider | Plan-dependent | Provider terms | Production option (b) |
| Self-hosted Saudi extract (PMTiles) | Server/storage only | ODbL attribution | Production option (c) |
**Usage estimate:** 50 users × 20 map views/day × ~40 tiles × 22 days ≈ 0.9 M tiles/month → inside the Esri free tier. Estimate only; measured during the pilot. A production source is chosen only when hosting is planned; any paid option needs BO approval (Q71).
