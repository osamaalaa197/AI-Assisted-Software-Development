# Skills index
Two kinds of skills guide the AI. They are **project-independent**: project specifics live in `docs/00-methodology/PROJECT-PROFILE.md`, rules learned from past findings in `QUALITY-RULES.md`. Every skill states **inputs, steps, outputs, a checklist and pass/fail (or exit) criteria**.

## Phase skills — how to do the work
| Skill | Phase | Main outputs | Exit |
|---|---|---|---|
| [phase-01-business-analysis](phase-01-business-analysis/SKILL.md) | 01 | BRD analysis, BO queries, SRS, features, user stories, glossary | G1 |
| [phase-02-product-design](phase-02-product-design/SKILL.md) | 02 | Personas, flows, sitemap, UI spec, screen specs, prototype | G2 |
| [phase-03-solution-design](phase-03-solution-design/SKILL.md) | 03 | Architecture, ADRs, data model, API, plan, task-level technical specs (template), test cases | G3 |
| [phase-04-implementation](phase-04-implementation/SKILL.md) | 04 | Code + tests per task, feature by feature | G4 |
| [phase-05-qa](phase-05-qa/SKILL.md) | 05 | Test execution, defect log, matrix | G5 |
| [phase-06-release](phase-06-release/SKILL.md) | 06 | Release, run guide, final report | G6 |

## Reviewer skills — independent checks
Standard (severity, verdicts, template, independence): [docs/reviews/README.md](../../docs/reviews/README.md). When each runs: matrix in [WORKFLOW.md](../../docs/00-methodology/WORKFLOW.md#independent-reviews-added-2026-12-11-proposed-by-the-participant).

| Skill | Priority | Checks | Checklist IDs | Fails when (summary) | Output |
|---|---|---|---|---|---|
| [review-01-gate](review-01-gate/SKILL.md) | Very high | Phase complete, decisions, time, risks, other reviews | GR-01…17 | Missing deliverable, self-approval, open Blocker in any review | `docs/reviews/phase-0N/01-gate-*.md` |
| [review-02-traceability](review-02-traceability/SKILL.md) | Automated (CI) — manual run only on request | Requirement chain, document consistency, GitHub links | TR-01…15, DC-01…04, GH-01…06 | Must FR unlinked, invented item, wrong/contradictory number, missing approval record or GitHub artefact | `02-traceability-*.md` |
| [review-03-gis](review-03-gis/SKILL.md) | High | CRS, coordinate order, metres, 10 m rule, KSA boundary, indexes, GPS accuracy | GIS-01…15 | Wrong data or rule, missing edge-case tests | `03-gis-*.md` |
| [review-04-security](review-04-security/SKILL.md) | High | Auth, sessions, roles, IDOR, input/XSS, uploads, privacy, secrets, deps | SEC-01…19 | Core control missing or High/Critical vulnerability | `04-security-*.md` |
| [review-05-arabic-ux](review-05-arabic-ux/SKILL.md) | High | RTL/LTR, mixed text, digits, dates, plurals, search, a11y, mobile | AR-01…15 | Core flow broken in Arabic or inaccessible | `05-arabic-ux-*.md` |
| [review-06-release](review-06-release/SKILL.md) | Folded into G6 gate review | Clean install, config, DB, backup, evidence, notes | RR-01…13 | Doesn't run from scratch, no backup, open Critical/Major | `06-release-*.md` |
| [review-07-ai-output](review-07-ai-output/SKILL.md) | BO-facing gate packs (G3, G6) | Each AI output vs acceptance criteria and evidence | AI-01…10 | Invented scope, false reference, wrong number, missing/failing tests | PR comment or `07-ai-output-*.md` |
| [review-08-task-specs](review-08-task-specs/SKILL.md) | High | Task-level technical specs are enough for an agent to build without inventing decisions | TS-01…08 | A behaviour-, data-, security- or UI-changing choice left to the agent; business decision taken in a spec |

## Reusing the method on another project
| Reuse as is | Rewrite | Keep only if the domain applies |
|---|---|---|
| Phase skills 01–06, review-01, 02, 06, 07; `docs/00-methodology/` (WORKFLOW, LIFECYCLE, TRACEABILITY, QUALITY-RULES); `docs/reviews/README.md`; `scripts/trace/*`, `scripts/github/*`; `.github/` templates and workflow | `PROJECT-PROFILE.md`, the project part of `CLAUDE.md`, the risk-area list | review-03 (geographic data), review-04 (any system with users — usually yes), review-05 (Arabic or RTL UI) |
`scripts/trace/check-methodology.py` (also in CI) checks that skills, workflow and instructions stay consistent: names, required sections, links, every quality rule applied, roles defined.

## Which reviews to run
Lean set since 2026-12-13: four active reviewers (01 gate, 03 GIS, 04 security, 05 Arabic UX) at fixed points; 02 is automated in CI, 06 is folded into the G6 gate, 07 is sampled. Schedule: WORKFLOW.md "Independent reviews — lean set". Each run is logged with its cost in `docs/reviews/review-log.md`.

