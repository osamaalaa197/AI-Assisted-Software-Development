# GeoAssets Delivery Workflow
| Version | Date | Status |
|---|---|---|
| 1.2 | 2026-12-12 | Current (reviews matrix incl. review-07, D-22) |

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
| [review-07-ai-output](../../.claude/skills/review-07-ai-output/SKILL.md) | Very high | ✔ each document | ✔ each document | ✔ each document | ✔ **each task PR before merge** | ✔ each report | ✔ each document |

**Order at a gate:** domain reviews (02–06 as marked) → fixes / bugs / conditions → **review-01-gate last**, which reads the other reports → recommendation to the BO → BO decision recorded (`D-nn`) → tag.
**Rule:** a gate is not presented to the BO while any required review is missing or has an open Blocker.
**Phases 01–03 were completed before these skills existed;** they are reviewed retroactively before G3 is presented (see DECISION-LOG D-21).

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
