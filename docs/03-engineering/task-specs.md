# Task-Level Technical Specifications (18 tasks)
**Version 1.22 · 2026-12-21 · Status: v1.1 approved at G3 (D-41); 1.2 adds the T-01 build decisions Q1–Q8 (D-42), 1.3 the T-02 build decisions Q1–Q10 (D-43), 1.4 amends T-02 Q9 and adds Q11 after the TC-085 trial run (D-44), 1.5 freezes the Q11 control points (D-45), 1.6 adds the T-03 build decisions Q1–Q9 (D-48), 1.7 the T-04 build decisions Q1–Q6 (D-46), 1.8 Jordan added to the Q77 cases (D-45), 1.9 the T-05 build decisions Q1–Q4 (D-49), 1.10 the T-08 build decisions Q1–Q6 (D-52), 1.11 the T-12 build decisions Q1–Q9 (D-53, D-55), 1.12 the T-09 build decisions Q1–Q12 (D-54), 1.13 merges both, 1.14 adds the T-10 build decisions Q1–Q12 (D-56), 1.15 adds the T-11 build decisions Q1–Q7 (D-57), 1.16 adds the T-14 build decisions Q1–Q6 (D-58), 1.17 adds the T-13 build decisions Q1–Q14 (D-59), 1.18 records the T-16 build decisions (D-60), 1.19 records the approved CI restore route and evidence check for T-16 (D-60), 1.20 records the T-15 performance-proof decisions (D-62); 1.21 records the T-17 build decisions Q1–Q7 (D-63); 1.22 records the AI Lead answers to them (status under the table, 2026-12-21); post-G3 changes pending BO acceptance** (BO feedback 4 §4, D-38; 1.1: independent review-08 findings RV-TS-01…25 fixed — D-39) · Plan: [implementation-plan.md](implementation-plan.md) v6.1 §3 · Template and rules: `.claude/skills/phase-03-solution-design/task-spec-template.md`

**Purpose.** Each section below is what the AI agent needs to build one task **without making a significant engineering decision of its own**. It points to the documents that already hold the decision (ADR, API contract, data model, UI spec, business rules, test cases) instead of repeating them, and fixes the remaining choices here. Large tasks are split into **parts**; each part is one commit with its own check. A question the spec does not answer goes to the AI Lead **before** coding (never guessed); the answer is added here.

**Checked by CI:** `scripts/trace/check-task-specs.py` — every plan task has a section with all required headings, every referenced TC/FR/ADR exists, the TCs and their *(part)* marks match the plan's "TC closed" column, and every TC split into parts has one owning task that depends on every part.

## Shared rules for every task (not repeated below)
| Topic | Rule | Source |
|---|---|---|
| Back-end layout | `src/GeoAssets.Api/Features/<Name>/` (endpoints, queries, rules of that feature), `Shared/Domain/` (entities read by several features: `Asset`, `Category`, `User`, `GeoPoint`), `Shared/` (ArabicText, KSA check, error codes, ports), `Data/`, `Infrastructure/`; minimal-API endpoint groups per feature; no MediatR/AutoMapper | ADR-003 v4.1 |
| Front-end layout | `web/src/app` (router, providers, shell), `web/src/features/<name>/`, `web/src/shared/{ui,tokens,api,lib}`, tests in `web/src/test/`; tokens only; TanStack Query; URL state; generated OpenAPI client | ADR-005, ADR-014 v2.0 |
| Screens | Converted from the named prototype screen (`docs/02-product-design/prototype/index.html`, v1.4.4); texts from the extracted AR/EN string table; behaviour and focus rules from ui-spec §4, §8, §13 | ADR-014 v2.0 |
| Errors | RFC 9457 ProblemDetails with the stable `code`s of the API contract; the SPA maps **every** code (and 413, 429, 500, network error) to the bilingual messages of ui-spec §6 (v1.4.4); a code without a message fails the build | api-contract §Errors, ui-spec §6 |
| Validation | The input-validation table of the API contract, server-side, for every parameter | api-contract v1.3 §Input validation |
| Security | Deny by default; `AdminPolicy` on admin endpoints; antiforgery on every write **except `POST /auth/login`** (SameSite=Strict + Origin check); DTOs only as in "Response shapes". **Every task that adds an endpoint adds it to the expected role matrix of TC-076** in the same PR | ADR-007 v2.2, api-contract |
| User text | Every task that renders user-entered text (names, notes, category names, usernames) adds its surface to the TC-065 test in the same PR; text is rendered as text, never as HTML | TC-065, ADR-014 |
| Tests | Test-first from the listed TCs; test names start with the TC id (`TC038_…`); unit tests without Docker; integration tests on PostGIS via Testcontainers (`postgis/postgis:17-3.5`); E2E with Playwright incl. axe, in the CI environment fixed in T-03 | test-strategy.md |
| TC parts | A TC marked *(part: …)* is checked only for what this task builds; the task that lists it **without** the mark owns it, depends on every part, and is Done only when the whole TC passes | plan §3, D-39 |
| Done | LIFECYCLE §2: every listed required TC (or listed part) passes in CI; task log row written (TIME-LOG §Build columns) | LIFECYCLE.md, plan §0e |
| Ask, don't guess | Any choice not fixed by the sources or below → ask the AI Lead in the issue before coding | this document |

---

## T-01 — Platform foundation (S0)
**Goal.** A runnable, secured skeleton with CI, so every later task only adds a feature folder.
**Closes.** TC-073 (partial: compose up + health), TC-074, TC-079 (part: NuGet, image and secret gates), TC-067 (part: response headers incl. HSTS).
**Read.** ADR-001, ADR-003 v4.1, ADR-011 v1.2 (run; CI gates and their order), ADR-007 v2.2 §Certificates, ADR-006 (CSP details), test-strategy §tools.
**Fixed decisions.**
- Solution `GeoAssets.sln` with `src/GeoAssets.Api` (.NET 10, ASP.NET Core minimal APIs) and `tests/GeoAssets.Tests` (xUnit with plain asserts, Testcontainers.PostgreSql, NetArchTest.Rules for TC-074). Folders created empty: `Features/`, `Shared/Domain/`, `Shared/`, `Data/`, `Infrastructure/`.
- Docker Compose: `app` (multi-stage Dockerfile, non-root user, port 8443 HTTPS only), `db` (`postgis/postgis:17-3.5`, named volume), named volume `photos`; `.env.example` with every variable of ADR-011; `scripts/dev/setup` creates the mkcert certificate (localhost, `geoassets.test`, LAN IP) and the Data Protection certificate into `certs/` (git-ignored).
- Security headers middleware: CSP exactly as ADR-006 §"CSP details" — `default-src 'self'; img-src 'self' data: <tile hosts from configuration>; style-src 'self'; script-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'self'`; `X-Content-Type-Options: nosniff`; `Referrer-Policy: strict-origin-when-cross-origin`; HSTS on non-localhost hosts. Tile URL (`Map__TileUrl`) is configuration; the CSP is built from it.
- `GET /health` (anonymous) as in the API contract.
- CI workflow `ci.yml`: restore/build/test plus **the gates of ADR-011 v1.2 that apply before `web/` exists** (secrets, NuGet vulnerabilities, image scan, NuGet licence inventory, Dependabot for NuGet, Docker, GitHub Actions); the npm gates are added by T-03. Existing `traceability.yml` stays.
**Parts.**
1. Solution, projects, folders, architecture test (TC-074) — check: `dotnet test` green; a planted cross-feature reference fails the test.
2. Dockerfile, compose, `.env.example`, setup script, `/health` — check: the three commands of TC-073 start the app and `/health` returns 200.
3. Headers middleware + integration test — check: TC-067 header assertions green.
4. CI workflow, Dependabot, scans — check: TC-079 NuGet/image/secret assertions green on the PR.
**Data.** None (database created by T-02).
**Errors / edge cases.** App refuses to start without certificates in non-development; health returns 200 only when the DB connection opens.
**Depends on.** — · **Unblocks.** T-02, T-03.
**Decisions added during the build (2026-12-16, AI Lead, issue #14 — agent proposals accepted; later tasks follow them).**
| # | Question | Decision |
|---|---|---|
| Q1 | How TC-074 finds "rule classes" | Rule classes live in a `Rules` namespace (`Features/<Name>/Rules/`, `Shared/Rules/`); every type in `Shared/Domain/` counts as rule code too. The architecture test checks those namespaces |
| Q2 | Variables of `.env.example` | `ASPNETCORE_ENVIRONMENT`, `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD`, `ConnectionStrings__Default`, `Map__TileUrl`, `GEOASSETS_ADMIN_USERNAME`, `GEOASSETS_ADMIN_PASSWORD` and the certificate settings of Q3 |
| Q3 | Certificate form | HTTPS: mkcert PEM (`certs/tls.pem`, `certs/tls-key.pem`) loaded by Kestrel through `Kestrel__Certificates__Default__Path` / `__KeyPath`. Data Protection: `openssl` `.pfx` (`certs/dataprotection.pfx`), password written into `.env` by setup (`DataProtection__CertificatePassword`), mounted as a Docker secret. T-01 only checks that both files exist outside Development (refuse to start otherwise); wiring Data Protection to the database stays in T-02/T-04 |
| Q4 | mkcert missing | `scripts/dev/setup` stops with a clear install hint (README links to mkcert); it installs nothing |
| Q5 | `/health` and the database | Plain `NpgsqlConnection` (Npgsql, PostgreSQL licence; no health-check package); path `/api/health` (contract base path); 200 when the connection opens, 503 otherwise |
| Q6 | NuGet licence inventory tool | `nuget-license` dotnet tool (Apache-2.0) + a small script that writes `THIRD-PARTY-LICENSES.md` and fails when a runtime package's licence is not on the ADR-011 allow-list |
| Q7 | Secret scan in CI | gitleaks CLI binary downloaded in CI (MIT, no key); not `gitleaks-action` (needs a licence key for organisation repositories) |
| Q8 | Tile hosts in the CSP | T-01: `img-src` gets only the origin of `Map__TileUrl`; how the Esri hybrid hosts are configured is decided in T-13 |

## T-02 — Database foundation and boundary (S0)
**Goal.** Schema, extensions, boundary and seed in place, with the boundary source checked.
**Closes.** TC-025, TC-085.
**Read.** data-model.md v1.4 (all tables incl. `login_failures`, `data_protection_keys`, `name_ar_norm`; indexes; migrations & seed), ADR-004 v3.0, **ADR-008 v3.1 (extraction and source check)**, ADR-013 v3.0, ADR-007 v2.2 (Data Protection keys).
**Fixed decisions.**
- `Data/AppDbContext` with EF Core + Npgsql + NetTopologySuite; `UseSnakeCaseNamingConvention`; extensions `postgis`, `pg_trgm`, `citext`; sequence `asset_number_seq` with `MAXVALUE 999999`.
- All tables of the data model in one initial migration; `assets.version` mapped to `xmin` as concurrency token; no Identity schema is generated (custom store, T-04).
- Boundary: extracted **exactly as ADR-008 v3.1 §Extraction** (Overpass query saved unchanged, `scripts/data/build-boundary.py` with shapely `polygonize` over all `outer`/`inner` member ways — maritime ways included; no coastline-clipping tool). Files in `data/boundary/`; `boundary_source` row (name, relation version and timestamp, extracted_at, ODbL, SHA-256 of every file); loaded by a migration as `ST_Subdivide(…, 256)` pieces into `ksa_boundary` with a GiST index.
- geoBoundaries gbOpen ADM0 files for Saudi Arabia and the neighbours listed in ADR-008, downloaded once and committed in `data/boundary/geoboundaries/` with the repository commit and SHA-256 in `data/boundary/SOURCES.md`; CI never downloads.
- Source check `scripts/data/check-boundary.py` implementing pass rule (a)–(d) of ADR-008 v3.1; result written to `boundary_source.notes`.
- Seed on first start: 3 categories (AR + EN, data-model §seed); `name_ar_norm` is written unchanged from `name_ar` until T-06 adds a migration that recomputes it with `ArabicText`; first admin from `.env` (FR-03); demo seed flag reserved for T-13.
- Data Protection keys: `PersistKeysToDbContext` into `data_protection_keys`, protected with the certificate of T-01.
**Parts.**
1. DbContext, entities as plain classes in `Shared/Domain/`, initial migration — check: migration applies on an empty Testcontainers DB and creates every data-model table.
2. Boundary files, source row, loading migration — check: `ST_Covers` true for Riyadh and for 21.4858, 39.0500 (about 10 km off Jeddah — the maritime extent is present), false for Amman.
3. Source check — check: TC-085 pass recorded in `boundary_source.notes`; on fail **stop and report** to the AI Lead (ADR-008 v3.1 says who decides).
4. Seed + Data Protection keys — check: TC-025 green; keys row written on first start.
**Errors / edge cases.** Missing/invalid admin variables when no admin exists → refuse to start (ADR-007). Migration is idempotent on restart.
**Depends on.** T-01 · **Unblocks.** T-04, T-06, T-08.
**Decisions added during the build (2026-12-16, AI Lead, issue #15, D-43 — agent proposals accepted; later tasks follow them).**
| # | Question | Decision |
|---|---|---|
| Q1 | Package versions | EF Core 11 targets net11.0 only, so the EF Core **10.x** line (ADR-002 .NET 10): Npgsql.EntityFrameworkCore.PostgreSQL + .NetTopologySuite 10.0.4, EFCore.NamingConventions 10.0.1, Microsoft.AspNetCore.DataProtection.EntityFrameworkCore 10.0.x, Microsoft.EntityFrameworkCore.Design 10.0.x, `dotnet-ef` 10.0.x in `dotnet-tools.json`. The direct `Npgsql` reference of T-01 moves from 11.0.0 to the provider's 10.0.x line (change after approval, approvals.md §G3) |
| Q2 | When migrations and seed run | In `Program.cs`, before `app.Run()`: migrate, then seed. Database unreachable or admin variables invalid → the app exits with a clear message (compose waits for a healthy db). T-01 tests that started the app without a database move onto the PostGIS fixture; `TC073_Health_Returns503_WhenDatabaseIsUnreachable` is replaced by the existing `TC073_Health_Returns503_AfterDatabaseStops` (change after approval) |
| Q3 | First admin seed | `full_name` = username; username checked with the api-contract rule (3–50 chars; Unicode letters, digits, `.`, `_`, `-`; no spaces, control or bidi characters); password ≥ 8. Invalid or missing while no admin exists → refuse to start. Used only when no admin exists. TC-004 stays with T-04 |
| Q4 | Location type in the domain | `Asset.Location` is a NetTopologySuite `Point` (so EF translates spatial queries, ADR-013); `GeoPoint(Latitude, Longitude)` and the one `GeoPoint`↔`Point` mapper live in `Shared/Domain`. All entities are plain classes in `Shared/Domain/`, except `DataProtectionKey` (the package's type) |
| Q5 | How the boundary reaches the migration | `build-boundary.py` writes `data/boundary/ksa-boundary.geojson`; the file is embedded in the API assembly; the migration inserts it with `ST_GeomFromGeoJSON` → `ST_Subdivide(…, 256)`; the Dockerfile copies `data/boundary/`. `files_sha256` covers `osm-307584.json` and `ksa-boundary.geojson` |
| Q6 | Ellipsoid distances in the scripts | `pyproj` (MIT): per border, project to a local metric CRS and measure with shapely. `shapely` + `pyproj` pinned with hashes in `scripts/data/requirements.txt`; tooling only, never in the image |
| Q7 | How TC-085 runs and is recorded | `check-boundary.py` writes `data/boundary/check-result.json`; the loading migration writes its text into `boundary_source.notes`; xUnit `TC085_…` asserts notes record PASS and the hashes match the committed files; a CI job re-runs the check (pip-installs the pinned packages; downloads no data) |
| Q8 | geoBoundaries variant | Full-resolution gbOpen `geoBoundaries-<ISO>-ADM0.geojson` (not `_simplified`) from the `wmgeolab/geoBoundaries` repository at a pinned commit; each file's licence read from its metadata into `SOURCES.md` |
| Q9 | "Border segment" and "largest distance" in rule (a) | Per land neighbour N: the geoBoundaries border = the part of the SAU geoBoundaries line within 100 m of N's polygon; the OSM segment = the part of the relation's line within 5 km of that border, **clipped to the extent of the geoBoundaries border** (amended 2026-12-17, D-44: for each border piece the relation's line is cut at the points nearest to the piece's two end points and only the arc between them is kept — the continuation past the border ends at tripoints and the coast is excluded); distance = symmetric Hausdorff with both lines densified at 100 m; pass ≤ 1 km (threshold, Hausdorff and densification unchanged). Rule (c) uses the same border line. *Why amended:* the first trial gave ≈ 5,000 m on every land border — the 5 km reach itself — because the segment followed the relation past the border ends; the check definition was wrong, not the data |
| Q11 | Second-source differences found in the trial run (ADR-008 v3.1) | Recorded in `boundary_source.notes` and `data/boundary/SOURCES.md`, not treated as a source fault; for the listed border and rule the measured value is kept as information and the border is checked with fixed control points instead: **Egypt (c)** Tiran and Sanafir asserted inside · **Jordan (a)** Haql, Al Haditha, Tabuk inside — *new, not in the ADR's list: for BO acceptance* · **Yemen (a)** Sharurah, Al Wadiah, Najran inside · **Iraq (c)** Arar, Rafha inside — *new, not in the ADR's list: for BO acceptance* · **UAE (c)**, Khor al Udeid: Al Batha inside, Al Ghuwaifat (UAE post) outside. Plus one near-border point each (< 2 km, D-45): **Iraq** Markaz al Mahafir (border-guard post, 1.0 km) and **Yemen** Al Kharkhayr (settlement, 1.2 km, eastern desert sector where the sources agree; the western mountain sector is excluded because the sources disagree there) — substitutes, because GeoNames has no crossing-post record for Jadidat Arar or Al Wadiah. 15 control points from GeoNames (CC BY 4.0, 2026-12-17) with record ids in `data/boundary/check-exceptions.json`, **approved by the AI Lead 2026-12-17 (D-45)**. They are border-guard-post and settlement anchors, not official crossing coordinates (an official one needs a Saudi customs publication — future improvement) |

| Q10 | Data Protection without a certificate | With `DataProtection:CertificatePath` set → `ProtectKeysWithCertificate` (pfx + password). Development without a certificate → keys stored unencrypted with a startup warning (outside Development the certificate is already required, T-01 Q3). Application name `GeoAssets`. One test creates a self-signed pfx and asserts the stored key XML is encrypted |

## T-03 — Web shell converted from the prototype (S0)
**Goal.** The React app frame with language, direction, tokens, guardrails and the E2E environment, matching the G2 prototype (v1.4.4).
**Closes.** TC-063, TC-064, TC-079, TC-081 (part: harness and the shell screens).
**Read.** ADR-005, ADR-014 v2.0, ADR-011 v1.2 (npm gates), design-system README + `tokens.json`, ui-spec §2, §3, §6, §7, §8, prototype (header, tab bar, layout).
**Fixed decisions.**
- Vite + React 19 + TypeScript strict in `web/`; served by the API as static files in production; dev proxy to the API.
- Strings: `web/scripts/extract-strings` reads the prototype's AR/EN string table **and** the rows of ui-spec §6 into `web/src/shared/lib/i18n/{ar,en}.json` — never typed by hand. Language stored in `localStorage` (try/catch), default Arabic RTL; `dir` and `lang` on `<html>`.
- Digits rule, dates DD/MM/YYYY and times in Asia/Riyadh, Arabic plurals via `Intl.PluralRules` (ui-spec §7, TC-064).
- **Routes (fixed here):** `/login` (SCR-01), `/` dashboard (SCR-02), `/map` (SCR-03), `/assets` (SCR-04), `/assets/new` and `/assets/:id/edit` (SCR-06, with SCR-08 inside), `/assets/:id` (SCR-05; SCR-07 is its dialog), `/categories` (SCR-09), `/users` (SCR-10; SCR-11 is its dialog), `/403`, and a catch-all 404. OpenAPI client generated from the API's OpenAPI document (`openapi-typescript`), regenerated after every API merge.
- ESLint: feature-boundary rule, "no raw colours outside tokens", `react/no-danger` = error. Playwright with `@axe-core/playwright`; visual baseline screenshots of the G2 prototype (v1.4.4) screens (1366 and 390 px, AR/EN) under `web/src/test/visual/baseline/`.
- **E2E environment (fixed here):** in CI, `docker compose -f compose.yaml -f compose.e2e.yaml up -d` starts `app`, `db` and `tiles` — a stub (nginx) that answers every tile path with one blank 256-px PNG; `Map__TileUrl` points to it; Playwright runs on the runner against `https://localhost:8443` with the mkcert CA trusted. Never the real OSM servers (ADR-006).
- npm gates of ADR-011 v1.2: `npm audit --audit-level=high`; `license-checker --production` against the allow-list, full list into `THIRD-PARTY-LICENSES.md`; Dependabot for npm.
**Parts.**
1. App, router, layout (header, tab bar) from the prototype — check: every route renders its empty state.
2. i18n extraction (prototype + ui-spec §6), RTL/LTR switch, formatting helpers — check: TC-063, TC-064 green; a missing message fails the build.
3. Lint rules, API client generation, Playwright + axe + visual baseline, E2E compose — check: TC-081 harness compares the shell screens in CI; lint green.
4. npm audit + licence gate — check: TC-079 green with NuGet and npm.
**Errors / edge cases.** Network error state with Retry (ui-spec §6) on every query (NFR-12; TC-080 in T-17). No horizontal overflow at 390 px in the shell and the shared field component (RV-AR-31); field heights ≥ 44 px (RV-AR-10).
**Depends on.** T-01 · **Unblocks.** T-05 and every screen.
**Decisions added during the build (2026-12-17, AI Lead, issue #16, D-48 — agent proposals accepted; later tasks follow them).**
| # | Question | Decision |
|---|---|---|
| Q1 | How the API serves the SPA (needs `src/`) | Minimal change in `Program.cs`: `UseDefaultFiles` + `UseStaticFiles` + `MapFallbackToFile("index.html")`, the fallback never answering `/api/*`; the Dockerfile gets a Node build stage that builds `web/` into the API's `wwwroot`. Both flagged in the T-03 PR (shared files) |
| Q2 | Where the OpenAPI document comes from | `Microsoft.AspNetCore.OpenApi` (MIT): `AddOpenApi()`, `MapOpenApi()` only in Development (api-contract: served only in Development); the document is also written at build time (`Microsoft.Extensions.ApiDescription.Server`, build-only) to `web/openapi.json`, committed; `openapi-typescript` reads that file, so CI never starts the API to generate the client. Delivered in its own small PR before T-03 (plan §0b) |
| Q3 | Font licence vs the npm licence gate | IBM Plex Sans Arabic bundled from `@fontsource/ibm-plex-sans-arabic` (weights 400/500/600/700; ADR-006 self-hosting). **OFL-1.1 added to the allow-list for font packages only** (approved by the AI Lead; flagged for BO acceptance because it changes the ADR-011 allow-list) |
| Q4 | How `extract-strings` reads the prototype | The prototype's `T` table (and `PLF`) is evaluated in Node's `vm` sandbox; function entries are called with placeholder arguments and become i18next templates (`{{n}}`); inline HTML becomes `<Trans>` tags (`<1>…</1>`), never raw HTML; `PLF` becomes i18next plural keys (`_zero`, `_one`, `_two`, `_few`, `_many`, `_other`); keys used only by the CR proposals are left out |
| Q5 | Keys of the ui-spec §6 rows | `errors.<CODE>` for every code of api-contract §Errors; per-field keys where one code has several messages (`errors.MAX_LENGTH.name`, `errors.MAX_LENGTH.notes`, `errors.INVALID_VALUE.dateRange`, `errors.INVALID_VALUE.username`, …); plus `errors.http413`, `errors.http429`, `errors.http500`, `errors.network`, `errors.retry`. The build fails when an api-contract code has no message |
| Q6 | The header before sign-in exists | A placeholder `useSession` in `features/auth` returns a fixed Admin user (the prototype's «خالد العتيبي»); all routes are open until T-05 replaces it with the real session |
| Q7 | What TC-081 compares in T-03, and the threshold | Only the shell: header and tab bar, the page body (`main`) masked. Baselines are captured from the prototype as Admin with "Show proposals" off, its CDN files served from `node_modules` and tiles stubbed (no third-party request). Threshold: Playwright `maxDiffPixelRatio: 0.02` |
| Q8 | Toolchain versions | Node 22 LTS (`.nvmrc`, CI); latest stable Vite, React 19, TypeScript, ESLint 9 flat config, Vitest and Playwright, locked by `package-lock.json`; E2E on Chromium and WebKit (test-strategy); the E2E job runs in CI on every PR |
| Q9 | Node on the development machine | Node 22 LTS installed with `winget` (approved by the AI Lead) |

## T-04 — Sign-in with ASP.NET Core Identity (S1)
**Goal.** Secure cookie sessions with server-side revocation, roles and logging.
**Closes.** TC-001 (part: API), TC-002–TC-004, TC-005 (part: API), TC-007–TC-010, TC-067 (part: cookie flags), TC-068, TC-076, TC-078.
**Read.** ADR-007 v2.2 (whole — the numbers and rules are there, not repeated here), api-contract `/auth/*`, data-model `users`, `user_sessions`, `login_failures`, A-04, A-06, NFR-05/06/07.
**Fixed decisions.**
- **Custom user store** exactly as ADR-007 v2.2 and data-model `users`: `UserStore` over `AppDbContext` with `IUserStore`, `IUserPasswordStore`, `IUserSecurityStampStore` only; identity `ILookupNormalizer` (citext compares); role claim from `users.role` through `IUserClaimsPrincipalFactory`; stamp as `Guid.ToString("N")`. Password rules and username characters as ADR-007 "Identity settings". Identity lockout off.
- Cookie authentication with `SessionStore` = our `user_sessions` store (ticket in `ticket` bytea, cookie holds the key only); lifetimes and revocation as ADR-007.
- Failure counter in `login_failures` with the window, reset, 429 and purge rules of the data model; ASP.NET Core rate limiter on `/auth/login`; `ForwardedHeaders` only from configured proxies.
- Unknown or inactive user: one PBKDF2 verification against a fixed dummy hash, then `INVALID_CREDENTIALS` (ADR-007 v2.2). Same code for wrong user, wrong password and inactive user.
- Antiforgery: `XSRF-TOKEN` cookie + `X-XSRF-TOKEN` header on every write; `POST /auth/login` exempt, protected by `SameSite=Strict` and an Origin check (the `Origin` header must equal the app's origin, else 403); a fresh token after sign-in.
- Policies: `AdminPolicy`, fallback = authenticated; the role-matrix test enumerates every endpoint and compares with an expected table that later tasks extend (shared rules).
- Logging: sign-in success/failure, access denied; never passwords, cookies, `Set-Cookie`, `X-XSRF-TOKEN` (TC-068).
**Parts.**
1. Custom store + login/logout/me — check: TC-001 (API), TC-002 (incl. one hasher call on each path), TC-003, TC-004.
2. Session store + lifetime + revocation — check: TC-005 (API), TC-078.
3. Failure counter, rate limit, forwarded headers, login Origin check — check: TC-009, TC-010.
4. Policies, role matrix, DTO, cookie flags and logging checks — check: TC-007, TC-008, TC-067 (cookie), TC-068, TC-076.
**Errors / edge cases.** Mixed-case usernames count together; first admin cannot be created twice; sessions of a deactivated user fail on the next request.
**Depends on.** T-02 · **Unblocks.** T-05, T-06, T-07.
**Decisions added during the build (2026-12-17, AI Lead, issue #17, D-46 — agent proposals accepted; later tasks follow them).**
| # | Question | Decision |
|---|---|---|
| Q1 | Body of errors the contract gave no code (401, 403, 429, 500, antiforgery) | All RFC 9457 ProblemDetails with a stable code: 401 `UNAUTHENTICATED`, 403 `FORBIDDEN`, 429 `TOO_MANY_ATTEMPTS` + `Retry-After` header, 500 `INTERNAL_ERROR` (no exception details outside Development), missing / stale / other user's antiforgery token → 400 `ANTIFORGERY_INVALID`. Rows added to api-contract §Errors (v1.4). *Impacts:* T-03 string extraction must accept the five codes — 401/403/429/500 map by status to the existing ui-spec §6 rows; T-05 on `ANTIFORGERY_INVALID` re-fetches the token and retries the request **once**, then shows the 500 message |
| Q2 | "The app's origin" in the login Origin check | Scheme + Host of the request itself (after `ForwardedHeaders`); `Origin` missing or different → 403 `FORBIDDEN`. *Impact on T-03:* the Vite dev proxy must send an `Origin` equal to the API origin (or rewrite it), else sign-in returns 403 in development |
| Q3 | Setting names and defaults | `Auth:IdleTimeout` = `08:00:00`, `Auth:AbsoluteTimeout` = `12:00:00` in `appsettings.json` (not `.env`); `ForwardedHeaders__KnownProxies` = comma-separated IPs, empty by default, framework loopback defaults cleared, only `X-Forwarded-For` honoured — one line added to `.env.example` (shared file, said in the PR) |
| Q4 | What the security log records (NFR-06, NFR-07, TC-068) | Three structured events: `SignInSucceeded {UserId}`; `SignInFailed {Reason: invalid_credentials\|throttled} {ClientIp}` — **without the typed username** (it may be a password typed in the wrong field); `AccessDenied {UserId?} {Method} {Path} {Status}`. No request/header logging is added (allow-list = none). The TC-068 test captures all log output during sign-in, sign-out and denied calls and asserts no password, cookie value or token appears |
| Q5 | Login input edge cases; rate-limit window | Blank username or password, username > 50 or password > 128 chars → 400 `INVALID_CREDENTIALS`, counted as a failure when the username is not blank; exactly one dummy PBKDF2 verification still runs, except for a password > 128 chars (not hashed — DoS guard). Rate limiter: built-in sliding window, 20 requests per client IP per 60 s in 6 segments, no queue, 429 as Q1. Requests refused by the limiter or the failure counter are not counted |
| Q6 | Where the code lives (TC-074 forbids cross-feature references) | `Features/Auth/`: endpoints, `UserStore`, claims factory, session store, failure counter, Origin check. `Shared/Sessions/SessionRevocation`: one operation "new stamp + revoke all sessions of user X" for T-07. `Infrastructure/`: cookie and antiforgery setup, write-antiforgery middleware, policies, ProblemDetails / exception handler |
*Also done without a question (no behaviour change):* `TimeProvider` registered in DI and used by the session store, failure counter and cookie handler, replaced in tests by a hand-written fake (no package); test client IPs set by a test-only startup filter; the antiforgery middleware checks every POST/PUT/PATCH/DELETE except endpoints marked exempt (only `POST /auth/login`), because the built-in `UseAntiforgery` checks only form-bound endpoints.

## T-05 — Sign-in screens (S1)
**Goal.** Sign-in page and role-aware navigation converted from the prototype.
**Closes.** TC-001, TC-005, TC-006.
**Read.** Prototype SCR-01, header/tab bar; ui-spec §4, §6; api-contract `/auth/*`.
**Fixed decisions.** Session guard via `GET /auth/me` (TanStack Query); 401 → sign-in with a **same-origin** return URL only; after sign-in → `/` (dashboard, empty state until T-14); 403 page and 404 page from the prototype; viewer navigation hides admin entries (TC-006) — the server still enforces; 429 and `INVALID_CREDENTIALS` shown with the ui-spec §6 texts.
**Parts.** 1. Sign-in page + guard — check: TC-001 E2E (other letter case → lands on the dashboard), TC-005 E2E (sign-out ends the session). 2. Role navigation, 401/403/404 — check: TC-006.
**Errors / edge cases.** Antiforgery token fetched before the first write and re-read after sign-in; error codes mapped to approved messages.
**Depends on.** T-03, T-04 · **Unblocks.** T-06, T-07, T-09, T-12, T-14.

**Decisions added during the build (2026-12-17, AI Lead, issue #20, PR #80, D-49 — agent proposals accepted; later tasks follow them).**
| # | Question | Decision |
|---|---|---|
| Q1 | How E2E gets a Viewer for TC-006 (no `POST /users` before T-07) | Playwright answers `GET /api/auth/me` with a Viewer in the browser. This is a UI-only check; server enforcement is TC-007/TC-076. T-07 may switch to a real Viewer |
| Q2 | How existing E2E tests get a session | A setup project signs in once (storageState); CI passes the admin credentials. TC-081 visual fakes `/auth/me` with the prototype user so the G2 baselines still apply. TC-001/TC-005 sign in themselves |
| Q3 | Viewer opens an admin-only route | The 403 page renders in place, inside the shell, as in the prototype. `/403` stays for API 403 answers |
| Q4 | Signed-in user opens `/login` | Redirect to the return URL, or `/` |
*Also done without a question (no behaviour beyond the spec):* the return-URL parameter is named `returnUrl`; a deliberate sign-out opens `/login` with no return URL; a failed sign-out (other than 401) keeps the user in place and shows ErrorState with Retry, because the session may still be live; 4xx answers are never retried.

## T-06 — Categories end to end (S2)
**Goal.** Manage categories (bilingual, unique, delete guard), and provide the Arabic normaliser.
**Closes.** TC-020–TC-024, TC-055 (part: unit tests of every FR-28 rule and digit folding).
**Read.** FR-17–FR-19, FR-28, R-04, ADR-009 v1.1, api-contract `/categories`, data-model `categories`, prototype SCR-09, ui-spec §4 dialogs.
**Fixed decisions.**
- `Shared/ArabicText.Normalise` built here with the FR-28 rules and the digit and case rules of ADR-009 v1.1, one unit test per rule (TC-055 part). T-08 and T-12 reuse it; nothing else normalises Arabic.
- Uniqueness: `name_ar_norm = ArabicText.Normalise(name_ar)` written by the API on every save, unique index; `name_en` citext unique (data-model v1.4). Duplicate → `409 CATEGORY_NAME_TAKEN` with the field. A migration recomputes `name_ar_norm` for the seeded rows.
- Delete returns `409 CATEGORY_IN_USE` with the count of active **and archived** assets that reference it (FK RESTRICT); `assetCount` in the list counts active assets only.
**Parts.** 1. `ArabicText` + unit tests — check: TC-055 unit cases green. 2. Rules + endpoints + integration tests — check: TC-020–TC-023. 3. Screen + dialogs + E2E — check: TC-024.
**Errors / edge cases.** "اشارة" and "إشارة" collide; English names differing only in case collide; renaming a category to its own name is allowed.
**Depends on.** T-05 · **Unblocks.** T-08.

## T-07 — Users end to end (S3)
**Goal.** Admins manage users within R-05.
**Closes.** TC-011–TC-019, TC-077 (part: username format).
**Read.** FR-04–FR-08, R-05, A-06, api-contract `/users`, ADR-007 v2.2 (lock for last-admin rule), prototype SCR-10, SCR-11.
**Fixed decisions.** `LAST_ACTIVE_ADMIN` check and update run in one transaction holding `pg_advisory_xact_lock` (one query in `Features/Users`); self role change and self deactivate refused; any change to role, active state or password revokes that user's sessions; user row buttons carry the user's name in their accessible name (RV-AR-27); username format errors use the ui-spec §6 "Username format" text.
**Parts.** 1. Rules + endpoints + concurrency test for the last admin — check: TC-011–TC-017, TC-077 username cases. 2. Screen + dialogs + E2E — check: TC-018, TC-019.
**Errors / edge cases.** No horizontal overflow of the users table at 390 px (RV-AR-31); dialog focus returns to the row's button.
**Depends on.** T-05 · **Unblocks.** T-17.

## T-08 — Assets API (S4)
**Goal.** Create, edit and read assets with every rule enforced on the server, including photos and the inside check used by the form.
**Closes.** TC-026, TC-027 (part: API), TC-028–TC-032, TC-034 (part: API), TC-038, TC-066, TC-067, TC-075, TC-077 (part: coordinates), TC-082, TC-083 (part: photo and asset transactions).
**Read.** FR-09–FR-13, FR-20, FR-22, FR-28 (search text), R-01–R-03, A-01, A-02 (revised), api-contract v1.3 `/assets*` and `/assets/nearby`, data-model `assets`, ADR-008 v3.1, ADR-009 v1.1, ADR-010 v1.1.
**Fixed decisions.**
- Number `AST-nnnnnn` from the sequence on insert; never updated or reused; `registered_at` server time, never updated.
- Inside check: `ST_Covers` of a `ksa_boundary` piece on the point (geometry); refused with `422 OUTSIDE_KSA` on POST/PUT; no tolerance.
- **`GET /assets/nearby` is built here** (Features/Assets) for the inside check: returns `{insideKsa, nearby: []}` for any `categoryId`; validation and role as the API contract. T-10 fills `nearby`.
- Photo: `IPhotoStore` (file system on the `photos` volume, generated file name); decode/re-encode with SkiaSharp, limits of ADR-010; thumbnail 320 px on the long side (fixed here); served only through the authorised endpoints with the headers of ADR-010 (TC-067 owned here: all header parts green).
- Save order in one request: store the new photo under a temp name → DB transaction (insert/update) → move the new photo to its final name → commit. On any failure delete the new file. **On replace or remove, the old file is deleted only after commit, and kept if the save fails** (data-model `photo_path`, TC-083).
- Edit uses `version` (xmin) → `409 CONFLICT` when stale (TC-082). `search_text` = `ArabicText.Normalise(name) + ' ' + ArabicText.Normalise(asset_number)` on every save, with `ArabicText` from T-06.
**Parts.**
1. Entity rules + create/edit/read endpoints — check: TC-026, TC-027 (API), TC-028, TC-031, TC-032.
2. Boundary check incl. coastal, maritime and mid-edge fixtures; `/assets/nearby` inside check — check: TC-038 (incl. the `/assets/nearby` points), TC-077 coordinate cases.
3. Photo store, re-encode, authorised serving — check: TC-029, TC-030, TC-034 (API), TC-066, TC-067, TC-075.
4. Concurrency and transaction tests on real PostGIS — check: TC-082, TC-083 photo cases incl. "replace then forced DB error keeps the old photo".
**Errors / edge cases.** Lat/lng swapped is refused by the boundary, not by validation; a photo upload above 6 MB returns 413 before decoding.
**Depends on.** T-02, T-06 · **Unblocks.** T-09, T-10, T-12, T-14, T-16.

**Decisions added during the build (2026-12-17, AI Lead, issue #23, D-52 — agent proposals accepted; later tasks follow them).**
| # | Question | Decision |
|---|---|---|
| Q1 | Where the edit form gets `version` | The `Asset` DTO returned by GET, POST and PUT carries `version` (the row's `xmin`); PUT sends it back (api-contract: "`version` (from GET)"). T-09 reads it from the DTO |
| Q2 | Where photos are stored | Setting `Photos:Root` (`Photos__Root=/data/photos` in `compose.yaml` and `.env.example`, on the `photos` volume); unset → `photos` under the content root |
| Q3 | Which SkiaSharp packages | `SkiaSharp` 4.159.0 + `SkiaSharp.NativeAssets.Linux.NoDependencies` 4.159.0 (MIT; the library ADR-010 names; runs in the Linux image without extra system libraries) |
| Q4 | Thumbnail file name | Beside the photo: `{assetId}/{guid}_thumb.{jpg\|png}` |
| Q5 | PUT with a new photo and `removePhoto=true` | The new photo wins: the photo is replaced, not removed |
| Q6 | What "5 MB" and "6 MB" mean | Mebibytes: photo ≤ 5 MiB (5,242,880 bytes); request ≤ 6 MiB, larger → 413 before decoding |

## T-09 — Asset form converted from the prototype (S4)
**Goal.** Register and edit an asset on desktop and phone, keyboard included.
**Closes.** TC-027, TC-034 (part: form — replace and remove the photo), TC-036, TC-039.
**Read.** Prototype SCR-06 (+ SCR-08 placeholder), ui-spec §4 "Map picker", "Photo field", §6, §13 focus rules, RV-AR-28 rules, api-contract `/assets`, `/assets/nearby`.
**Fixed decisions.** Map picker: tap/click places, drag moves, **Enter on the map or the "Place marker at map centre" button** places by keyboard; inside/outside feedback from `/assets/nearby` (built in T-08) without `categoryId`; photo picker as buttons; the preview is read with `FileReader` as a `data:` URL (CSP, ADR-006); after "Remove photo" focus goes to "Choose photo"; Tab/Shift+Tab out of a field keeps focus on the next control; counters for name/notes; status tiles; `CONFLICT` on save shows the ui-spec §6 text with a Reload action.
**Parts.** 1. Form fields, validation, photo picker — check: TC-034 form cases, TC-039. 2. Map picker + inside feedback — check: TC-036. 3. E2E registration end to end (AR + EN, 390 px) — check: TC-027.
**Errors / edge cases.** Photo errors are linked to the field and announced (RV-AR-13); the edit screen title names the asset (RV-AR-14); no horizontal overflow at 390 px (RV-AR-31).
**Depends on.** T-08, T-05 · **Unblocks.** T-10, T-11.

**Decisions added during the build (2026-12-20, AI Lead, issue #24, D-54 — agent proposals accepted; later tasks follow them).**
| # | Question | Decision |
|---|---|---|
| Q1 | How the SPA gets the tile URL | `GET /api/config` returns `{tileUrl}` (from `Map__TileUrl`) to any signed-in user; 401 without a session |
| Q2 | Leaflet packages | `leaflet` moves from `devDependencies` to `dependencies`; `@types/leaflet` added (MIT, dev-only); `leaflet.markercluster` untouched (T-13); licences listed in `THIRD-PARTY-LICENSES.md` |
| Q3 | Form implementation | Hand-written controlled form, no form library; save with TanStack Query `useMutation` |
| Q4 | Shared asset components | `web/src/features/assets/components/` (`AssetFields`, `PhotoField`, `LocationPicker`); a small first PR holds `/api/config` and the component skeletons; routes already exist, router unchanged |
| Q5 | Map start and geolocation | Centred on Riyadh (24.7136, 46.6753), zoom 6; no "Use my location" (OE-01 is optional) |
| Q6 | Placing the marker | Click, drag, Enter on the map and the "Place marker at map centre" button all set the marker; each calls `/assets/nearby` with `lat` and `lng` only |
| Q7 | Inside/outside feedback | `insideKsa=false` shows the ui-spec §6 "Outside KSA" text on the location field; Save stays enabled; server `422 OUTSIDE_KSA` shows the same text |
| Q8 | Photo checks in the browser | Pre-check JPG/PNG and 5 MiB with the §6 texts; the server stays authoritative; `PHOTO_DIMENSIONS` and 413 map to their §6 texts |
| Q9 | After save and on conflict | New and edit both go to `/assets/{id}`; `CONFLICT` shows the §6 text with a Reload button that refetches the asset and stays on the form |
| Q10 | TC-027 E2E | AR + EN at 390 px: the four blocked-field cases and a full registration; CI runs E2E, not the local machine; T-08's API part is re-run locally |
| Q11 | Label of the `CONFLICT` Reload action (found while building; asked 2026-12-20) | New ui-spec §6 row "Reload button" — «إعادة التحميل» / "Reload" — read by `extract-strings` as `errors.reload`; added like the D-39 rows; for BO acceptance as editorial |
| Q12 | Status values the form sends (found by the TC-027 E2E) | The API enum of the data-model: `GOOD`, `NEEDS_MAINTENANCE`, `OUT_OF_SERVICE`; the tiles keep the prototype labels and shapes (UI keys `GOOD`, `MAINT`, `OUT`), mapped once in `features/assets/api/assets.ts` (`STATUSES`). T-11 and T-12 use the same mapping |

## T-10 — Proximity end to end (S5)
**Goal.** Warn (never block) about same-category active assets within 10 m.
**Closes.** TC-040–TC-045.
**Read.** FR-26, R-03, ADR-008 v3.1 (proximity), api-contract `/assets/nearby`, prototype SCR-08.
**Fixed decisions.** Adds the `nearby` list to the endpoint built in T-08 (query in `Features/Proximity`): `ST_DWithin(location, point, 10)` on geography, same category, `NOT is_archived`, exclude `excludeId`; distances with `ST_Distance` (0.1 m); ordered by distance, at most 20 items (fixed here); panel lists items, highlights them on the mini map; save stays enabled.
**Parts.** 1. Query + endpoint + fixtures — check: TC-040–TC-044. 2. Panel in the form + E2E — check: TC-045.
**Errors / edge cases.** Router and shared asset components are changed only in a separate small PR first (parallel rule, plan §0b).
**Depends on.** T-09 · **Unblocks.** T-17.

**Decisions added during the build (2026-12-21, AI Lead, issue #25, D-56 — answers to Q1–Q9 given before coding; Q10–Q12 found while building, decided by the AI Lead in the same thread).**
| # | Question | Decision |
|---|---|---|
| Q1 | `NearbyItem` has no position, so the map cannot highlight a neighbour | Option A: `NearbyItem` gains `lat` and `lng` (WGS84, 7 decimals as `Asset`); api-contract v1.6. A change to an approved baseline: **pending BO acceptance** (CLAUDE.md) |
| Q2 | Where the route lives: `Features/Assets` cannot be called from Proximity (TC-074) | The route mapping and handler move to `Features/Proximity` in their own first PR (#97, approved); coordinate parsing and the KSA check move to `Shared/Spatial`; URL and validation unchanged; the T-11 agent is told |
| Q3 | Which TC parts belong to each part | Part 1 (API): TC-040 listing and distances, TC-041 at 0 m, TC-042–TC-044. Part 2 (UI and E2E): the highlight and panel of TC-040, the save and cancel of TC-041, TC-045 (E2E) |
| Q4 | When the check runs | On every placement (tap, drag, Enter, centre button), on a category change, and once on edit load when a location exists; nothing without a location |
| Q5 | Stale answers | The query is keyed on (lat, lng, categoryId, excludeId); only the answer for the current key is shown; no debounce |
| Q6 | Panel texts and the link | The count text uses the ui-spec §4 wording as §6 row `proxCount` (Arabic: the prototype's). The loading, failure, capped-list and new-tab texts are new ui-spec §6 rows (`proxChecking`, `proxFailed`, `proxCapped`, `proxNewTab`) for BO editorial acceptance; their Arabic is a draft for that review. "Open" opens in a new tab and its accessible name says so |
| Q7 | Distance display | One decimal place with localised digits (`formatDistance`, ui-spec §7) |
| Q8 | Order and cap | By `distanceM`, then `id` ascending; at most 20; "Showing the 20 closest" appears when 20 are listed. The wording is true whether or not more assets exist, so no count field is added |
| Q9 | Pulse | Neighbour markers pulse only without reduced motion (`prefers-reduced-motion`); static otherwise. They are non-interactive, so they take no focus and need no name |
| Q10 | TC-040 at exactly 10.0 m: PostGIS puts `ST_Project(10.0)` a float step beyond 10 m, so `ST_DWithin(…, 10)` excludes it (found by the test) | Option A: the rule stays `≤ 10 m`; the "10.0 m" fixture is generated at 9.9999999 m and the test asserts that its database distance is ≤ 10 m |
| Q11 | The T-09 test TC-036 asserted that an edit makes no `/assets/nearby` call (found by the unit run) | The test's helper counts only the picker's inside-KSA calls (no `categoryId`); the same-category check on load is Q4. No TC changed or removed |
| Q12 | Shared rules (TC-065 user text, TC-076 role matrix) | TC-065 gets the proximity panel surface (names as text, no HTML). TC-076: no change, `/assets/nearby` is already admin-only in the matrix (T-08) |

## T-11 — Details and archive end to end (S6)
**Goal.** Asset details page and soft delete.
**Closes.** TC-034, TC-046 (part: API, dialog and details), TC-047–TC-049, TC-065 (part: details, dialogs, toasts), TC-083.
**Read.** FR-14, FR-15, R-02, NFR-07, api-contract `GET/DELETE /assets/{id}`, photo endpoints, prototype SCR-05, SCR-07.
**Fixed decisions.** Archive sets `is_archived`, `archived_at`; archived assets → 404 on every read, photo endpoints included; number never reused; the details page shows the photo or "no photo" (TC-034 owned here); archive and a status change in parallel leave one consistent row (TC-083 owned here — `version` check on both writes); all user text rendered as text.
**Parts.** 1. Endpoint + tests — check: TC-046 (API), TC-047, TC-048, TC-083 parallel case. 2. Page + delete dialog + E2E — check: TC-034 details, TC-049, TC-065 on details and dialogs.
**Errors / edge cases.** Router and shared asset components changed only in a separate small PR first (parallel rule).
**Depends on.** T-09 · **Unblocks.** T-17.

**Decisions added during the build (2026-12-20, AI Lead, issue #26, D-57 — Q1–Q6 answered before coding; the agent choices after the table were not put to the AI Lead and stay open for confirmation).**
| # | Question | Decision |
|---|---|---|
| Q1 | The saved toast (ui-spec §4, SCR-06 success) | Text «تم حفظ الأصل {n}» / "Asset {n} saved" (prototype text, approved). Shown on the details page after a save, for a new asset and for an edit alike; 4 s, top-end on desktop, bottom on mobile (ui-spec §3). The form hands it over in router state (`{ toast: { key: 'saved', n } }`); **that one-line change in `AssetFormPage.tsx` is still waiting for the AI Lead's permission (parallel rule with T-10)** |
| Q2 | The deleted toast | Text «تم حذف الأصل {n}» / "Asset {n} deleted" (prototype text, approved; the AI Lead noted an archive wording «تم أرشفة الأصل» as an alternative and kept the prototype). Shown on the list after an archive, handed over in router state |
| Q3 | The "Couldn't delete" error (SCR-07) | New ui-spec §6 row «تعذر حذف الأصل. يرجى المحاولة مرة أخرى لاحقاً.» / "Could not delete asset. Please try again later." (texts given by the AI Lead), key `errors.ARCHIVE_FAILED`, for any failure other than CONFLICT; the dialog stays open. A stale archive shows the existing CONFLICT text of §6 (the AI Lead's paraphrase was not used: the approved text stays verbatim) |
| Q4 | Version of the archive write (TC-083) | `DELETE /assets/{id}` with `If-Match: <version>` from GET (standard, no body); 400 `INVALID_VALUE` on `version` without it, 409 `CONFLICT` when stale, 404 for unknown or archived. api-contract v1.5 |
| Q5 | The photo file on archive | Kept. Nothing is deleted on archive; the photo is served only through the archived-404 rule |
| Q6 | The copy-number button (SCR-05) | Kept, as the prototype: copies the number, toast "Asset number copied"; the icon lives in the feature (`details/DetailsIcons.tsx`), not in the shared icon set (T-12 Q9 precedent) |
| Q7 | Agent choices, confirmed by the AI Lead 2026-12-20 | (a) the role of the signed-in user comes from `GET /api/auth/me` under the session's own cache key, so `features/assets` does not import `features/auth` (feature-boundary rule); (b) the photo URL carries `?v=<version>` so a replaced photo is not served from the browser cache; the photo endpoint **ignores the query** and keeps its cache headers (test `TC067_PhotoWithAVersionQuery_…`); (c) archive does not change `updated_at`: data-model.md has no rule for it, so this is a decision of D-57, not a citation; (d) a 404 on archive (unknown or already archived) shows "Could not delete asset", not a success |

## T-12 — Search and list end to end (S7)
**Goal.** Arabic-aware search with filters, paging and URL state.
**Closes.** TC-054, TC-055, TC-056, TC-057, TC-059, TC-077 (part: `q`, `page`, dates, category ids).
**Read.** FR-27–FR-30, FR-33, ADR-009 v1.1, api-contract v1.3 `GET /assets` + validation table, data-model indexes, prototype SCR-04 (toolbar, chips, date range, mobile filter sheet, paging, empty state), ui-spec §13 focus rules.
**Fixed decisions.** `IAssetSearch` with `PgTrigramAssetSearch`: `search_text ILIKE '%' || normalised(q) || '%'` (escaped, parameterised) using the trigram index, `ArabicText` from T-06 (TC-055 owned here: integration cases plus the unit part); filters AND-combined; 20 per page, newest first, order `registered_at DESC, id DESC`; filters in the URL query; **date range as api-contract v1.3 — Riyadh calendar days, `to` inclusive**; the SPA accepts the TC-057 formats and sends ISO dates.
**Parts.** 1. Query + endpoint + tests — check: TC-054, TC-055, TC-056, TC-077 search cases, the 00:30-Riyadh fixture of TC-057. 2. List screen, filters, sheet, URL state + E2E — check: TC-057, TC-059.
**Errors / edge cases.** `from > to` shows the ui-spec §6 "Date range" text on the field; `%`, `_` and quotes are matched literally.
**Depends on.** T-08, T-05 · **Unblocks.** T-13, T-15.

**Decisions added during the build (2026-12-20, AI Lead, D-53 — Q1–Q5 answered before coding; Q6–Q9 were agent choices made in part 2, confirmed by the AI Lead 2026-12-20, Q6 changed).**
| # | Question | Decision |
|---|---|---|
| Q1 | Query format of the list arrays | Repeated keys without brackets: `categoryIds=1&categoryIds=2&statuses=GOOD`; the browser URL uses the same names as the API (`q`, `categoryIds`, `statuses`, `from`, `to`, `page`) |
| Q2 | `q` | At most 100 characters on the raw value (longer → 400 `INVALID_VALUE` on `q`); trimmed; blank = no text filter; otherwise `ArabicText.Normalise`; `\`, `%` and `_` escaped so they match literally (`ILIKE … ESCAPE '\'`) |
| Q3 | `from` after `to` | 400 with `INVALID_VALUE` on **both** `from` and `to`; both are ISO `YYYY-MM-DD` dates (Riyadh calendar days, `to` inclusive) |
| Q4 | Other limits | `page` 1–10,000 (default 1); at most 50 `categoryIds` and 50 `statuses`; statuses are the three enum values; an unknown category id → 400 `INVALID_VALUE` on `categoryIds` |
| Q5 | Shape and place | `{ items: AssetListItem[], total, page }`, `AssetListItem` = id, assetNumber, name, categoryId, status, registeredAt, hasPhoto (never photo path, archive fields or search text); `Shared/IAssetSearch` (port), `Infrastructure/PgTrigramAssetSearch`, `Shared/SearchPattern`, `Shared/RiyadhCalendar`, `Features/Search` (endpoint + input rules); `GET /api/assets` is `SignedIn` in RoleMatrix |
| Q6 | Category filter control | **Multi-select** (ui-spec §SCR-04 filter bar "Category multi-select"; api-contract `categoryIds[]`): a checkbox menu on the toolbar, the same checkboxes in the mobile sheet; one removable chip per chosen category. Confirmed by AI Lead 2026-12-20 after the agent checked ui-spec (the first build used the prototype's single select and was replaced) |
| Q7 | Mobile filter sheet | Collects changes and applies them when it closes («Show results», ✕, Esc, backdrop), as the prototype; focus trapped, returns to the Filters button (ui-spec §13). Confirmed by AI Lead 2026-12-20; ui-spec shows no separate Apply/Clear in the sheet, so none added (Clear stays on the filter bar) |
| Q8 | Date range fields | Validated on leaving the field or Enter: not a real date → `badDate` under the field; start after end → ui-spec §6 "Date range" text under the field changed, nothing applied; typed text is shown in the canonical `DD/MM/YYYY` form once applied. Confirmed by AI Lead 2026-12-20; confirmed by AI Lead 2026-12-20, text added to §6 (ui-spec 1.4.5, D-55): a date that does not exist → «Enter the date as DD/MM/YYYY» (the prototype's `badDate`, wording unchanged) |
| Q9 | Rows and list/map toggle | Asset number is a real link (the row click is a convenience); cards on phones; four icons (filter, cal, back, fwd) kept in the feature, not in the shared icon set; the Map/List toggle is left to T-13 (it owns `/map`). Confirmed by AI Lead 2026-12-20 |

## T-13 — Map end to end (S8)
**Goal.** Map of active assets with the same filters as the list, measured payload.
**Closes.** TC-050–TC-052, TC-058, TC-084.
**Read.** FR-23–FR-25, NFR-03, ADR-006 v2.1 (incl. CSP details), ADR-014 v2.0 (map module), api-contract `GET /assets/points`, prototype SCR-03.
**Fixed decisions.** Points as `[id, lat, lng, status, categoryId]`, gzip/brotli response compression on; Leaflet + marker clustering (cluster colour = worst status) with **CSS classes per status, no inline `style` attributes** (CSP `style-src 'self'`); legend; popup as React components; tile URL from configuration; list ↔ map share the URL filters; demo seeder `--seed-demo N` (development and test only, never in production) creating N active assets inside the boundary.
**Parts.** 1. Points query + endpoint — check: TC-058. 2. Map screen + E2E — check: TC-050–TC-052. 3. Seeder + payload measurement — check: TC-084 (≤ 300 KB compressed, ≤ 1 s at 10,000).
**Errors / edge cases.** The map sets `data-ready="true"` on its container after the first points render (used by T-15).
**Depends on.** T-12 · **Unblocks.** T-15.

**Decisions added during the build (2026-12-21, AI Lead, D-59 — Q1–Q11 answered before coding as recommended; Q12–Q14 answered in part 2 as recommended).**
| # | Question | Decision |
|---|---|---|
| Q1 | Validation of `GET /assets/points` | Its own rules in `Features/Map/Rules/PointsInput` (the list's `Features/Search` is not edited, TC-074): the list's filter rules without `page` — `q` ≤ 100 raw characters then trimmed and normalised, ISO `from`/`to` with `from > to` → `INVALID_VALUE` on both, at most 50 category ids and 50 statuses, an unknown category id → 400 on `categoryIds` |
| Q2 | Page and order | `page` (and any unknown parameter) is ignored; rows come in the list's order (`registered_at DESC, id DESC`); no cap on rows (NFR-03: every active asset matching the filters) |
| Q3 | Compression | gzip and Brotli for `application/json` and `application/problem+json` for the whole API, also over HTTPS (`UseResponseCompression`), not only for the points route |
| Q4 | `--seed-demo N` | One-shot: migrates, seeds the three categories, appends N (1–100,000) deterministic active assets at nine inland city areas inside the boundary, prints the counts and exits without serving; refused with a clear message unless the environment is Development or Testing (checked before any other start-up work); never deletes |
| Q5 | Where TC-084 is recorded | The measured compressed bytes (Brotli and gzip) and elapsed ms at 10,000 are written to the test output (TRX) of `MapPayloadTests` in CI; the CSV/results file is Phase 05 (T-15 for the 100,000 stretch) |
| Q6 | Results column on the map | Desktop only: the first 100 matching assets with the text «Showing first 100 of N» beyond that (prototype `res.slice(0,100)`); hidden on phones |
| Q7 | Popup content | Fetched when the popup opens (`GET /assets/{id}`, the details cache key): photo or «No photo», number, category, name, status badge, «View details»; an error shows the message with Retry |
| Q8 | Names for assistive technology | Marker: «status, category» (as title); cluster: «Assets: n» in visually hidden text beside the visible count; shape and text, never colour alone (DD-03) |
| Q9 | Default view | Riyadh, zoom 11 (prototype), then `fitBounds` to the points (padding 30, max zoom 15) each time the result set changes; an empty result leaves the view where it is |
| Q10 | Tiles and CSP | One tile URL from `/api/config` as in T-09; no Esri hybrid hosts now |
| Q11 | Tile failure | No notice on the map (SCR-03 «Tiles fail → notice» is not built) |
| Q12 | List ⇄ Map toggle and count | One `SegmentedToggle` in the page header of both `/assets` and `/map` with the result count beside it (on the map the count is every matching asset); the toggle **adds a history entry** and keeps all filters in the URL (page dropped); the filter bar is one shared component (`FilterBar`) used by both screens |
| Q13 | Phones on the map | Map full width (62 vh), no results column; empty result → a banner over the map with «No matching assets» and Clear; a points error → a banner with the message and Retry (all sizes) |
| Q14 | Source of the results column | Pages 1–5 of the existing `GET /assets` with the same filters (100 newest), five requests, sent only when the column is shown; no API change |

## T-14 — Dashboard end to end (S9)
**Goal.** Counts of active assets by status and category, for all users.
**Closes.** TC-061, TC-033 (part: dashboard).
**Read.** FR-31, FR-20, api-contract `GET /dashboard`, prototype SCR-02 (without OE-03 drill-down — future).
**Fixed decisions.** One query with `GROUP BY` on the partial index; numbers formatted per ui-spec §7; no drill-down links (OE-03 future).
**Parts.** 1. Query + endpoint — check: TC-061. 2. Screen + E2E — check: TC-033 dashboard case (a status change shows in the counts).
**Errors / edge cases.** Rows ≥ 44 px at 390 px (RV-AR-10); EN separator per RV-AR-14; router and shared components changed only in a separate small PR first (parallel rule).
**Depends on.** T-08, T-05 · **Unblocks.** T-17.

**Decisions added during the build (2026-12-20, AI Lead, D-58 — Q1–Q4 answered before coding and approved as proposed; Q5–Q6 chosen by the agent and approved by the AI Lead "go with your recommendation" 2026-12-20; the E2E details are agent choices).**
| # | Question | Decision |
|---|---|---|
| Q1 | Shape of `GET /dashboard` | `byStatus` always holds all three statuses (`GOOD`, `NEEDS_MAINTENANCE`, `OUT_OF_SERVICE`), 0 when empty; `byCategory` lists every category (zero included) as `{id, nameAr, nameEn, count}`, sorted by count descending then id ascending on the server; `total` is the sum of the counts. Active assets only. One statement: categories LEFT JOIN active assets over the three statuses with `GROUP BY` (uses `(category_id, status) WHERE NOT is_archived`); no drill-down |
| Q2 | Texts with no Arabic wording (SCR-02 empty and error states) | EN "No assets yet" / "Couldn't load indicators"; AR "لا توجد أصول بعد" / "تعذّر تحميل المؤشرات". Two rows added to ui-spec §6 and read by `extract-strings` as `dashEmpty` / `dashLoadError` (own small PR first, plan §0b); the generated JSON is regenerated, never typed |
| Q3 | "Updated hh:mm" and refresh | The time is the browser's clock when the response arrived (query `dataUpdatedAt`), in Riyadh time, digits per UI language. A manual "Refresh data" button re-fetches; no live refresh (FR-31) |
| Q4 | Number separators | `formatNumber` (ui-spec §7): EN `1,234`, AR `١٬٢٣٤` |
| Q5 | Admin-only "Add asset" on the dashboard (no cross-feature import; lint `feature-boundaries`) | The dashboard reads `GET /api/auth/me` itself with the session's query key, so the cache is shared and no request is added. The empty state's "Add asset" links to `/assets/new` (navigation, not drill-down) |
| Q6 | TC-033 dashboard case and the 390 px row check (agent choices in part 2) | E2E setup creates its category and asset through the API; the status change is the existing `PUT /api/assets/{id}` with the read version; the counts are compared with `GET /api/dashboard` at the same moment, because the Playwright tests run in parallel on one database. A second test checks rows ≥ 44 px at 390 px (RV-AR-10) |

## T-15 — Performance proof (S10)
**Goal.** Measured evidence for NFR-03/04.
**Closes.** TC-053, TC-060.
**Read.** NFR-03, NFR-04, test-strategy §performance, data-model indexes.
**Fixed decisions.** Seed 10,000 (and 100,000 stretch) with T-13's seeder; measure with Playwright timings and `EXPLAIN (ANALYZE, BUFFERS)`; "map page usable" (TC-053) = from navigation start until the map container has `data-ready="true"` **and** a pan of the map is answered by a new render; record machine, data size and results in the results file.
**Parts.** 1. Seed + measure search — check: TC-060. 2. Measure map page — check: TC-053 with the end point above.
**Depends on.** T-13 · **Unblocks.** T-17.

**Decisions added during the build (2026-12-21, BO, D-62 — answers received before implementation).**
| # | Question | Decision |
|---|---|---|
| Q1 | Measuring environment for NFR-03/04 | Use the GitHub-hosted `ubuntu-latest` CI runner. Record each run's runner image/OS version, architecture, CPU and RAM where exposed; results describe that runner only and are not a general or production-machine guarantee |
| Q2 | 100,000-asset stretch run | Separate manual run, not part of this PR's required 10,000-asset CI measurements |
| Q3 | Results location | Record TC-053/TC-060 rows in `docs/05-qa/results/v0.1.csv`; put detailed measurements, machine/data-size details and query plans in `docs/05-qa/results/evidence/`, linked from the rows |
| Q4 | TC-060 representative query | Search `Demo asset 09999` with the category assigned to that asset by T-13's deterministic seeder and status `NEEDS_MAINTENANCE` |
| Q5 | CI sequence with no local Docker | Open one draft PR after Part 1 to run its CI check, then add Part 2 to the same PR |
| Q6 | TC-053 "pan answered by a new render" and viewport | Pan = a mouse drag of 96 × 64 px on an unobstructed part of the map; answered when the bounding box of at least one visible marker or cluster has changed and one animation frame has completed. Viewport 1366 × 768 (Chromium), the same as the TC-081 visual baseline |

## T-16 — Backup and restore (S10)
**Goal.** One script and guide that restore everything.
**Closes.** TC-069.
**Read.** NFR-09, ADR-010 (photo volume), ADR-004 (operations), ADR-007 v2.2 (Data Protection keys and certificate).
**Fixed decisions.** `scripts/ops/backup` = `pg_dump -Fc` + tar of the photo volume into one dated folder; `scripts/ops/restore` into an empty environment; guide in `docs/06-release/backup-restore.md`. The Data Protection certificate is **not** in the backup: the guide says to keep it with the other secrets, and that restoring without it gives a new key ring (everyone signs in again; no data lost).
**Parts.** 1. Scripts + guide — check: from the seeded source environment the backup folder holds a dump that `pg_restore --list` reads and a full-volume tar whose regular-file count equals the number of physical photo files (originals and thumbnails). 2. Restore run (agent) + AI Lead checks the restored data once — check: TC-069.
**Depends on.** T-08 · **Unblocks.** T-18.
**Decisions added during the build (2026-12-21, BO, D-60 — answers to questions sent before implementation).**
| # | Question | Decision |
|---|---|---|
| Q1 | Script language and backup folder layout | Bash scripts; `backups/YYYY-MM-DD_HH-mm-ss_UTC/` with the database dump, full photo-volume tar, and non-secret verification manifest. `backups/` is git-ignored |
| Q2 | Photo volume name | Keep the Compose logical volume `photos`; each isolated Compose project gets its own project-prefixed physical volume |
| Q3 | How to create a reproducible seeded source | `scripts/ops/seed-for-backup-check` starts `docker compose -p geoassets-t16 up -d`, reads the first-admin credentials from the running app environment without printing them, signs in through the local API, creates 2 categories and 20 unique active assets inside the boundary, and uploads photos to 3 assets. No dependency on T-13's demo seeder or id 1 |
| Q4 | Before-state evidence and network use | Capture DB counts for users, categories, assets and photo-bearing assets, plus the SHA-256 of one photo fetched from the app. Loopback API requests are allowed for setup/evidence; no external network calls |
| Q5 | Restore environment and Data Protection | Stop the source containers without deleting their volumes before starting the target project because Compose publishes fixed ports 5432/8443. Restore into empty project `geoassets-t16-restore`, reject a non-empty DB, and use a separately generated Data Protection certificate; the original certificate is not backed up, so old sessions are invalid and users must sign in again |
| Q6 | Physical file count in the photo tar | Each photo-bearing asset has an original and a derived thumbnail. Count both as physical files: 3 photo-bearing assets produce 6 files in the full-volume tar; restore checks that users, categories, assets and photo-bearing-asset counts match, and that the sample photo endpoint returns the same SHA-256 |
| Q7 | How to validate Part 1 without a local Docker runtime | Run the seeded source and backup check in a dedicated CI job with a 10-minute timeout and isolated `geoassets-t16` Compose project; Part 2's CI route is fixed separately in Q8 |
| Q8 | How to complete Part 2 when Docker is unavailable, and what satisfies the one-time check | Run restore in a 10-minute isolated CI job using `geoassets-t16` and `geoassets-t16-restore`, each with project-scoped `db-data` and `photos` volumes, sequentially reusing host ports 5432/8443. Stop the source containers without deleting volumes, restore only into an empty target with a fresh Data Protection certificate, check counts, photo SHA-256 and admin login, upload non-secret evidence including the sample photo, and tear down both projects and volumes. The AI Lead accepts the CI evidence artifact for the one-time check; no interactive environment is retained |

## T-17 — Full regression (S10)
**Goal.** Everything required passes on the release build, including the TCs that span several screens.
**Closes.** TC-033, TC-046, TC-065, TC-070, TC-071, TC-072, TC-077, TC-080, TC-081.
**Read.** LIFECYCLE §2, test-cases.md (all), WORKFLOW (G5).
**Fixed decisions.** Owner of the TCs split into parts: confirms every part is green and adds the surfaces no earlier task had — TC-033 list and map points; TC-046 gone from list, map, search and dashboard; TC-065 lists, map popups, cluster labels, proximity panel; TC-077 all parts; TC-081 every screen. All E2E on Chrome and Edge (branded channels) and Firefox, plus 390 px; manual: TC-072 Safari on a real iPhone and a keyboard spot-check (TC-071); results in the results file with commit, date, tester, evidence; `test-report.py` on the release commit.
**Parts.** 1. Cross-screen TCs — check: TC-033, TC-046, TC-065, TC-077, TC-081 green. 2. Automated regression — check: TC-070, TC-080 and every earlier E2E green on all three browsers. 3. Manual checks — check: TC-071, TC-072 recorded with evidence. 4. Test report (G5 input) — check: `test-report.py` on the release commit shows 100 % of required TCs passed.
**Depends on.** T-15, T-14, T-11, T-10, T-07 · **Unblocks.** T-18.

**Decisions added during the build (2026-12-21, AI Lead, issue #32, PR #110, D-63 — agent proposals; the AI Lead's answers are recorded in the decision log; baseline approval is pending).**

| Q | Question | Decision | Why (source) |
|---|---|---|---|
| Q1 | Firefox and TLS on the loopback stack | Firefox leg sets `E2E_INSECURE_LOCAL=1` (ignores TLS errors) on the loopback compose stack only; Chrome and Edge verify TLS. Enterprise roots were tried first and did not work (run 50861284481) | A limitation, recorded in D-63; the fallback was accepted by the AI Lead |
| Q2 | How a TC is decided across browsers | A TC run on chrome, msedge and firefox is Pass only when it passed on all three; any failure elsewhere (.NET, Vitest, Chromium, WebKit) fails it; a missing browser is NotRun and named. Unit tests: `scripts/trace/test_test_report.py` | Part 2 rule; D-63 |
| Q3 | TC-016 on WebKit ×10 | Job `tc016-repeat`: 10 runs, no retry, printed element, colours and ratio. Run 50861284481 (head 4316be3): 9/10; repeat 3 failed on axe `color-contrast` (`input#_r_2_`, fg #72787f, bg #fcfdfc, 4.37, needs 4.5:1). Fix: the test waits for the dialog fade (no tolerance, rule or colour changed); ×10 on webkit, chrome, msedge and firefox. Accepted by the AI Lead after the fix (status below) | AI Lead, part 2 answer 2 and second-round decision 2 |
| Q4 | Baseline source for TC-081 | The prototype `docs/02-product-design/prototype/index.html` at SHA-256 `fd8e1e338dd3…00ef` (committed LF bytes), changelog v1.4.5 (D-41). G2 is not approved; the TC text says v1.4.4 (editorial fix pending). Baselines are **pending AI Lead approval** | `approvals.md` §G2; D-41; D-63 |
| Q5 | Scope of TC-081 | SCR-01…SCR-11 as 12 screen ids (SCR-06 new and edit; SCR-07 delete dialog; SCR-08 proximity included), AR and EN, 1366×768 and 390×844, light, element captures, data masked, 2 % threshold. Left out: map body and tiles (popups in TC-065), dashboard numbers (masked), CR proposals (not approved), dark theme | TC-081; AI Lead decision (data masked) |
| Q6 | Overflow at 390 px on /categories | Not reproduced: the measurement tests passed on all three browsers. The DIAG tests were removed (AI Lead decision 7). No fix | Suspected by the TC-081 report; evidence file `docs/05-qa/results/evidence/T-17-regression-2026-12-21.md` |
| Q7 | Manual checks | TC-071 (keyboard) and TC-072 on iPhone Safari stay NotRun until the AI Lead reports them with the evidence in `docs/05-qa/results/evidence/MANUAL-CHECKS-T-17.md` | TC-071, TC-072; the AI does not mark a manual check passed |

**Status (AI Lead, 2026-12-21).** Q1, Q2, Q5, Q6 and Q7 confirmed by AI Lead 2026-12-21. Q3 accepted by the AI Lead after the fix; the ×10 result is recorded in the evidence file (section 5). Q4 is **not approved**: the AI Lead reviews the new baselines first. These are the AI Lead answers; the wording above ("agent proposals") is the original proposal.

## T-18 — Release v1.0 (S10)
**Goal.** A tagged, documented release that runs on a clean machine.
**Closes.** TC-073.
**Read.** ADR-011 v1.2, NFR-11, release skill (phase-06).
**Fixed decisions.** A fresh CI runner runs the three commands of TC-073; release notes generated from the closed issues of milestone v1.0; tag `v1.0.0`; GitHub Release with the notes and the run guide.
**Parts.** 1. Clean-machine run (CI job) + AI Lead repeats once — check: TC-073. 2. Notes, tag, Release — check: GitHub Release `v1.0.0` with notes and run guide.
**Depends on.** T-16, T-17 · **Unblocks.** G6.

## Dependency review (BO feedback 4 §8; updated after review-08, D-39)
| Change | Why |
|---|---|
| `Shared/ArabicText` is built in **T-06** (first moved from T-12 to T-08, then to T-06) | Arabic category names must be unique after normalisation (TC-021); T-08 (`search_text`) and T-12 (search) reuse it |
| `GET /assets/nearby` inside check built in **T-08**; T-10 adds the list | T-08 (TC-038) and T-09 (map feedback) use it before T-10 |
| Entities read by several features live in `Shared/Domain/` | Search, Map, Proximity, Dashboard, Categories and Auth read `Asset`/`User` without breaking the "no feature references another" rule (TC-074, ADR-003 v4.1) |
| TCs that check several screens are split into parts; the owning task depends on every part (TC-001, 005, 027, 033, 034, 046, 055, 065, 067, 077, 079, 081, 083) | A task can only be Done when its TCs can pass with what exists at that time (LIFECYCLE §2) |
| T-06 → T-08 kept | an asset needs a category (FK) |
| T-10 and T-11 both depend on T-09 only | they can run in parallel (two agents) once the form exists |
| T-12 → T-13 kept | the map reuses the list filters and the URL state |
| T-14 depends on T-08, T-05 only | the dashboard can be built in parallel with S5–S8; the cross-screen part of TC-033 is closed in T-17 |
Parallel candidates (plan §0b rules, incl. the web-side rule): T-06 ∥ T-07; T-10 ∥ T-11 ∥ T-14; T-15 ∥ T-16.
