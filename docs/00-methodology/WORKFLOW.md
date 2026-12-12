# GeoAssets Delivery Workflow
| Version | Date | Status |
|---|---|---|
| 1.3 | 2026-12-12 | Current — risk-based review selection, re-review rule, review log, precedence (D-31) |

A gated, six-phase lifecycle. Each phase has a skill that tells the AI exactly how to work, what to produce, and how to check its own output. A phase closes only when its **exit gate** passes.

```
BRD ─► 01 Business Analysis ─[G1 BO approval]─► 02 Product Design ─[G2 BO approval]─►
03 Engineering Plan ─[G3 BO approval]─► 04 Implementation ─[G4 tests green]─►
05 QA ─[G5 no open critical/major defects]─► 06 Release ─[G6 BO acceptance]
```

| # | Phase | Skill | Inputs | Deliverables | Exit gate |
|---|---|---|---|---|---|
| 01 | Business Analysis | `phase-01-business-analysis` | BRD | BRD analysis, BO Q&A, SRS (FR/NFR), feature catalogue, user stories + acceptance criteria, glossary | **G1**: BO approves SRS; all blocking questions answered |
| 02 | Product Design | `phase-02-product-design` | Approved SRS | Personas, user flows, sitemap, wireframes / clickable prototype, UI spec | **G2**: BO approves design; every FR maps to a screen |
| 03 | Engineering Planning | `phase-03-solution-design` | SRS + design | Architecture, ADRs, data model, API contract, implementation plan (tasks + estimates), test strategy | **G3**: BO approves plan; every FR maps to a task |
| 04 | Implementation | `phase-04-implementation` | Plan | Working code, unit/integration tests, seed data, README | **G4**: all tasks done, CI/tests green, lint clean |
| 05 | Testing & QA | `phase-05-qa` | Build + SRS | Test plan, test cases, execution report, defect log, traceability matrix | **G5**: 100% FR coverage, no open Critical/Major defects |
| 06 | Release & Delivery | `phase-06-release` | QA-passed build | Tagged release, run guide, release notes, final report | **G6**: BO runs the app from the guide and accepts |

## Traceability chain (agreed with the participant, 2026-12-11)
`Business Analysis ➔ Requirements ➔ Features ➔ Planning ➔ Tasks ➔ Design ➔ Testing ➔ Implementation ➔ Bugs ➔ Releases`
- **Planning** = product design (SCR, G2) + technical decisions and plan (ADR, G3).
- **Design** = a short technical design note in each task's issue before coding.
- **Testing before Implementation** = test cases (TC) are written from acceptance criteria before code; a task is done when its TCs pass.
- Delivery is **feature by feature** (vertical slices S0–S10) with releases v0.1…v1.0.
Full model and GitHub mapping: [TRACEABILITY.md](TRACEABILITY.md); BO-facing explanation: [technical-plan.md](../03-engineering/technical-plan.md).

## Independent reviews (added 2026-12-11, proposed by the participant)
Seven reviewer skills (six proposed by the participant + review-07 added after an external review; Documentation Consistency and GitHub Traceability were merged into review-02) check the work **independently of the author** (fresh context, written criteria, evidence, recomputed numbers). Each has inputs, outputs, a checklist and pass/fail criteria. Shared standard and report template: [docs/reviews/README.md](../reviews/README.md).

| Skill | Priority | 01 BA | 02 Design | 03 Engineering | 04 Implementation | 05 QA | 06 Release |
|---|---|---|---|---|---|---|---|
| [review-01-gate](../../.claude/skills/review-01-gate/SKILL.md) Project Manager & Gate | Very high | ✔ G1 | ✔ G2 | ✔ G3 | ✔ G4 | ✔ G5 | ✔ G6 |
| [review-02-traceability](../../.claude/skills/review-02-traceability/SKILL.md) | Very high | ✔ | ✔ | ✔ | ✔ per release | ✔ | ✔ |
| [review-03-gis](../../.claude/skills/review-03-gis/SKILL.md) | High | ✔ | | ✔ | ✔ S4, S5, S8 | ✔ | |
| [review-04-security](../../.claude/skills/review-04-security/SKILL.md) | High | | ✔ | ✔ | ✔ S1, S3, S4 | ✔ | |
| [review-05-arabic-ux](../../.claude/skills/review-05-arabic-ux/SKILL.md) | High | | ✔ | | ✔ each UI slice | ✔ | |
| [review-06-release](../../.claude/skills/review-06-release/SKILL.md) | High | | | | ✔ each v0.n tag | ✔ G5 | ✔ G6 |
| [review-07-ai-output](../../.claude/skills/review-07-ai-output/SKILL.md) | Very high | ✔ SRS + G1 pack | ✔ design pack | ✔ ADRs, plan, G3 pack | ✔ **by risk** (below) | ✔ test report | ✔ release notes |

**Order at a gate:** domain reviews (02–06 as marked) → fixes / bugs / conditions → **review-01-gate last**, which reads the other reports → recommendation to the BO → BO decision recorded (`D-nn`) → tag.
**Rule:** a gate is not presented to the BO while any required review is missing or has an open Blocker.

### Choosing reviews by risk (QR-08)
Reviews cost time and tokens (measured: a gate review ≈ 215 k tokens, 7 min). They are chosen by what a change touches, not run on everything:
| A change touches… | Required review | Otherwise |
|---|---|---|
| Business rules, roles/permissions, authentication, data model, migrations | review-07 + review-04 (security) | — |
| Spatial rules or coordinates | review-07 + review-03 (GIS) | — |
| Screens, text, language, accessibility | review-05 (Arabic UX) per UI slice | — |
| Ordinary code following an existing pattern | AI Lead review + automated checks (tests, lint, architecture test, `traceability`) | review-07 on a sample: 1 PR in 3 |
| Documents submitted for a gate | review-02 + review-07, then review-01 last | — |
| Cost, licences, external services | review-07 + BO question (Q71) | — |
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
