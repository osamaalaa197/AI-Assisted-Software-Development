# Task-Level Technical Specifications (18 tasks)
**Version 1.0 · 2026-12-14 · Status: submitted for Gate G3** (BO feedback 4 §4, D-38) · Plan: [implementation-plan.md](implementation-plan.md) v6.0 §3 · Template and rules: `.claude/skills/phase-03-solution-design/task-spec-template.md`

**Purpose.** Each section below is what the AI agent needs to build one task **without making a significant engineering decision of its own**. It points to the documents that already hold the decision (ADR, API contract, data model, UI spec, business rules, test cases) instead of repeating them, and fixes the remaining choices here. Large tasks are split into **parts**; each part is one commit with its own check. A question the spec does not answer goes to the AI Lead **before** coding (never guessed); the answer is added here.

**Checked by CI:** `scripts/trace/check-task-specs.py` — every plan task has a section with all required headings, every referenced TC/FR/ADR exists, and the TCs match the plan's "TC closed" column.

## Shared rules for every task (not repeated below)
| Topic | Rule | Source |
|---|---|---|
| Back-end layout | `src/GeoAssets.Api/Features/<Name>/` (entity + rules, endpoints, queries), `Shared/`, `Data/`, `Infrastructure/`; minimal-API endpoint groups per feature; no MediatR/AutoMapper | ADR-003 v4.0 |
| Front-end layout | `web/src/features/<name>/`, `web/src/shared/ui`, tokens only, TanStack Query, URL state, generated OpenAPI client | ADR-005, ADR-014 v2.0 |
| Screens | Converted from the named prototype screen (`docs/02-product-design/prototype/index.html`, v1.4.4); texts from the extracted AR/EN string table; behaviour and focus rules from ui-spec §4, §8, §13 | ADR-014 v2.0 |
| Errors | RFC 9457 ProblemDetails with the stable `code`s of the API contract; the SPA maps codes to the approved bilingual messages (ui-spec §6) | api-contract §Errors |
| Validation | The input-validation table of the API contract, server-side, for every parameter | api-contract §Input validation |
| Security | Deny by default; `AdminPolicy` on admin endpoints; antiforgery on every write; DTOs only as in "Response shapes" | ADR-007 v2.1, api-contract |
| Tests | Test-first from the listed TCs; test names start with the TC id (`TC038_…`); unit tests without Docker; integration tests on PostGIS via Testcontainers (`postgis/postgis:17-3.5`); E2E with Playwright incl. axe | test-strategy.md |
| Done | LIFECYCLE §2: every listed required TC passes in CI; task log row written | LIFECYCLE.md |
| Ask, don't guess | Any choice not fixed by the sources or below → ask the AI Lead in the issue before coding | this document |

---

## T-01 — Platform foundation (S0)
**Goal.** A runnable, secured skeleton with CI, so every later task only adds a feature folder.
**Closes.** TC-073 (partial: compose up + health), TC-074, TC-079, TC-067 (headers; HSTS part).
**Read.** ADR-001, ADR-003 v4.0, ADR-011 v1.1 (run + CI gates), ADR-007 v2.1 §Certificates, ADR-006 (CSP `img-src`), test-strategy §tools.
**Fixed decisions.**
- Solution `GeoAssets.sln` with `src/GeoAssets.Api` (.NET 10, ASP.NET Core minimal APIs) and `tests/GeoAssets.Tests` (xUnit, FluentAssertions-free plain asserts, Testcontainers.PostgreSql, NetArchTest.Rules for TC-074).
- Docker Compose: `app` (multi-stage Dockerfile, non-root user, port 8443 HTTPS only), `db` (`postgis/postgis:17-3.5`, named volume), named volume `photos`; `.env.example` with every variable of ADR-011; `scripts/dev/setup` creates the mkcert certificate (localhost, `geoassets.test`, LAN IP) and the Data Protection certificate into `certs/` (git-ignored).
- Security headers middleware: CSP `default-src 'self'; img-src 'self' data: https://tile.openstreetmap.org; style-src 'self'; script-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'self'` (tile host from configuration), `X-Content-Type-Options: nosniff`, `Referrer-Policy: strict-origin-when-cross-origin`, HSTS on non-localhost hosts.
- `GET /health` (anonymous) as in the API contract.
- CI workflow `ci.yml`: restore/build/test; gitleaks; `dotnet list package --vulnerable --include-transitive` (fail on High/Critical); Trivy image scan (fail on High/Critical); licence inventory (`dotnet-project-licenses`, allowed list: MIT, Apache-2.0, BSD, PostgreSQL, ISC); Dependabot for NuGet, npm, Docker, GitHub Actions. Existing `traceability.yml` stays.
**Parts.**
1. Solution, projects, folders, architecture test (TC-074) — check: `dotnet test` green.
2. Dockerfile, compose, `.env.example`, setup script, `/health` — check: three commands of TC-073 start the app.
3. Headers middleware + integration test (TC-067 headers) — check: test green.
4. CI workflow + Dependabot + scans (TC-079) — check: CI green on the PR.
**Data.** None (database created by T-02).
**Errors / edge cases.** App refuses to start without certificates in non-development; health returns 200 only when the DB connection opens.
**Depends on.** — · **Unblocks.** T-02, T-03.

## T-02 — Database foundation and boundary (S0)
**Goal.** Schema, extensions, boundary and seed in place, with the boundary source checked.
**Closes.** TC-025, TC-085.
**Read.** data-model.md (all tables, indexes, migrations & seed), ADR-004 v3.0, ADR-008 v3.0, ADR-013 v3.0, ADR-007 v2.1 (Data Protection keys).
**Fixed decisions.**
- `Data/AppDbContext` with EF Core + Npgsql + NetTopologySuite; `UseSnakeCaseNamingConvention`; extensions `postgis`, `pg_trgm`, `citext`; sequence `asset_number_seq`.
- All tables of the data model in one initial migration; `assets.version` mapped to `xmin` as concurrency token.
- Boundary: pinned GeoJSON of OSM relation 307584 **as published, including its maritime extent** (A-02 revised) in `data/boundary/`, with `boundary_source` row (name, source_version, extracted_at, licence ODbL, sha256); loaded by a migration as `ST_Subdivide(…, 256)` pieces into `ksa_boundary` with a GiST index.
- Source check script `scripts/data/check-boundary.py` (or a test) implementing the TC-085 pass rule of ADR-008 v3.0 against geoBoundaries ADM0; result written to `boundary_source.notes`.
- Seed on first start: 3 categories (AR + EN, data-model §seed); first admin from `.env` (FR-03); demo seed flag reserved for T-13.
- Data Protection keys persisted to the database and protected with the certificate of T-01.
**Parts.**
1. DbContext, entities as plain classes, initial migration — check: migration applies on an empty Testcontainers DB.
2. Boundary file, source row, loading migration — check: `ST_Covers` true for Riyadh, false for Amman.
3. TC-085 source check — check: pass recorded in `boundary_source.notes`; on fail **stop and report** (ADR-008).
4. Seed + Data Protection keys — check: TC-025 green.
**Errors / edge cases.** Missing/invalid admin variables when no admin exists → refuse to start (ADR-007). Migration is idempotent on restart.
**Depends on.** T-01 · **Unblocks.** T-04, T-06, T-08.

## T-03 — Web shell converted from the prototype (S0)
**Goal.** The React app frame with language, direction, tokens and guardrails, matching the approved prototype.
**Closes.** TC-063, TC-064, TC-081.
**Read.** ADR-005, ADR-014 v2.0, design-system README + `tokens.json`, ui-spec §2, §3, §7, §8, prototype (header, tab bar, layout).
**Fixed decisions.**
- Vite + React 19 + TypeScript strict in `web/`; served by the API as static files in production; dev proxy to the API.
- Strings: one script `web/scripts/extract-strings` reads the prototype's AR/EN string table into `web/src/shared/i18n/{ar,en}.json` — never typed by hand. Language stored in `localStorage` (try/catch), default Arabic RTL; `dir` and `lang` on `<html>`.
- Digits rule, dates DD/MM/YYYY and times in Asia/Riyadh, Arabic plurals via `Intl.PluralRules` (ui-spec §7, TC-064).
- Router routes = the screens of screen-fr-matrix (SCR-01…SCR-11); OpenAPI client generated from the API's OpenAPI document (`openapi-typescript`), regenerated after every API merge.
- ESLint: feature-boundary rule, "no raw colours outside tokens", `react/no-danger` = error. Playwright with `@axe-core/playwright`; visual baseline screenshots of the approved prototype screens (1366 and 390 px, AR/EN) stored under `web/tests/visual/baseline/`.
**Parts.**
1. App, router, layout (header, tab bar) from the prototype — check: pages render empty states.
2. i18n extraction, RTL/LTR switch, formatting helpers — check: TC-063, TC-064 green.
3. Lint rules, API client generation, Playwright + axe + visual baseline — check: TC-081 harness runs; lint green.
**Errors / edge cases.** Network error state with Retry on every query (NFR-12, TC-080 later).
**Depends on.** T-01 · **Unblocks.** T-05 and every screen.

## T-04 — Sign-in with ASP.NET Core Identity (S1)
**Goal.** Secure cookie sessions with server-side revocation, roles and logging.
**Closes.** TC-001–TC-005, TC-007–TC-010, TC-068, TC-076, TC-078.
**Read.** ADR-007 v2.1 (whole), api-contract `/auth/*`, data-model `users`, `user_sessions`, A-04, A-06, NFR-05/06/07.
**Fixed decisions.**
- Identity user store mapped onto `users` (no e-mail, 2FA, external logins); username `citext`, unique case-insensitive (A-06, BO 14/12); password 8–128, no complexity (A-04); Identity lockout off.
- Cookie authentication with `SessionStore` = our `user_sessions` store (ticket in `ticket` bytea, cookie holds the key only); idle 8 h via `last_seen_at` updated at most once a minute; absolute 12 h; revoke all rows on deactivate, role change, password set.
- Failure counter on **normalised username + client IP** in the database: 429 after 5 failures in 15 min; ASP.NET Core rate limiter 20 req/min/client on `/auth/login`; `ForwardedHeaders` only from configured proxies.
- `INVALID_CREDENTIALS` for wrong user, wrong password and inactive user alike; antiforgery (`XSRF-TOKEN` cookie + header) on every write.
- Policies: `AdminPolicy`, default authenticated; endpoint role matrix test enumerates all endpoints (deny by default).
- Logging: sign-in success/failure, access denied; never passwords, cookies, `Set-Cookie`, `X-XSRF-TOKEN` (TC-068).
**Parts.**
1. Identity mapping + login/logout/me — check: TC-001–TC-004.
2. Session store + lifetime + revocation — check: TC-005, TC-078.
3. Failure counter, rate limit, forwarded headers — check: TC-009, TC-010.
4. Policies, role matrix, DTO and logging checks — check: TC-007, TC-008, TC-068, TC-076.
**Errors / edge cases.** Mixed-case usernames count together; first admin cannot be created twice; sessions of a deactivated user fail on the next request.
**Depends on.** T-02 · **Unblocks.** T-05, T-06, T-07.

## T-05 — Sign-in screens (S1)
**Goal.** Sign-in page and role-aware navigation converted from the prototype.
**Closes.** TC-005 (E2E part), TC-006.
**Read.** Prototype SCR-01, header/tab bar; ui-spec §4, §6; api-contract `/auth/*`.
**Fixed decisions.** Session guard via `GET /auth/me` (TanStack Query); 401 → sign-in with a **same-origin** return URL only; 403 page and 404 page from the prototype; viewer navigation hides admin entries (TC-006) — the server still enforces.
**Parts.** 1. Sign-in page + guard — check: E2E sign-in/out. 2. Role navigation, 401/403/404 — check: TC-006.
**Errors / edge cases.** Antiforgery token fetched before the first write; error codes mapped to approved messages.
**Depends on.** T-03, T-04 · **Unblocks.** T-06, T-07, T-09, T-12, T-14.

## T-06 — Categories end to end (S2)
**Goal.** Manage categories (bilingual, unique, delete guard).
**Closes.** TC-020–TC-024.
**Read.** FR-17–FR-19, R-04, api-contract `/categories`, data-model `categories`, prototype SCR-09, ui-spec §4 dialogs.
**Fixed decisions.** Uniqueness case-insensitive per language (`citext`); delete returns `409 CATEGORY_IN_USE` with the count of active **and archived** assets that reference it (FK RESTRICT); `assetCount` counts active assets only.
**Parts.** 1. Rules + endpoints + integration tests — check: TC-020–TC-023. 2. Screen + dialogs + E2E — check: TC-024.
**Depends on.** T-05 · **Unblocks.** T-08.

## T-07 — Users end to end (S3)
**Goal.** Admins manage users within R-05.
**Closes.** TC-011–TC-019, TC-077.
**Read.** FR-04–FR-08, R-05, A-06, api-contract `/users`, ADR-007 v2.1 (lock for last-admin rule), prototype SCR-10, SCR-11.
**Fixed decisions.** `LAST_ACTIVE_ADMIN` check and update run in one transaction holding `pg_advisory_xact_lock` (one query in `Features/Users`); self role change and self deactivate refused; any change to role, active state or password revokes that user's sessions; user row buttons carry the user's name in their accessible name (RV-AR-27).
**Parts.** 1. Rules + endpoints + concurrency test for the last admin — check: TC-011–TC-017. 2. Screen + dialogs + E2E — check: TC-018, TC-019, TC-077.
**Depends on.** T-05 · **Unblocks.** T-17.

## T-08 — Assets API (S4)
**Goal.** Create, edit and read assets with every rule enforced on the server, including photos.
**Closes.** TC-026–TC-032, TC-034, TC-038, TC-066, TC-075, TC-082, TC-083.
**Read.** FR-09–FR-13, FR-20, FR-22, FR-28 (search text), R-01–R-03, A-01, A-02 (revised), api-contract `/assets*`, data-model `assets`, ADR-008 v3.0, ADR-009, ADR-010 v1.1.
**Fixed decisions.**
- Number `AST-nnnnnn` from the sequence on insert; never updated or reused; `registered_at` server time, never updated.
- Inside check: `ST_Covers` of a `ksa_boundary` piece on the point (geometry); refused with `422 OUTSIDE_KSA` on POST/PUT; no tolerance.
- Photo: `IPhotoStore` (file system on the `photos` volume, generated file name); decode/re-encode with SkiaSharp, limits of ADR-010; thumbnail 320 px on the long side (fixed here); served only through the authorised endpoints with the headers of ADR-010.
- Save order in one request: store photo to a temp name → DB transaction (insert/update) → move photo to final name → commit; on any failure delete the stored file (TC-083).
- Edit uses `version` (xmin) → `409 CONFLICT` when stale (TC-082). `search_text` = `ArabicText.Normalise(name) + ' ' + lower(asset_number)` on every save (the normaliser itself is built in T-12; here a stub that T-12 replaces is **not** allowed — T-08 includes `Shared/ArabicText` with the FR-28 rules and its unit tests).
**Parts.**
1. Entity rules + create/edit/read endpoints — check: TC-026–TC-028, TC-031, TC-032.
2. Boundary check incl. coastal and mid-edge fixtures — check: TC-038.
3. Photo store, re-encode, authorised serving — check: TC-029, TC-030, TC-034, TC-066, TC-075.
4. Concurrency and transaction tests on real PostGIS — check: TC-082, TC-083.
**Depends on.** T-02, T-06 · **Unblocks.** T-09, T-10, T-12, T-14, T-16.

## T-09 — Asset form converted from the prototype (S4)
**Goal.** Register and edit an asset on desktop and phone, keyboard included.
**Closes.** TC-027 (E2E), TC-034 (E2E), TC-036, TC-039.
**Read.** Prototype SCR-06 (+ SCR-08 placeholder), ui-spec §4 "Map picker", "Photo field", §13 focus rules, RV-AR-28 rules, api-contract `/assets`, `/assets/nearby` (inside check while placing the marker).
**Fixed decisions.** Map picker: tap/click places, drag moves, **Enter on the map or the "Place marker at map centre" button** places by keyboard; inside/outside feedback from `/assets/nearby` without `categoryId`; photo picker as buttons; after "Remove photo" focus goes to "Choose photo"; Tab/Shift+Tab out of a field keeps focus on the next control; counters for name/notes; status tiles.
**Parts.** 1. Form fields, validation, photo picker — check: TC-034, TC-039. 2. Map picker + inside feedback — check: TC-036. 3. E2E registration end to end (AR + EN, 390 px) — check: TC-027.
**Depends on.** T-08, T-05 · **Unblocks.** T-10, T-11.

## T-10 — Proximity end to end (S5)
**Goal.** Warn (never block) about same-category active assets within 10 m.
**Closes.** TC-040–TC-045.
**Read.** FR-26, R-03, ADR-008 v3.0 (proximity), api-contract `/assets/nearby`, prototype SCR-08.
**Fixed decisions.** `ST_DWithin(location, point, 10)` on geography, same category, `NOT is_archived`, exclude `excludeId`; distances with `ST_Distance` (0.1 m); ordered by distance, at most 20 items (fixed here); panel lists items, highlights them on the mini map; save stays enabled.
**Parts.** 1. Query + endpoint + fixtures (TC-040–TC-044). 2. Panel in the form + E2E (TC-045).
**Depends on.** T-09 · **Unblocks.** T-17.

## T-11 — Details and archive end to end (S6)
**Goal.** Asset details page and soft delete.
**Closes.** TC-046–TC-049, TC-065.
**Read.** FR-14, FR-15, R-02, NFR-07, api-contract `GET/DELETE /assets/{id}`, photo endpoints, prototype SCR-05, SCR-07.
**Fixed decisions.** Archive sets `is_archived`, `archived_at`; archived assets → 404 on every read, photo endpoints included; number never reused; all user text rendered as text (TC-065: lists, details, popups, cluster labels, proximity panel).
**Parts.** 1. Endpoint + tests (TC-046–TC-048). 2. Page + delete dialog + E2E (TC-049, TC-065).
**Depends on.** T-09 · **Unblocks.** T-17.

## T-12 — Search and list end to end (S7)
**Goal.** Arabic-aware search with filters, paging and URL state.
**Closes.** TC-054–TC-057, TC-059.
**Read.** FR-27–FR-30, ADR-009, api-contract `GET /assets` + validation table, data-model indexes, prototype SCR-04 (toolbar, chips, date range, mobile filter sheet, paging, empty state), ui-spec §13 focus rules.
**Fixed decisions.** `IAssetSearch` with `PgTrigramAssetSearch`: `search_text ILIKE '%' || normalised(q) || '%'` (escaped, parameterised) using the trigram index; filters AND-combined; 20 per page, newest first, keyset-friendly order (`registered_at DESC, id DESC`); filters in the URL query; dates accept `/ . -` separators, 8 digits and Arabic-Indic digits (TC-057).
**Parts.** 1. Query + endpoint + tests (TC-054–TC-056). 2. List screen, filters, sheet, URL state + E2E (TC-057, TC-059).
**Depends on.** T-08, T-05 · **Unblocks.** T-13, T-15.

## T-13 — Map end to end (S8)
**Goal.** Map of active assets with the same filters as the list, measured payload.
**Closes.** TC-050–TC-052, TC-058, TC-084.
**Read.** FR-23–FR-25, NFR-03, ADR-006 v2.1, ADR-014 v2.0 (map module), api-contract `GET /assets/points`, prototype SCR-03.
**Fixed decisions.** Points as `[id, lat, lng, status, categoryId]`, gzip/brotli response compression on; Leaflet + marker clustering (cluster colour = worst status), legend, popup as React components; list ↔ map share the URL filters; demo seeder `--seed-demo N` (development and test only, never in production) creating N active assets inside the boundary.
**Parts.** 1. Points query + endpoint + TC-058. 2. Map screen + E2E (TC-050–TC-052). 3. Seeder + payload measurement (TC-084: ≤ 300 KB compressed, ≤ 1 s at 10,000).
**Depends on.** T-12 · **Unblocks.** T-15.

## T-14 — Dashboard end to end (S9)
**Goal.** Counts of active assets by status and category, for all users.
**Closes.** TC-061, TC-033.
**Read.** FR-31, FR-20, api-contract `GET /dashboard`, prototype SCR-02 (without OE-03 drill-down — future).
**Fixed decisions.** One query with `GROUP BY` on the partial index; numbers formatted per ui-spec §7; no drill-down links (OE-03 future).
**Parts.** 1. Query + endpoint (TC-061). 2. Screen + E2E incl. status change visible everywhere (TC-033).
**Depends on.** T-08, T-05 · **Unblocks.** T-17.

## T-15 — Performance proof (S10)
**Goal.** Measured evidence for NFR-03/04.
**Closes.** TC-053, TC-060.
**Read.** NFR-03, NFR-04, test-strategy §performance, data-model indexes.
**Fixed decisions.** Seed 10,000 (and 100,000 stretch) with T-13's seeder; measure with Playwright timings and `EXPLAIN (ANALYZE, BUFFERS)`; record machine, data size and results in the results file.
**Parts.** 1. Seed + measure search (TC-060). 2. Measure map page (TC-053).
**Depends on.** T-13 · **Unblocks.** T-17.

## T-16 — Backup and restore (S10)
**Goal.** One script and guide that restore everything.
**Closes.** TC-069.
**Read.** NFR-09, ADR-010 (photo volume), ADR-004 (operations).
**Fixed decisions.** `scripts/ops/backup` = `pg_dump -Fc` + tar of the photo volume into one dated folder; `scripts/ops/restore` into an empty environment; guide in `docs/06-release/backup-restore.md`.
**Parts.** 1. Scripts + guide — check: backup folder created from a seeded environment. 2. Restore run (agent) + AI Lead checks the restored data once — check: TC-069.
**Depends on.** T-08 · **Unblocks.** T-18.

## T-17 — Full regression (S10)
**Goal.** Everything required passes on the release build.
**Closes.** TC-070, TC-071, TC-072, TC-080.
**Read.** LIFECYCLE §2, test-cases.md (all), WORKFLOW (G5).
**Fixed decisions.** All E2E on Chrome and Edge (branded channels) and Firefox, plus 390 px; visual comparison (TC-081 harness); manual: TC-072 Safari on a real iPhone and a keyboard spot-check (TC-071); results in the results file with commit, date, tester, evidence; `test-report.py` on the release commit.
**Parts.** 1. Automated regression — check: TC-070, TC-080 and every earlier E2E green on all three browsers. 2. Manual checks — check: TC-071, TC-072 recorded with evidence. 3. Test report (G5 input) — check: `test-report.py` on the release commit shows 100 % of required TCs passed.
**Depends on.** T-15, T-14, T-11, T-10, T-07 · **Unblocks.** T-18.

## T-18 — Release v1.0 (S10)
**Goal.** A tagged, documented release that runs on a clean machine.
**Closes.** TC-073.
**Read.** ADR-011, NFR-11, release skill (phase-06).
**Fixed decisions.** A fresh CI runner runs the three commands of TC-073; release notes generated from the closed issues of milestone v1.0; tag `v1.0.0`; GitHub Release with the notes and the run guide.
**Parts.** 1. Clean-machine run (CI job) + AI Lead repeats once — check: TC-073. 2. Notes, tag, Release — check: GitHub Release `v1.0.0` with notes and run guide.
**Depends on.** T-16, T-17 · **Unblocks.** G6.

## Dependency review (BO feedback 4 §8)
| Change | Why |
|---|---|
| T-08 now **includes** `Shared/ArabicText` (moved from T-12) | `search_text` is written on every save in T-08; building it later would mean re-computing stored data. T-12 uses it |
| T-06 → T-08 kept | an asset needs a category (FK) |
| T-10 and T-11 both depend on T-09 only | they can run in parallel (two agents) once the form exists |
| T-12 → T-13 kept | the map reuses the list filters and the URL state |
| T-14 depends on T-08, T-05 only | the dashboard can be built in parallel with S5–S8 |
Parallel candidates (plan §0b rules): T-06 ∥ T-07; T-10 ∥ T-11 ∥ T-14; T-15 ∥ T-16.
