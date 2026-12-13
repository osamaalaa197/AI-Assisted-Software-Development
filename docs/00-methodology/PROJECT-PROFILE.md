# Project profile — GeoAssets
| Version | Date | Status |
|---|---|---|
| 1.0 | 2026-12-12 | Superseded (D-31) |
| 1.1 | 2026-12-13 | Current — ADR versions of plan v5.0, build mode, risk-based reviewers (D-34–D-36) |

The skills in `.claude/skills/` and the methodology files (WORKFLOW, LIFECYCLE, TRACEABILITY, QUALITY-RULES) are **project-independent**. Everything specific to this project is here. To reuse the method on another project: copy `.claude/skills/`, `docs/00-methodology/`, `docs/reviews/README.md`, `scripts/` and `.github/`, then rewrite **only this file** (and CLAUDE.md's project section).

## People and approvals
| Role | Who | Approves |
|---|---|---|
| Business Owner | The manager who issued the assignment | G1, G3, G6, changes to approved baselines |
| AI Lead / Delivery Lead | Osama Alaa | G2 prototype (delegated by the BO, verbal — written confirmation requested) |
| AI | Claude | Nothing |

## Product
| Item | Value |
|---|---|
| Product | GeoAssets — field asset inventory on a map, Arabic-first, web (desktop + mobile) |
| Languages | Arabic (default, RTL) and English (LTR) |
| Domain risks | Geographic correctness (boundary, distances, coordinates), Arabic text handling, role-based access, photo uploads |
| Domain reviewers that apply | review-03-gis, review-04-security, review-05-arabic-ux, once each in Phases 04–06; review-01 + review-07 at G6 (WORKFLOW risk-based set) |

## Technology (ADRs)
.NET 10 / ASP.NET Core (ADR-002), one back-end project organised by feature (ADR-003 v4.0), ASP.NET Core Identity (ADR-007 v2.0), PostgreSQL 17 + PostGIS (ADR-004 v3.0), React 19 + TypeScript with screens converted from the prototype (ADR-005, ADR-014 v2.0), Leaflet (ADR-006 v2.1), boundary ADR-008 v2.0, one repo / one app container + DB (ADR-001, ADR-015). **Build mode (plan v5.0):** the AI agent builds each task; the AI Lead directs and reviews.
Company context: teams work with .NET, React, Oracle, SQL Server.

## IDs used
BR, FR, NFR, R (business rules), A (assumptions), Q / C (BO answers), OE (optional enhancements), CR (future proposals), FEAT, US, AC (`AC-nn.k`), SCR, DD, ADR, T, TC (`TC-nnn`), BUG, D (decisions). Scheme: TRACEABILITY.md.

## Risk areas that trigger an independent review (WORKFLOW "Choosing reviews")
Authentication, sessions, roles · inside-KSA and proximity rules, coordinates · Arabic search and text display · photo upload · data model and migrations · anything touching cost/licences (Q71).
