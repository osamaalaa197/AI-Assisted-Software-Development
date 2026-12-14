# ADR-011 — Run, build and CI
**Status:** Proposed for G3 · **Decision owner:** Osama Alaa (AI Lead) — AI proposal, confirmed by the AI Lead when the G3 pack is sent (RV-GT-21) · **Current version: v1.2** (2026-12-14: licence-gate scope and order, D-39; body updated to match) · **Drivers:** NFR-11, Q70, GitHub requirement of the assignment · **Date:** 2026-12-11

## Context
The hand-over must be runnable and testable by a reviewer with a few commands (Q70, NFR-11), and the assignment requires GitHub for project management and history.

## Options
| Option | For | Against |
|---|---|---|
| **A. Docker Compose (app + PostGIS), multi-stage Dockerfile; GitHub Actions CI** | Reviewer runs **three commands** (NFR-11 allows ≤ 3); Docker Desktop already installed; same images in CI | Docker needed for the full stack |
| B. Manual install of .NET, Node, PostgreSQL | No Docker | Many steps, version drift — fails "a few commands" |

## Decision
**A.** `cp .env.example .env` → `bash scripts/dev/setup` (certificates, RV-SEC-26) → `docker compose up --build` → app on **`https://localhost:8443`** (HTTPS profile, v1.1; plain HTTP is not exposed). Developer mode: `docker compose up db` + `dotnet watch` + `npm run dev`. CI on every push: build, unit + integration tests (Testcontainers starts PostGIS), front-end tests, Docker image build; E2E on demand.

## Consequences
+ Hand-over and grading are reproducible. − First image build downloads dependencies (a few minutes).

## Verification
How this decision is proven in practice: TC-073; CI status on every PR; review-06 RR-01…RR-05.

## Changes after independent review (v1.1 · 2026-12-12)
- **Run:** `cp .env.example .env` (set the admin user and password) → `bash scripts/dev/setup` → `docker compose up --build` → `https://localhost:8443`. Three commands (NFR-11 allows ≤ 3). The app fails fast with a clear message if a required setting is missing (RV-SEC-02, RV-SEC-11).
- **CI supply-chain gates (T-01):** secret scan (gitleaks), `dotnet list package --vulnerable --include-transitive`, `npm audit --audit-level=high`, container image scan (Trivy), Dependabot; High/Critical findings fail the build; licence inventory `THIRD-PARTY-LICENSES.md` generated and checked against an allow-list (MIT, Apache-2.0, BSD, ISC, PostgreSQL, ODbL for data) (RV-SEC-12, 13, 14).
- **Scope of the licence gate and order (v1.2, 2026-12-14, review-08 RV-TS-04, D-39):** the allow-list gates what **ships in the image** (runtime NuGet packages, npm production dependencies, data files). Development-only packages (tests, lint, build tools — e.g. `@axe-core/playwright`, MPL-2.0) are listed in `THIRD-PARTY-LICENSES.md` but not gated, because they are never in the image; a paid licence is refused in any scope without BO approval (Q71). Order: T-01 adds the NuGet, image and secret gates (TC-079 part); T-03 adds `npm audit` and the npm licence inventory (`license-checker --production` for the gate, full list for the inventory) when `web/` exists, closing TC-079.
- `ASPNETCORE_ENVIRONMENT=Production` in compose: ProblemDetails without exception details (RV-SEC-09).
