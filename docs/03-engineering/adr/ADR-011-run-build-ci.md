# ADR-011 — Run, build and CI
**Status:** Proposed for G3 · **Drivers:** NFR-11, Q70, GitHub requirement of the assignment · **Date:** 2026-12-11

## Context
The hand-over must be runnable and testable by a reviewer with a few commands (Q70, NFR-11), and the assignment requires GitHub for project management and history.

## Options
| Option | For | Against |
|---|---|---|
| **A. Docker Compose (app + PostGIS), multi-stage Dockerfile; GitHub Actions CI** | Reviewer runs **one command**; Docker Desktop already installed; same images in CI | Docker needed for the full stack |
| B. Manual install of .NET, Node, PostgreSQL | No Docker | Many steps, version drift — fails "a few commands" |

## Decision
**A.** `docker compose up --build` → app on `http://localhost:8080`. Developer mode: `docker compose up db` + `dotnet watch` + `npm run dev`. CI on every push: build, unit + integration tests (Testcontainers starts PostGIS), front-end tests, Docker image build; E2E on demand.

## Consequences
+ Hand-over and grading are reproducible. − First image build downloads dependencies (a few minutes).

## Verification
How this decision is proven in practice: TC-073; CI status on every PR; review-06 RR-01…RR-05.
