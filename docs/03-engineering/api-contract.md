# API Contract
**Version 1.6 · 2026-12-21 · Status: 1.3 submitted for Gate G3; 1.4, 1.5 and 1.6 pending BO acceptance** (1.6: `NearbyItem` gains `lat` and `lng` so the map can highlight nearby assets without a second request — T-10 Q1, D-56; 1.5: `DELETE /assets/{id}` takes the version in `If-Match` and answers 409 `CONFLICT` when stale — T-11 Q4, D-57; 1.4: codes for 401, 403, 429, 500 and antiforgery rejection — T-04 Q1, D-46; 1.3: date-range meaning in Riyadh time; `/assets/nearby` built in two steps — inside check in T-08, list in T-10 — review-08, D-39; 1.2: `version` + `409 CONFLICT` on asset edits, `/assets/nearby` returns `insideKsa` — D-33, D-34; 1.1: independent-review fixes — antiforgery endpoint, anonymous list, DTOs, validation table, archived 404s, PUT boundary, coordinate precision)

Base path `/api`. JSON (UTF-8). Auth = session cookie (ADR-007); state-changing calls send header `X-XSRF-TOKEN`. The full machine-readable contract is generated as OpenAPI at `/openapi/v1.json` during implementation and must match this table.

**Roles:** 🅰 Admin only · 👁 Admin + Viewer · 🌐 anonymous.

## Endpoints
| Method & path | Role | Purpose | Main responses | FR |
|---|---|---|---|---|
| GET `/auth/antiforgery` | 🌐 | issues `XSRF-TOKEN` cookie (also re-issued in the login response) | 204 | NFR-05 |
| GET `/health` | 🌐 | liveness for compose | 200 | NFR-11 |
| POST `/auth/login` | 🌐 | `{username,password}` → sets cookie | 204 · 400 `INVALID_CREDENTIALS` (same for wrong user/password/inactive) · 429 | FR-01 |
| POST `/auth/logout` | 👁 | revokes the session row and clears the cookie | 204 | FR-01 |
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
| GET `/assets/nearby` | 🅰 | `lat,lng,categoryId?,excludeId?` → `{insideKsa, nearby:[{id,assetNumber,name,lat,lng,distanceM}]}`; without `categoryId` only `insideKsa` is answered, so the map gives inside-KSA feedback on the first tap (RV-GIS-19). Built in T-08 (inside check, `nearby` always `[]`); T-10 adds the `nearby` list (D-39), at most 20 items ordered by `distanceM` then `id` ascending, with `lat`/`lng` so the map can highlight them (T-10 Q1, D-56) | 200 · 400 `INVALID_COORDINATE` | FR-22, FR-26 |
| POST `/assets` | 🅰 | multipart: `name,categoryId,status,lat,lng,notes?,photo?` | 201 · 400 field errors · 422 `OUTSIDE_KSA` | FR-09–FR-13, FR-20–FR-22 |
| PUT `/assets/{id}` | 🅰 | same fields + `version` (from GET); `removePhoto?`; number & date ignored | 200 · 400 · 404 (also archived) · 409 `CONFLICT` (changed by someone else since it was opened — TC-082) · 422 `OUTSIDE_KSA` | FR-12, FR-13, FR-22 |
| DELETE `/assets/{id}` | 🅰 | archive (soft delete); header `If-Match: <version>` from GET (D-57 Q4; `"version"` quotes optional) | 204 · 400 `INVALID_VALUE` on `version` (no `If-Match`) · 404 (also already archived) · 409 `CONFLICT` (changed since it was opened) | FR-14, TC-046, TC-083 |
| GET `/assets/{id}/photo` · `/thumbnail` | 👁 | re-encoded image bytes; headers per ADR-010 v1.1 | 200 · 404 (no photo, or asset archived) | FR-13, FR-15, FR-25 |
| GET `/dashboard` | 👁 | `{total, byStatus{}, byCategory[]}` active only | 200 | FR-31 |

**Deny by default:** every endpoint requires a signed-in user unless listed as 🌐 (login, antiforgery, health); the OpenAPI document is served only in Development.

Every endpoint except the 🌐 ones returns **401** when the session is missing/invalid (incl. user deactivated or role changed since sign-in, FR-08) and **403** when the role is not allowed (FR-02).

## Errors
RFC 9457 *Problem Details*: `{ "type", "title", "status", "code", "errors": { "field": ["CODE"] } }`. The API returns **stable codes**, not sentences; the SPA maps codes to the bilingual messages already approved in ui-spec §6, so Arabic/English text lives in one place.

| Code | When |
|---|---|
| `REQUIRED`, `MAX_LENGTH` | field validation (FR-09) |
| `PHOTO_TYPE`, `PHOTO_SIZE`, `PHOTO_DIMENSIONS` | not a decodable JPEG/PNG; > 5 MB; > 8,000 px per side or 40 MP (FR-13, ADR-010 v1.1) |
| `CONFLICT` | the asset was changed by another user after it was opened; reload and retry (optimistic concurrency, engineering decision D-34) |
| `INVALID_COORDINATE` | missing, non-finite or out-of-range lat/lng (ADR-008 v1.1) |
| `INVALID_VALUE` | parameter outside the validation table below |
| `OUTSIDE_KSA` | point not covered by boundary (FR-22) |
| `USERNAME_TAKEN`, `CATEGORY_NAME_TAKEN`, `CATEGORY_IN_USE` | uniqueness / R-04 |
| `SELF_ROLE_CHANGE`, `SELF_DEACTIVATE`, `LAST_ACTIVE_ADMIN` | R-05 |
| `INVALID_CREDENTIALS` | FR-01, NFR-05 |
| `UNAUTHENTICATED` | 401: no valid session (missing, revoked, expired, user inactive or changed — FR-08) (T-04 Q1, D-46) |
| `FORBIDDEN` | 403: role not allowed (FR-02), or `POST /auth/login` without a matching `Origin` (T-04 Q2) |
| `ANTIFORGERY_INVALID` | 400: write request without a valid `X-XSRF-TOKEN` for the current user; the SPA re-fetches the token and retries once (T-04 Q1) |
| `TOO_MANY_ATTEMPTS` | 429: sign-in throttled (failure counter or rate limiter); `Retry-After` header in seconds (T-04 Q1) |
| `INTERNAL_ERROR` | 500: unexpected error; no exception type, message or stack trace outside Development (T-04 Q1) |

## Conventions
Dates ISO-8601 UTC in JSON. Coordinates WGS84 decimal degrees, **never rounded on input or storage**; JSON output with 7 decimals (≈ 1 cm). Enum values in English upper case. Asset number is the only human id shown; internal ids are not shown in the UI.

## Response shapes (v1.1 — RV-SEC-09)
| DTO | Fields returned | Never returned |
|---|---|---|
| `Me` | id, fullName, username, role | password hash, security stamp, session ids |
| `User` (admin list) | id, fullName, username, role, isActive, createdAt | password hash, security stamp, sessions |
| `Category` | id, nameAr, nameEn, assetCount | — |
| `AssetListItem` | id, assetNumber, name, categoryId, status, registeredAt, hasPhoto | photo path, archive fields |
| `Asset` (details) | id, assetNumber, name, category {id, nameAr, nameEn}, status, lat, lng, notes, registeredAt, updatedAt, hasPhoto | photo path, internal search text, archive fields |
| `NearbyItem` | id, assetNumber, name, lat, lng (WGS84, 7 decimals as `Asset`), distanceM (`ST_Distance` on geography, 0.1 m) | — |
Errors are ProblemDetails with a stable `code`; in Production no exception type, message or stack trace is returned.

## Input validation (v1.1 — RV-SEC-16, RV-GIS-12)
| Field / parameter | Rule | Error |
|---|---|---|
| username | 3–50 chars; Unicode letters, digits, `.`, `_`, `-`; no spaces, control or bidi-override characters; unique case-insensitive | `REQUIRED` / `INVALID_VALUE` / `USERNAME_TAKEN` |
| fullName | 1–100 chars, no control characters | `REQUIRED` / `MAX_LENGTH` |
| password (create, set, env) | 8–128 chars | `INVALID_VALUE` |
| asset name / notes | 1–100 / 0–1,000 chars | `REQUIRED` / `MAX_LENGTH` |
| category nameAr / nameEn | 1–100 chars each | `REQUIRED` / `MAX_LENGTH` |
| lat / lng (POST, PUT, nearby) | finite; [-90, 90] / [-180, 180] | `INVALID_COORDINATE` |
| `q` | ≤ 100 chars; matched literally (`%`, `_`, `\` escaped; parameterised query) | `INVALID_VALUE` |
| `page` | integer 1–10,000 | `INVALID_VALUE` |
| `from`, `to` | ISO calendar dates (`YYYY-MM-DD`) meaning **days in Asia/Riyadh**; `to` is inclusive: filter = `registered_at >= from 00:00 Riyadh` and `registered_at < (to + 1 day) 00:00 Riyadh` (FR-33); `from ≤ to`. The SPA converts the typed formats of TC-057 to ISO before sending | `INVALID_VALUE` |
| `categoryIds[]`, `statuses[]` | ≤ 50 items; existing ids; enum values | `INVALID_VALUE` |
| request size | JSON ≤ 64 KB; multipart upload ≤ 6 MB | 413 |
