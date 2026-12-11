# ADR-006 — Map library, tiles and clustering
**Status:** Proposed for G3 · **Drivers:** FR-21, FR-23–FR-25, NFR-04, NFR-08, Q20, Q22, Q25 · **Date:** 2026-12-11

## Context
The map is the core of the product (FR-21–FR-25). Tiles must be free with good Saudi coverage (Q20, Q71); ~10,000 points must stay fast (NFR-03, NFR-04); clustering is left to the engineering choice (Q25).

## Options — map library
| Option | For | Against |
|---|---|---|
| **A. Leaflet + leaflet.markercluster** | Proven in the approved prototype; light; clusters 10,000 points in the browser with chunked loading | Raster tiles only (fine here) |
| B. MapLibre GL | Vector tiles, smooth zoom | Heavier; style authoring; more than we need |
| C. Google Maps / Mapbox | Polished | Paid beyond free tiers, API keys, terms — conflicts with Q71 |

## Options — clustering
| Option | For | Against |
|---|---|---|
| **A. Client-side** (send compact points for the filtered set) | Simple; one request; 10,000 × ~25 B compressed ≈ 250 KB | Very large data (≫100k) would need change |
| B. Server-side clustering per zoom/bbox | Scales further | Complex queries and caching for no current need |

## Options — tiles
| Environment | Choice | Why |
|---|---|---|
| Development / test / demo | OpenStreetMap standard tiles with attribution | Free, good Saudi coverage; the OSM tile usage policy allows low-volume use with a valid Referer and attribution |
| Production (out of current scope, Q52) | **Recommendation:** self-host a Saudi Arabia extract as PMTiles (Protomaps, OSM data, ODbL) served by the app | Free, no third-party dependency, no heavy-use policy issue. To confirm when hosting is decided |

## Decision
Leaflet + client-side clustering; OSM tiles now; production tile source decided with hosting.

## Consequences
+ Same map code as the prototype. − A production tile decision remains open (recorded, not blocking).

## Verification
How this decision is proven in practice: TC-050–TC-053 (map behaviour and load time with 10,000 points); review-03 GIS-12 (tile and data licences, attribution).

## Changes after independent review (v1.1 · 2026-12-12)
- **Attribution on every map** including the small map on the details page (RV-GIS-11).
- **Referrer-Policy `strict-origin-when-cross-origin`** and CSP `img-src 'self' https://tile.openstreetmap.org` so OSM receives the Referer it requires (BUG-P01 must not return) (RV-GIS-11, RV-SEC-15).
- **CI and performance tests never call OSM:** E2E and T-30 use a local stub tile server (blank tiles), complying with the OSM tile usage policy (RV-GIS-11).
- Leaflet, markercluster and fonts are **bundled/self-hosted** by Vite — no third-party CDN at runtime (RV-SEC-15).
