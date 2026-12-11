# Data Model
Source: SRS §6–7 (R-01…R-07), ADR-004, ADR-008, ADR-009, ADR-010. Database: PostgreSQL 17 + PostGIS. All timestamps `timestamptz` stored in UTC, shown in Riyadh time (FR-33).

```mermaid
erDiagram
  USERS ||--o{ ASSETS : "created_by / updated_by"
  CATEGORIES ||--o{ ASSETS : "classifies"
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
    geography location "Point 4326"
    text photo_path "nullable"
    text notes "<=1000, nullable"
    text search_text "normalised name + number"
    timestamptz registered_at
    bool is_archived
    timestamptz archived_at
    timestamptz updated_at
    int created_by FK
    int updated_by FK
  }
  KSA_BOUNDARY {
    int id PK
    geography geom "MultiPolygon 4326, Natural Earth"
  }
```

## Tables
### users
| Column | Type | Rules | Source |
|---|---|---|---|
| id | int identity | PK | |
| full_name | text | required, ≤ 100 | FR-04 |
| username | citext | required, unique (case-insensitive) | C-02 |
| password_hash | text | PBKDF2 via ASP.NET Core `PasswordHasher`; never returned by the API | NFR-05 |
| role | text | `CHECK (role IN ('ADMIN','VIEWER'))` | FR-02 |
| is_active | bool | default true; no physical delete | FR-05, NFR-07 |
| security_stamp | uuid | new value on role change, (de)activation, password set | FR-08 |
| created_at | timestamptz | default now() | |

### categories
| Column | Type | Rules | Source |
|---|---|---|---|
| id | int identity | PK | |
| name_ar | text | required ≤ 100; unique index on normalised value (same normaliser as search) | FR-17 |
| name_en | citext | required ≤ 100; unique | FR-17 |
| created_at | timestamptz | | |
Delete: `assets.category_id` FK with `ON DELETE RESTRICT` (covers archived assets too) + friendly check in the API → R-04 / FR-18. Seed rows: Street lights, Trees, Signboards (FR-19).

### assets
| Column | Type | Rules | Source |
|---|---|---|---|
| id | bigint identity | PK | |
| asset_number | text | `'AST-' || lpad(nextval('asset_number_seq')::text, 6, '0')` on insert; unique; never updated; sequence never reused | FR-10, R-01, A-01 |
| name | text | required, 1–100, duplicates allowed | FR-09, C-05, C-06 |
| category_id | int | FK → categories RESTRICT | FR-09 |
| status | text | CHECK 3 values | FR-20 |
| location | geography(Point,4326) | required; must satisfy `ST_Covers(ksa_boundary.geom, location)` (checked in API) | FR-21, FR-22 |
| photo_path | text null | relative path on photo volume | FR-13, ADR-010 |
| notes | text null | ≤ 1000 | FR-09 |
| search_text | text | normalised(name) + ' ' + lower(asset_number); maintained by the API on every save | FR-27, FR-28 |
| registered_at | timestamptz | default now(); never updated | FR-11, C-07 |
| is_archived / archived_at | bool / timestamptz | soft delete | FR-14, R-02 |
| updated_at, created_by, updated_by | | technical tracking (not a business audit log, Q9) | NFR-06 |

### ksa_boundary
One row loaded by migration from Natural Earth Admin-0 (public domain). GiST index.

## Indexes
| Index | Serves | Why |
|---|---|---|
| `assets USING gist (location) WHERE NOT is_archived` | proximity (FR-26), map bbox | spatial queries in ms |
| `assets USING gin (search_text gin_trgm_ops) WHERE NOT is_archived` | partial search (FR-27/28) | `%term%` without full scan |
| `assets (registered_at DESC, id DESC) WHERE NOT is_archived` | default order + paging (FR-30) | keyset-friendly |
| `assets (category_id, status) WHERE NOT is_archived` | filters, dashboard (FR-29, FR-31) | |
| unique `assets(asset_number)` | R-01 | |
| unique `users(username)` (citext) | C-02 | |
| `ksa_boundary USING gist (geom)` | FR-22 | |

## Migrations & seed
EF Core migrations create everything (extensions `postgis`, `pg_trgm`, `citext`; sequence; boundary load). Seed on first start: 3 categories; first admin from `GEOASSETS_ADMIN_USERNAME` / `GEOASSETS_ADMIN_PASSWORD` (FR-03). Optional demo seed (`--seed-demo 10000`) for testing NFR-04 — never in production.
