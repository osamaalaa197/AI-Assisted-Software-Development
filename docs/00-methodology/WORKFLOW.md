# GeoAssets Delivery Workflow
| Version | Date | Status |
|---|---|---|
| 1.4 | 2026-12-13 | Superseded — lean review set (D-32) |
| 1.6 | 2026-12-14 | Current — task-level technical specs written before G3 (QR-15, review-08); the agent no longer writes a design note after G3 (D-38, D-39) |
| 1.5 | 2026-12-13 | Superseded — risk-based review set (5 runs in Phases 04–06: security, GIS, Arabic UX, G6 gate + pack), completion rule from LIFECYCLE §2, methodology-time target ≤ 15 % (D-34, D-36) |

A gated, six-phase lifecycle. Each phase has a skill that tells the AI exactly how to work, what to produce, and how to check its own output. A phase closes only when its **exit gate** passes.

```
BRD ─► 01 Business Analysis ─[G1 BO approval]─► 02 Product Design ─[G2 BO approval]─►
03 Engineering Plan ─[G3 BO approval]─► 04 Implementation ─[G4 tests green]─►
05 QA ─[G5 all required tests pass, no open critical/major defects]─► 06 Release ─[G6 BO acceptance]
```

| # | Phase | Skill | Inputs | Deliverables | Exit gate |
|---|---|---|---|---|---|
| 01 | Business Analysis | `phase-01-business-analysis` | BRD | BRD analysis, BO Q&A, SRS (FR/NFR), feature catalogue, user stories + acceptance criteria, glossary | **G1**: BO approves SRS; all blocking questions answered |
| 02 | Product Design | `phase-02-product-design` | Approved SRS | Personas, user flows, sitemap, wireframes / clickable prototype, UI spec | **G2**: BO approves design; every FR maps to a screen |
| 03 | Engineering Planning | `phase-03-solution-design` | SRS + design | Architecture, ADRs, data model, API contract, implementation plan (tasks + estimates), **task-level technical specs** (task-specs.md, QR-15), test strategy | **G3**: BO approves plan; every FR maps to a task |
| 04 | Implementation | `phase-04-implementation` | Plan | Working code, unit/integration tests, seed data, README | **G4**: all tasks Done per LIFECYCLE §2 (every listed required TC passes), CI green, lint clean |
| 05 | Testing & QA | `phase-05-qa` | Build + SRS | Test plan, test cases, execution report, defect log, traceability matrix | **G5**: LIFECYCLE §2 — coverage, execution and pass 100 % of required TCs (priority never excuses a failure), no open Critical/Major defect |
| 06 | Release & Delivery | `phase-06-release` | QA-passed build | Tagged release, run guide, release notes, final report | **G6**: BO runs the app from the guide and accepts |

## Traceability chain (agreed with the participant, 2026-12-11)
`Business Analysis ➔ Requirements ➔ Features ➔ Planning ➔ Tasks ➔ Design ➔ Testing ➔ Implementation ➔ Bugs ➔ Releases`
- **Planning** = product design (SCR, G2) + technical decisions and plan (ADR, G3).
- **Design** = the task's section in `docs/03-engineering/task-specs.md`, written **before G3** and linked from the task issue; the agent asks the AI Lead about anything it does not fix (QR-15).
- **Testing before Implementation** = test cases (TC) are written from acceptance criteria before code; a task is done when its TCs pass.
- Delivery is **feature by feature** (vertical slices S0–S10) with releases v0.1…v1.0.
Full model and GitHub mapping: [TRACEABILITY.md](TRACEABILITY.md); BO-facing explanation: [technical-plan.md](../03-engineering/technical-plan.md).

## Independent reviews — risk-based set (v1.5, 2026-12-13, D-32, D-34)
Reviews found real defects (review log: 10 Blockers, 40 Majors in 5 runs), but running seven reviewers on everything costs more than it returns. Since most of what the traceability and AI-output reviewers checked by reading is now **checked automatically in CI**, the set is reduced:

| Check | How it runs now | When |
|---|---|---|
| Requirement chain, numbers, stale generated files, methodology consistency (was review-02) | **Automated**: CI job `traceability` — `check-methodology.py` (skills, workflow, links), `check-coverage.py` (AC/FR/BR/NFR → required TC, coverage block), generators must leave no diff (plan coverage, critical path, totals, stopping points, backlog, matrix), `approvals-hashes.py --check` (approved files changed after approval are recorded); on `main` also `check-backlog-sync.py` (GitHub issues = backlog). **Not automated:** figures typed in prose (e.g. in BO-facing summaries) — review-01 checks them at each gate (GR-17) | Every PR |
| Each AI output against its criteria (was review-07 on every item) | AI Lead's PR checklist + automated checks; [review-07](../../.claude/skills/review-07-ai-output/SKILL.md) on a **sample of 1 ordinary PR in 6** and on every gate pack | Per PR / gate |
| Release readiness (was review-06) | Its checklist is run inside the G6 gate review | G6 |
| **[review-04-security](../../.claude/skills/review-04-security/SKILL.md)** | Independent agent | **Once**, after S4 is merged (before v0.3 is released): sign-in, sessions, roles, photo upload — the risk areas; closes RV-SEC-26 |
| **[review-03-gis](../../.claude/skills/review-03-gis/SKILL.md)** | Independent agent | **Once**, after S5: boundary, proximity, coordinates (the map display after S8 is covered by E2E and the G6 review) |
| **[review-08-task-specs](../../.claude/skills/review-08-task-specs/SKILL.md)** | Independent agent | **Once before G3** on all task specs; during Phase 04 only on a task whose spec changed (scoped) — risk: an agent inventing decisions |
| **[review-05-arabic-ux](../../.claude/skills/review-05-arabic-ux/SKILL.md)** | Independent agent | **Once**, on the v0.4 build **online** (real tiles and font, RV-AR-21): all screens are conversions of a prototype already reviewed three times |
| **[review-01-gate](../../.claude/skills/review-01-gate/SKILL.md)** + review-07 on the pack | Independent agent, last | **G6 only** (G4 = CI green; G5 = generated test report, checked inside G6) |

**Planned for Phases 04–06: 5 independent runs** (security, GIS, Arabic UX, G6 gate + pack). Each run is tied to a named risk in PROJECT-PROFILE; a run is **added** only when a change touches a risk area again (e.g. a new upload type), never because the cycle has a slot (BO feedback 3 §2). Tokens and minutes are logged per run (review-log).

### Findings become rules and checks, not repeat reviews (BO feedback 3 §2)
| Kind of finding (review log) | Now prevented by |
|---|---|
| Untraced requirements, stale numbers, stale generated files | CI: `check-coverage.py`, generators must leave no diff, coverage blocks generated (QR-04) |
| Approved document changed without record | CI: `approvals-hashes.py --check` |
| GitHub issues not matching the plan | CI: `check-backlog-sync.py` on `main` |
| Keyboard, focus, contrast, labels, duplicate ids | axe in every E2E + TC-071 focus cases + design-system lint (phase-04 skill) |
| Security controls missing in a design | Checklist items added to the phase-03/04 skills from RV-SEC findings (QR-05…QR-09) |
| Figures claimed without proof | "Proven / expected / estimate" label required in ADRs and packs (QR-13) |
| Prose in a BO pack that misstates approvals or decisions | review-07 on the gate pack (only BO-facing documents) |

**Order at a gate:** domain reviews due at that point → fixes → re-review of failed findings → **review-01 last** → BO decision → tag.
**Rule:** a gate is not presented while a due review is missing or has an open Blocker.

### Keeping the method proportionate (QR-12)
Time spent on methodology (reviews, gate packs, process documents, process scripts) is logged with phase `00` in TIME-LOG; fixing a product document or the prototype after a review is logged on its own phase, and `time-share.py` also prints the share with those fixes counted as methodology. The current share is computed by `python3 scripts/trace/time-share.py` (never typed by hand, QR-04); phases 00–03 were well above target. The target from Phase 04 is **≤ 15 %**, checked at each slice calibration. Above target → drop or automate a step, never skip tests.
Risk areas of the current project: PROJECT-PROFILE.md.

### After a FAIL (QR-07)
The author fixes, then a **re-review** runs in a fresh context, scoped to the findings of the failed report, and is saved as a new report. Findings are closed only by that re-review.

### Review log (QR-08)
Every run is added to [`docs/reviews/review-log.md`](../reviews/review-log.md): date, reviewer, scope, verdict, findings by severity, tokens and minutes. This is the data for "cost vs value" (BO feedback 9.5).
**Phases 01–03 were completed before these skills existed;** they were reviewed retroactively on 2026-12-11 (all FAIL, fixed — D-23) and are re-reviewed before G3 is presented (QR-07).

**Precedence and project specifics:** [QUALITY-RULES.md](QUALITY-RULES.md) (order of precedence, rules learned) · [PROJECT-PROFILE.md](PROJECT-PROFILE.md) (everything specific to this project).

## Work item lifecycle
Statuses, Definition of Done, feature acceptance, bugs and reopening, test results and the single source of truth for each fact: **[LIFECYCLE.md](LIFECYCLE.md)**.

## Working loop inside each phase
1. **Load** the phase skill and its inputs.
2. **Plan** the deliverables (short checklist).
3. **Draft** with AI.
4. **Self-review** with the skill's checklist; fix gaps.
5. **Escalate** open questions to the BO (`docs/decisions/bo-queries.md`).
6. **Review**: run the independent reviews required for this phase (matrix above); review-01-gate last.
7. **Gate**: present to BO with the review reports; record the decision in `DECISION-LOG.md`.
8. **Commit** and tag `phase-0N-approved`.

## Change control
A change request after a gate is logged as `CR-nn` in the decision log, impact-assessed against the traceability matrix, and approved by the BO before work.

## Quality controls on AI output
- Traceability IDs are mandatory and cross-checked at G2, G3 and G5.
- Assumptions are explicit and tracked until resolved.
- Code is reviewed by a second AI pass (code-review) before merge.
- Tests, not claims, define "done".
