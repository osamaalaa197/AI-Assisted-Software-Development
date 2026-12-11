# API Contract (v1)
Base path `/api`. JSON (UTF-8). Auth = session cookie (ADR-007); state-changing calls send header `X-XSRF-TOKEN`. The full machine-readable contract is generated as OpenAPI at `/openapi/v1.json` during implementation and must match this table.

**Roles:** 🅰 Admin only · 👁 Admin + Viewer · 🌐 anonymous.

## Endpoints
| Method & path | Role | Purpose | Main responses | FR |
|---|---|---|---|---|
| POST `/auth/login` | 🌐 | `{username,password}` → sets cookie | 204 · 400 `INVALID_CREDENTIALS` (same for wrong user/password/inactive) · 429 | FR-01 |
| POST `/auth/logout` | 👁 | clears cookie | 204 | FR-01 |
| GET `/auth/me` | 👁 | `{id,fullName,username,role}` | 200 · 401 | FR-02 |
| GET `/users` | 🅰 | list users | 200 | FR-04 |
| POST `/users` | 🅰 | `{fullName,username,role,password}` | 201 · 409 `USERNAME_TAKEN` · 400 | FR-04 |
| PUT `/users/{id}` | 🅰 | `{fullName,username,role}` | 200 · 409 · 422 `SELF_ROLE_CHANGE` / `LAST_ACTIVE_ADMIN` | FR-04, FR-07 |
| POST `/users/{id}/deactivate` · `/activate` | 🅰 | | 204 · 422 `SELF_DEACTIVATE` / `LAST_ACTIVE_ADMIN` | FR-05, FR-07 |
| PUT `/users/{id}/password` | 🅰 | `{password}` (≥ 8) | 204 · 400 | FR-06 |
| GET `/categories` | 👁 | `[{id,nameAr,nameEn,assetCount}]` | 200 | FR-17, FR-33 |
| POST `/categories` · PUT `/categories/{id}` | 🅰 | `{nameAr,nameEn}` | 201/200 · 409 `CATEGORY_NAME_TAKEN` | FR-17 |
| DELETE `/categories/{id}` | 🅰 | | 204 · 409 `CATEGORY_IN_USE` (+count) | FR-18 |
| GET `/assets` | 👁 | list: `q, categoryIds[], statuses[], from, to, page` (20/page, newest first) → `{items,total,page}` | 200 | FR-27–FR-30 |
| GET `/assets/points` | 👁 | same filters → `[[id,lat,lng,status,categoryId],…]` for the map | 200 | FR-23, FR-24 |
| GET `/assets/{id}` | 👁 | full record | 200 · 404 (also for archived) | FR-15, FR-25 |
| GET `/assets/nearby` | 🅰 | `lat,lng,categoryId,excludeId?` → `[{id,assetNumber,name,distanceM}]` | 200 · 422 `OUTSIDE_KSA` | FR-26 |
| POST `/assets` | 🅰 | multipart: `name,categoryId,status,lat,lng,notes?,photo?` | 201 · 400 field errors · 422 `OUTSIDE_KSA` | FR-09–FR-13, FR-20–FR-22 |
| PUT `/assets/{id}` | 🅰 | same fields; `removePhoto?`; number & date ignored | 200 · 404 · 422 | FR-12, FR-13 |
| DELETE `/assets/{id}` | 🅰 | archive (soft delete) | 204 · 404 | FR-14 |
| GET `/assets/{id}/photo` · `/thumbnail` | 👁 | image bytes | 200 · 404 | FR-13, FR-15, FR-25 |
| GET `/dashboard` | 👁 | `{total, byStatus{}, byCategory[]}` active only | 200 | FR-31 |

Every endpoint except login returns **401** when the session is missing/invalid (incl. user deactivated or role changed since sign-in, FR-08) and **403** when the role is not allowed (FR-02).

## Errors
RFC 9457 *Problem Details*: `{ "type", "title", "status", "code", "errors": { "field": ["CODE"] } }`. The API returns **stable codes**, not sentences; the SPA maps codes to the bilingual messages already approved in ui-spec §6, so Arabic/English text lives in one place.

| Code | When |
|---|---|
| `REQUIRED`, `MAX_LENGTH` | field validation (FR-09) |
| `PHOTO_TYPE`, `PHOTO_SIZE` | not JPEG/PNG by signature; > 5 MB (FR-13) |
| `OUTSIDE_KSA` | point not covered by boundary (FR-22) |
| `USERNAME_TAKEN`, `CATEGORY_NAME_TAKEN`, `CATEGORY_IN_USE` | uniqueness / R-04 |
| `SELF_ROLE_CHANGE`, `SELF_DEACTIVATE`, `LAST_ACTIVE_ADMIN` | R-05 |
| `INVALID_CREDENTIALS` | FR-01, NFR-05 |

## Conventions
Dates ISO-8601 UTC in JSON. Coordinates WGS84 decimal degrees, 6 decimals. Enum values in English upper case. Asset number is the only human id shown; internal ids are not shown in the UI.
