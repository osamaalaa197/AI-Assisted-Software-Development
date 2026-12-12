# ADR-015 — Repository topology and deployment architecture
**Status:** Proposed for G3 · **v1.0 (2026-12-12)** · **Decided by:** Osama Alaa (AI Lead) · **Drivers:** ADR-001, NFR-11, Q52, Q53, BO feedback 4.7

## Three different questions
| Question | Means | Our answer |
|---|---|---|
| **Repository topology** | How code is stored in version control (one repo or several) | **One repository** for back-end, front-end, docs, scripts |
| **Application architecture** | How the code is organised inside (layers, features) | Simplified Clean Architecture (ADR-003 v3.0) + feature-based front-end (ADR-014) |
| **Deployment architecture** | What runs where in production | **One application container** (API + built front-end) **+ one PostgreSQL container** (ADR-001) |
They are independent: one repository can produce several deployables, and one deployable can come from several repositories.

## Options — repository
| Option | For | Against |
|---|---|---|
| **One repository (monorepo)** | One PR changes API, UI, tests and docs together; one history for traceability (issues ↔ commits); one CI | All code visible to everyone (fine for one team) |
| Separate repos (api / web / docs) | Independent access and release cadence per team | Cross-repo changes need coordinated PRs; traceability split across repos; more CI to maintain |

## Options — deployment
| Option | For | Against |
|---|---|---|
| **One container serving API + SPA, one DB container** | Same-origin cookies (no CORS), one thing to run and version | Front-end and back-end release together |
| SPA on a web server/CDN + API container | Independent front-end deploys, CDN caching | CORS and cross-site cookie settings, two pipelines |
| Microservices | Independent scaling | No requirement needs it (ADR-001) |

## Decision
One repository; one application container + one database container, started with Docker Compose. Hosting location is outside the current task (Q53).

## How it evolves
| Trigger | Change | Effort |
|---|---|---|
| Several developers | Branch protection, required reviews, `CODEOWNERS` per folder (`/src`, `/web`, `/docs`), path-filtered CI jobs | Configuration only |
| Front-end must deploy on its own | Build `web/` into its own nginx container; API keeps `/api`; same repo | ≈ 1 day (CORS/cookie settings, second pipeline) |
| A separate team owns the front-end with its own cadence | Split `web/` into its own repo, keep the OpenAPI contract as the interface | ≈ 1–2 days |
| A busy module must scale alone | Extract it from the monolith behind its existing port (ADR-003) | Per module, planned when measured (ADR-012) |

## Consequences
+ Simplest start; nothing in the code prevents the later splits. − Releases are joint until a split is needed.

## Verification
TC-073 (one-command start on a fresh machine); CI runs back-end and front-end jobs from the same commit.
