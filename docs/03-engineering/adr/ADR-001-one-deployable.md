# ADR-001 — One deployable application (modular monolith)
**Status:** Proposed for G3 · **Decision owner:** Osama Alaa (AI Lead) — AI proposal, confirmed by the AI Lead when the G3 pack is sent (RV-GT-21) · **Drivers:** NFR-03, NFR-11, Q52, Q69, Q70 · **Date:** 2026-12-11

## Context
50 accounts, ~10,000 assets, one team member, fixed deadline, a runnable hand-over (not enterprise hosting).

## Options
| Option | For | Against |
|---|---|---|
| **A. One container: API serves the built SPA; one database** | One thing to run, version and test; same-origin cookies (no CORS); simplest hand-over | Front-end and back-end deploy together (fine at this size) |
| B. SPA and API deployed separately | Independent deploys | CORS + cross-site cookie config, two pipelines, no benefit at this scale |
| C. Microservices (assets, users, map…) | Independent scaling | Network calls, distributed data, ops overhead — no requirement needs it |

## Decision
**A.** Code is still split by feature inside the app so a part could be extracted later if ever needed.

## Consequences
+ `docker compose up --build` runs everything. + One CI pipeline. − Scaling is vertical; acceptable for NFR-03 with large margin.

## Verification
How this decision is proven in practice: TC-073 (fresh machine runs with `docker compose up --build`); review-06 RR-01.
