# Test Strategy
**Version 1.2 · 2026-12-12 — submitted for Gate G3** (1.1: test cases designed before implementation; 1.2: 80 TCs after the independent reviews, security CI scans added — D-23)

Goal (NFR-11): every Must FR has at least one automated test; tests, not claims, define "done". Phase 05 turns this into numbered test cases (TC-nnn) and the execution report.

## Levels
| Level | Tool | What | Runs |
|---|---|---|---|
| Unit (back-end) | xUnit | Pure rules: Arabic normaliser (every FR-28 rule), asset-number format, R-05 admin rules, upload signature check | every push |
| Integration (API) | xUnit + `WebApplicationFactory` + **Testcontainers (real PostGIS)** | Every endpoint × role (401/403/200), validation codes, KSA boundary, 10 m proximity incl. edit-excludes-self, archive exclusion, search variants, FR-08 next-request effect | every push |
| Unit/component (front-end) | Vitest + Testing Library | Filter state ↔ URL, form validation messages AR/EN, digit formatting (D-11), legend/status rendering | every push |
| End-to-end | Playwright (Chromium + WebKit) on `docker compose` | The 10 G2 review scenarios, mobile (390 px) and desktop | on demand + before release |
| Performance | Seed 10,000 assets; Playwright timing + API timing script | NFR-04: page ≤ 3 s, search/filter ≤ 2 s; conditions documented (machine, data size, network) | before G5 |
| Security | Integration tests + manual checklist (OWASP Top 10 items in NFR-05) | auth bypass, IDOR on ids, CSRF without token, upload of renamed non-image, XSS in names/notes | before G5 |
| Manual | Browsers per NFR-02; accessibility checks (keyboard, contrast) | | before G5 |

## Why real PostGIS in tests
The riskiest rules (≤ 10 m, inside KSA, Arabic partial search) live in SQL. Mocking the database would test nothing that matters, so integration tests run against the same PostGIS image as production via Testcontainers (Docker is already available locally and on GitHub runners).

## Targets
- 100 % of Must FRs covered by ≥ 1 automated test (tracked in the traceability matrix).
- Back-end line coverage ≥ 70 % for `Features/*` and rule classes (indicator, not a goal in itself).
- G5 exit: no open Critical/Major defects.

## Test data
Deterministic seed (fixed random seed) like the prototype; one 10,000-asset dataset for performance; no real personal data.
