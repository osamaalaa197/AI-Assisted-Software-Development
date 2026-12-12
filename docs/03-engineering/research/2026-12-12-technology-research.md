# Technology research — database, map, platform (2026-12-12)
| Version | Date | Status |
|---|---|---|
| 1.0 | 2026-12-12 | Evidence for ADR-002, ADR-004, ADR-006, ADR-009, ADR-013 revisions (BO feedback 4.1–4.5) |

Every fact below was checked on 2026-12-12 against the source linked next to it. Vendor marketing pages are marked as such; prices are **list prices** and change. Team context from the AI Lead: the company works with **.NET, React, Oracle and SQL Server**.

## 1. Database

### 1.1 Facts
| Topic | PostgreSQL 17 + PostGIS | SQL Server 2025 | Oracle AI Database 26ai |
|---|---|---|---|
| Spatial engine | PostGIS: `geography`/`geometry`, `ST_DWithin`, `ST_Covers`, `ST_Subdivide`, `ST_Project` | `geography`/`geometry`; spatial index is used when `STDistance`, `STIntersects` or `STEquals` start a `WHERE` predicate ([Microsoft Q&A answer citing docs](https://learn.microsoft.com/en-us/answers/a/187435); [nearest neighbour](https://learn.microsoft.com/en-us/sql/relational-databases/spatial/query-spatial-data-for-nearest-neighbor)) | Oracle Spatial: all spatial features included in **all editions at no extra licence** since 2019 ([Oracle blog](https://blogs.oracle.com/database/spatial-now-included-with-all-editions-of-oracle-database); [Oracle Spatial page](https://www.oracle.com/de/database/spatial/)) |
| EF Core spatial (NetTopologySuite) | `Npgsql.EntityFrameworkCore.PostgreSQL.NetTopologySuite` | `Microsoft.EntityFrameworkCore.SqlServer.NetTopologySuite` — first-party, maps to `geography` by default ([EF Core docs](https://learn.microsoft.com/en-us/ef/core/providers/sql-server/spatial)) | `Oracle.EntityFrameworkCore.NetTopologySuite` — **"currently in preview"** in Oracle EF Core 10 ([Oracle docs](https://docs.oracle.com/en/database/oracle/oracle-database/26/odpnt/EFCore10features.html)) |
| Free edition usable in production | Yes (open source, no caps) | **Express**: free; max database **50 GB** in 2025 ([Microsoft editions](https://learn.microsoft.com/en-us/sql/sql-server/editions-and-components-of-sql-server-2025); [What's new](https://learn.microsoft.com/ar-sa/sql/sql-server/what-s-new-in-sql-server-2025)); buffer pool 1,410 MB and 1 socket / 4 cores (secondary sources, unchanged from 2022) | **Free**: 2 CPU threads, 2 GB RAM, 12 GB user data ([Oracle doc](https://docs.oracle.com/en/database/oracle/oracle-database/23/xeinl/licensing-restrictions.html)); "not supported and does not receive any patches, including security patches" ([Oracle FAQ](https://www.oracle.com/database/free/faq/)) |
| Paid edition (list) | — | Standard: $1,973 per core (2025 price list, secondary: [Brent Ozar](https://www.brentozar.com/?p=356251)); Standard 2025 limits 4 sockets / 32 cores, 256 GB buffer pool ([What's new](https://learn.microsoft.com/ar-sa/sql/sql-server/what-s-new-in-sql-server-2025)) | Standard Edition 2: $17,500 per processor (per occupied socket) or $350 per Named User Plus ([Oracle price list PDF](https://oracle.com/au/a/ocom/docs/corporate/pricing/technology-price-list-070617.pdf)) |
| Arabic-insensitive search (FR-28) | No built-in Arabic normaliser; `pg_trgm` indexes `%x%` | `Arabic_100_CI_AI` is accent-insensitive (ignores harakat; hamza forms collapse) but does **not** equate different letters such as ة/ه or ى/ي | `_AI` collations are accent- and case-insensitive ([Oracle SQL blog](https://blogs.oracle.com/sql/post/how-to-do-case-insensitive-and-accent-insensitive-search-in-oracle-database)); same letter limitation |
| Team experience | **None reported** | **Yes** | **Yes** |

**Consequence for FR-28:** no database collation implements all FR-28 rules (أ/إ/آ/ا, ة/ه, ى/ي, ؤ/و, ئ/ي, harakat, tatweel). The design therefore keeps the rules **in application code** (`ArabicText` normaliser, ADR-009) and stores a normalised `search_text` column. This works the same on all three databases, which makes the database choice independent of Arabic search. Only the *index* differs: PostgreSQL can index `LIKE '%x%'` with `pg_trgm`; SQL Server and Oracle scan the column for `%x%` — at 10,000 short strings this is expected to be well under the 2 s limit (NFR-04), to be **measured** in TC-060, not assumed.

### 1.2 Data size estimate (basis for the edition question)
10,000 assets × ~1 KB per row (text, point, search text, indexes) ≈ 10 MB; 100,000 assets ≈ 100 MB. Photos are stored on the file system, not in the database (ADR-010). The KSA boundary polygon is a few MB. **Every free edition fits by two orders of magnitude** (Express 50 GB, Oracle Free 12 GB). The limits that matter are memory/CPU and support, not size.

### 1.3 Assessment
| Criterion (weight) | PostgreSQL + PostGIS | SQL Server 2025 | Oracle |
|---|---|---|---|
| Meets FR-22/FR-26 spatial needs | ✅ richest toolset | ✅ geography + spatial index; boundary check and distance filter supported | ✅ mature Spatial |
| .NET / EF Core support (high) | ✅ mature | ✅ first-party Microsoft | ⚠️ spatial mapping in **preview** → raw SQL or preview package |
| Team experience (high) | ❌ new for the team | ✅ | ✅ |
| Cost at current scale | $0 | $0 (Express, inside limits) | $0 only with the unsupported Free edition; supported SE2 = licence cost |
| Supported free production option | ✅ community | ✅ Express is a supported, patched edition | ❌ Free gets no patches |
| Growth path | Same engine, no licence | Express → Standard (paid) | Free → SE2/EE (paid) |

**Recommendation for the AI Lead's decision:** **SQL Server 2025** (Express while the data and load fit; Standard only if HA or more memory is needed later). It matches the team's skills and has first-party EF Core spatial support, and its free edition covers the current scale. PostgreSQL + PostGIS remains the technically richest GIS option and the alternative if the company prefers no edition caps. Oracle is not recommended **for this project now** because its EF Core spatial support is in preview and its free edition is unsupported; it becomes reasonable if the company provides a licensed, supported Oracle instance.

## 2. Map: rendering library vs GIS platform
| | Leaflet | MapLibre GL JS | ArcGIS Maps SDK for JavaScript |
|---|---|---|---|
| What it is | Small open-source **map display library** (raster tiles, markers, popups) | Open-source vector-tile **display library** | Esri **SDK tied to the ArcGIS platform** (2D/3D, analysis, Esri layers) |
| Licence / account | BSD-2, no account | BSD-3, no account | Proprietary terms; needs an **ArcGIS Location Platform** account and API key to deploy ([Esri licensing](https://developers.arcgis.com/javascript/latest/guide/licensing/); [deployment](https://location.arcgis.com/help/deployment/)) |
| Basemap cost | Depends on the tile source (below) | Depends on the tile source | Basemap tiles: **2,000,000 free per month, then $0.15 per 1,000** ([Esri basemaps](https://www.esri.com/en-us/arcgis/products/arcgis-location-platform/services/basemaps-mapping)); or sessions: 1,000 free, then $4 per 1,000 |
| Fit for GeoAssets | Needs only points, clusters, a picker and a legend; no GIS analysis is required and no existing GIS must be integrated (**Q19**) | Good, more setup (styles, vector tiles) | Strong if the company already runs ArcGIS Online/Enterprise or needs Esri layers/analysis; extra account, key management and vendor terms otherwise |

**A GIS platform** (ArcGIS Online/Enterprise) stores, edits, analyses and publishes geographic data and services. **A map library** only draws a map inside our app; our own database (with its spatial functions) does the GIS work GeoAssets needs (inside-KSA check, 10 m proximity). Q19 says no existing GIS needs to be integrated, so a platform is not required.

### 2.1 Tile source (the real operating cost)
OpenStreetMap's own tile server: allowed for normal interactive use with visible attribution, a valid Referer and a stable User-Agent; **no SLA**, access "may be withdrawn at any time", and heavy or commercial users are told to use a hosted provider or their own tiles ([OSMF tile policy](https://operations.osmfoundation.org/policies/tiles/)). Therefore:
- **Development and demo:** OSM tiles (current setup, with attribution).
- **Production:** choose one before go-live (BO decision, Q71): (a) Esri basemaps through Leaflet (free up to 2 M tiles/month); (b) a commercial OSM-based provider; (c) self-hosted OSM tiles. Estimate: 50 users × 20 map views/day × ~40 tiles × 22 days ≈ 0.9 M tiles/month → **inside Esri's free tier** (estimate, to be measured in the pilot).

**Recommendation:** keep **Leaflet** (simplest fit, no account, team-neutral). It can display Esri basemaps if the company wants an SLA-backed source, so choosing Leaflet does not exclude ArcGIS content later.

## 3. Back-end platform
.NET 10 is LTS, supported until **14 November 2028**; .NET 8 and 9 reach end of support on **10 November 2026** ([.NET support policy](https://dotnet.microsoft.com/core/support/); [.NET blog](https://devblogs.microsoft.com/dotnet/dotnet-8-9-end-of-support/)). The team already works in .NET, which is the strongest argument; alternatives (Node.js/NestJS, Java/Spring Boot) were not chosen because they add a second platform for the team without a benefit this project needs.
