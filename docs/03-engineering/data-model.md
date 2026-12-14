# Data Model
**Version 1.4 · 2026-12-14 · Status: submitted for Gate G3** (1.4: boundary source as published incl. maritime extent — D-37; `name_ar_norm`, `login_failures`, `data_protection_keys`, Identity mapping made explicit, photo replace order — review-08, D-39; 1.3: Identity mapping on `users`, `version` concurrency column — D-34; 1.2: `boundary_source` table for the precise default boundary — D-33; 1.1: independent-review fixes — sessions table, boundary as geometry, no created_by/updated_by, coordinate rules)

Source: SRS §6–7 (R-01…R-07), ADR-004, ADR-008, ADR-009, ADR-010. Database: PostgreSQL 17 + PostGIS. All timestamps `timestamptz` stored in UTC, shown in Riyadh time (FR-33).

```mermaid
erDiagram
  USERS ||--o{ USER_SESSIONS : "has"
  CATEGORIES ||--o{ ASSETS : "classifies"
  BOUNDARY_SOURCE ||--o{ KSA_BOUNDARY : "loads"
  USERS {
    int id PK
    text full_name
    citext username UK "case-insensitive (C-02)"
    text password_hash
    text role "ADMIN | VIEWER"
    bool is_active
    uuid security_stamp "changes on role/active/password change (FR-08)"
    timestamptz created_at
  }
  CATEGORIES {
    int id PK
    text name_ar UK "unique on normalised value"
    citext name_en UK
    timestamptz created_at
  }
  ASSETS {
    bigint id PK
    text asset_number UK "AST-000123, from sequence"
    text name "<=100"
    int category_id FK
    text status "GOOD | NEEDS_MAINTENANCE | OUT_OF_SERVICE"
    geography location "Point 4326, full double precision"
    text photo_path "nullable"
    text notes "<=1000, nullable"
    text search_text "normalised name + number"
    timestamptz registered_at
    bool is_archived
    timestamptz archived_at
    timestamptz updated_at
  }
  USER_SESSIONS {
    uuid id PK
    int user_id FK
    timestamptz created_at
    timestamptz last_seen_at
    timestamptz expires_at "absolute max 12 h"
    timestamptz revoked_at "set on sign-out / stamp change"
  }
  KSA_BOUNDARY {
    int id PK
    geometry geom "MultiPolygon 4326, subdivided pieces; source per Q73"
  }
```

## Tables
### users
ASP.NET Core Identity uses this table through a **custom user store** (`UserStore` over `AppDbContext`, implementing only `IUserStore`, `IUserPasswordStore`, `IUserSecurityStampStore`); no Identity schema is generated, so there are no tables or columns for e-mail, phone, claims, lockout, external logins or 2FA (ADR-007 v2.1, D-39). The lookup normaliser is the identity function: `citext` does the case-insensitive comparison. The role claim comes from `role` through `IUserClaimsPrincipalFactory`.

| Column | Type | Rules | Source |
|---|---|---|---|
| id | int identity | PK | |
| full_name | text | required, ≤ 100 | FR-04 |
| username | citext | required, unique (case-insensitive) | C-02 |
| password_hash | text | PBKDF2 via ASP.NET Core `PasswordHasher`; never returned by the API | NFR-05 |
| role | text | `CHECK (role IN ('ADMIN','VIEWER'))` | FR-02 |
| is_active | bool | default true; no physical delete | FR-05, NFR-07 |
| security_stamp | uuid | new value on role change, (de)activation, password set; exposed to Identity as `Guid.ToString("N")` and parsed back | FR-08 |
| created_at | timestamptz | default now() | |

### categories
| Column | Type | Rules | Source |
|---|---|---|---|
| id | int identity | PK | |
| name_ar | text | required ≤ 100; stored as typed | FR-17 |
| name_ar_norm | text | `ArabicText.Normalise(name_ar)`, written by the API on every save (built in T-06); **unique** — duplicates after normalisation → `CATEGORY_NAME_TAKEN` (TC-021) | FR-17 |
| name_en | citext | required ≤ 100; unique | FR-17 |
| created_at | timestamptz | | |
Delete: `assets.category_id` FK with `ON DELETE RESTRICT` (covers archived assets too) + friendly check in the API → R-04 / FR-18. Seed rows: Street lights, Trees, Signboards (FR-19).

### assets
| Column | Type | Rules | Source |
|---|---|---|---|
| id | bigint identity | PK | |
| asset_number | text | `'AST-' || lpad(nextval('asset_number_seq')::text, 6, '0')` on insert; unique; never updated; sequence never reused. The sequence has `MAXVALUE 999999` so it fails loudly instead of `lpad` truncating (far above A-01 volumes) | FR-10, R-01, A-01 |
| name | text | required, 1–100, duplicates allowed | FR-09, C-05, C-06 |
| category_id | int | FK → categories RESTRICT | FR-09 |
| status | text | CHECK 3 values | FR-20 |
| location | geography(Point,4326) | required; full double precision, **never rounded**; lat ∈ [-90,90], lng ∈ [-180,180]; must satisfy planar `ST_Covers(ksa_boundary.geom, location::geometry)` on POST **and** PUT | FR-21, FR-22, ADR-008 v1.1 |
| photo_path | text null | relative path on photo volume; on replace or remove the **old** file is deleted only after the transaction commits, and kept if the save fails (TC-083, D-39) | FR-13, ADR-010 |
| notes | text null | ≤ 1000 | FR-09 |
| search_text | text | normalised(name) + ' ' + lower(asset_number); maintained by the API on every save | FR-27, FR-28 |
| registered_at | timestamptz | default now(); never updated | FR-11, C-07 |
| is_archived / archived_at | bool / timestamptz | soft delete | FR-14, R-02 |
| version | xid (PostgreSQL `xmin`, mapped as EF Core concurrency token) | optimistic concurrency for edits — `409 CONFLICT` (TC-082, D-34) | — |
| updated_at | timestamptz | technical; `created_by`/`updated_by` were **removed** (they linked users to actions, which SRS §6 does not include — RV-SEC-22) | Q9 |

### user_sessions (ADR-007 v2.2)
| Column | Type | Rules |
|---|---|---|
| id | uuid | PK, the only value carried in the auth cookie (session store key) |
| ticket | bytea | serialised authentication ticket, protected with Data Protection (RV-SEC-32) |
| user_id | int | FK → users |
| created_at, last_seen_at | timestamptz | sliding 8 h inactivity (A-04) checked against `last_seen_at`, which the store updates on every request (at most once a minute — RV-SEC-34) |
| expires_at | timestamptz | absolute 12 h after sign-in |
| revoked_at | timestamptz null | set on sign-out; set for **all** sessions of a user on role change, deactivation or password set |

### login_failures (ADR-007 v2.2, TC-009, D-39)
| Column | Type | Rules |
|---|---|---|
| id | bigint identity | PK |
| username_norm | citext | the username as typed (citext compares case-insensitively) |
| client_ip | inet | client address after `ForwardedHeaders` (configured proxies only) |
| failed_at | timestamptz | default now() |
Index `(username_norm, client_ip, failed_at)`. Sliding 15-minute window: 5 rows for one username + IP → 429 for that pair. A successful sign-in deletes the rows of that pair; a request refused with 429 is not counted; rows older than 15 min are deleted by the same request that counts (no background job).

### data_protection_keys (ADR-007 v2.2, D-39)
EF Core `DataProtectionKey` shape (`id int PK`, `friendly_name text`, `xml text`) via `PersistKeysToDbContext`; the key ring is encrypted with the Data Protection certificate of `scripts/dev/setup` (never stored in the database).

### boundary_source (ADR-008, RV-GIS-18)
| Column | Type | Notes |
|---|---|---|
| id | smallint PK | |
| name | text | e.g. "OSM relation 307584 (admin_level 2), as published" or the GASGI file name |
| source_version | text | OSM relation version / land-polygon file date, or the GASGI edition (RV-GIS-26) |
| extracted_at | timestamptz | when the source was extracted |
| licence | text | e.g. ODbL 1.0 + attribution text |
| files_sha256 | text | SHA-256 of every source file loaded |
| notes | text | result of the two-source check TC-085 (T-02): failing segments, if any |
| loaded_at | timestamptz | |

### ksa_boundary (ADR-008 v1.1)
`geometry(MultiPolygon,4326)` pieces produced by `ST_Subdivide` (≤ 256 vertices) from the chosen source, GiST index. Planar check so edges are straight in lon/lat. **Source (ADR-008 v3.1):** OSM country relation of Saudi Arabia as published, including its maritime extent (A-02 revised), ODbL, no added tolerance and no exclusion of water; a GASGI file replaces it when provided.

### Coordinate rules (RV-GIS-06)
Domain `GeoPoint(Latitude, Longitude)` → one mapper → NetTopologySuite `Point(x = Longitude, y = Latitude)`, SRID 4326 → SQL `ST_MakePoint(lng, lat)`. API JSON uses named `lat`/`lng`; the map payload array order is `[id, lat, lng, status, categoryId]`. No other code constructs points.

## Indexes
| Index | Serves | Why |
|---|---|---|
| `assets USING gist (location) WHERE NOT is_archived` | proximity (FR-26) | queries state `NOT is_archived` literally so this partial index is used (RV-GIS-09) |
| `assets USING gin (search_text gin_trgm_ops) WHERE NOT is_archived` | partial search (FR-27/28) | `%term%` without full scan |
| `assets (registered_at DESC, id DESC) WHERE NOT is_archived` | default order + paging (FR-30) | keyset-friendly |
| `assets (category_id, status) WHERE NOT is_archived` | filters, dashboard (FR-29, FR-31) | |
| unique `assets(asset_number)` | R-01 | |
| unique `users(username)` (citext) | C-02 | |
| `ksa_boundary USING gist (geom)` on subdivided pieces | FR-22 | bounded point-in-polygon cost |
| `user_sessions (user_id) WHERE revoked_at IS NULL` | FR-08 | revoke all sessions of a user |
| unique `categories(name_ar_norm)`, unique `categories(name_en)` (citext) | FR-17, TC-021 | uniqueness per language |
| `login_failures (username_norm, client_ip, failed_at)` | TC-009 | window count |

## Migrations & seed
EF Core migrations create everything (extensions `postgis`, `pg_trgm`, `citext`; sequence; boundary load). Seed on first start: 3 categories; first admin from `GEOASSETS_ADMIN_USERNAME` / `GEOASSETS_ADMIN_PASSWORD` in `.env` (FR-03); if no admin exists and they are missing or invalid the app refuses to start (ADR-007 v1.1). Optional demo seed (`--seed-demo 10000`) for testing NFR-04 — never in production.
