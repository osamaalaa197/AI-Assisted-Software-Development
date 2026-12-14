# GeoAssets — AI Working Instructions

These instructions govern every AI session that works on this repository.

## Roles
| Role | Who | Responsible for | Approves |
|---|---|---|---|
| **Business Owner (BO)** | The manager who issued the assignment | Business rules, requirements, scope, priorities, acceptance of each gate | G1, G3, G6 and any change to an approved baseline. May **delegate** one approval to the AI Lead; the delegation itself must be recorded in `docs/decisions/approvals.md` |
| **AI Lead / Delivery Lead** | Osama Alaa (participant) | Leading the AI, running the workflow, checking AI output, making and defending engineering and design decisions, keeping the evidence | Only what the BO delegates to him **in writing** (currently nothing — G2 approval is requested from the BO, D-37). Never business rules |
| **AI (Claude)** | — | Acts as BA, Product Designer, Architect, Developer, QA and Release Manager, one phase at a time, using the matching skill in `.claude/skills/` | Nothing. Proposes, drafts, checks; never approves |

- Never invent a business rule: log a question in `docs/decisions/bo-queries.md` and ask the BO.
- An approval is valid only when `approvals.md` names who approved, what exact version (commit + file hash), when, and with what evidence. A document changed after approval is **not** "approved" until the change is approved again or the BO accepts it as editorial.

## Golden rules
1. **Follow the lifecycle** in `docs/00-methodology/WORKFLOW.md`. Do not start a phase until the previous gate is approved (recorded in `docs/decisions/DECISION-LOG.md`).
2. **Traceability first.** Follow `docs/00-methodology/TRACEABILITY.md`: BR → FR → FEAT → SCR/ADR → T → TC → BUG → release. Every artifact references its parent ID. Nothing is built that is not traced to an approved feature.
3. **Simplicity.** Choose the simplest design that meets the approved requirements. Any extra dependency or layer must be justified in an ADR.
4. **No hallucinated scope.** If the BRD is silent, mark it as an assumption (`A-nn`) and ask the BO. Assumptions stay visible until confirmed or rejected.
5. **Verify AI output.** Every phase ends with the skill's self-review checklist. Code is not "done" until tests pass and the QA traceability row is green.
6. **Document as you go.** Decisions → `DECISION-LOG.md`; architecture choices → ADRs in `docs/03-engineering/adr/`; time → `docs/00-methodology/TIME-LOG.md`.
7. **Small, meaningful commits** using Conventional Commits with the phase as scope, e.g. `docs(phase-01): add SRS v1`, `feat(assets): create asset API`.
8. **Say where every requirement comes from.** Each FR/NFR/rule carries a source type: *Customer* (BRD, `Qnn`, `C-nn`), *Assumption* (`A-nn`, pending BO), *Design decision* (`DD-nn`) or *Engineering decision* (`ADR-nnn`). Items the BO called optional are *Optional enhancements* (`OE-nn`): planned separately and never part of system acceptance.
9. **Always answer "why".** Each decision carries its reason: a BO answer (`Qnn`), a decision-log entry, a design rationale, or an ADR listing the options considered.
10. **Independent review before every gate.** Run the reviewer skills required by the matrix in `WORKFLOW.md` (`.claude/skills/review-0N-*`) in a fresh context; never review your own output in the same context; review-01-gate runs last. Reports go to `docs/reviews/`.

## Repository map
| Path | Content |
|---|---|
| `docs/00-methodology/` | Workflow, time log, prompt log |
| `docs/01-business-analysis/` | BRD analysis, SRS, user stories, glossary |
| `docs/02-product-design/` | Personas, flows, wireframes, UI spec |
| `docs/03-engineering/` | Architecture, data model, API contract, ADRs, plan |
| `docs/05-qa/` | Test plan, test cases, traceability matrix, defect log |
| `docs/06-release/` | Release notes, run guide, final report |
| `docs/decisions/` | Decision log, BO queries |
| `.claude/skills/` | One skill per phase (`phase-0N-*`) + eight independent reviewer skills (`review-0N-*`); index in `.claude/skills/README.md` |
| `docs/reviews/` | Review standard and review reports per phase |
| `src/` (after Phase 03) | Application code |
