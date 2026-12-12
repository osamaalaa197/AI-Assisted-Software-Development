# Project profile — GeoAssets
| Version | Date | Status |
|---|---|---|
| 1.0 | 2026-12-12 | Current (D-31) |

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
| Domain reviewers that apply | review-03-gis, review-04-security, review-05-arabic-ux (in addition to the generic 01, 02, 06, 07) |

## Technology (ADRs)
.NET 10 / ASP.NET Core (ADR-002), simplified Clean Architecture (ADR-003 v3.0), PostgreSQL 17 + PostGIS (ADR-004 v2.0), React 19 + TypeScript (ADR-005, ADR-014), Leaflet (ADR-006 v2.0), one repo / one app container + DB (ADR-001, ADR-015).
Company context: teams work with .NET, React, Oracle, SQL Server.

## IDs used
BR, FR, NFR, R (business rules), A (assumptions), Q / C (BO answers), OE (optional enhancements), CR (future proposals), FEAT, US, AC (`AC-nn.k`), SCR, DD, ADR, T, TC (`TC-nnn`), BUG, D (decisions). Scheme: TRACEABILITY.md.

## Risk areas that trigger an independent review (WORKFLOW "Choosing reviews")
Authentication, sessions, roles · inside-KSA and proximity rules, coordinates · Arabic search and text display · photo upload · data model and migrations · anything touching cost/licences (Q71).
