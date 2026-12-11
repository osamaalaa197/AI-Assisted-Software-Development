# GeoAssets Delivery Workflow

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

## Traceability chain (manager guidance, 2026-12-11)
BA analysis → Requirements → **Features** → Design + Planning → **Tasks** + **Test cases** → Implementation (linked to tasks) → **Bugs** (linked to features) → **Release** (lists the features shipped). Full model, ID scheme and GitHub mapping: [TRACEABILITY.md](TRACEABILITY.md). Every decision records its *why* (BO answer, design rationale, or ADR).

## Working loop inside each phase
1. **Load** the phase skill and its inputs.
2. **Plan** the deliverables (short checklist).
3. **Draft** with AI.
4. **Self-review** with the skill's checklist; fix gaps.
5. **Escalate** open questions to the BO (`docs/decisions/bo-queries.md`).
6. **Gate**: present to BO; record the decision in `DECISION-LOG.md`.
7. **Commit** and tag `phase-0N-approved`.

## Change control
A change request after a gate is logged as `CR-nn` in the decision log, impact-assessed against the traceability matrix, and approved by the BO before work.

## Quality controls on AI output
- Traceability IDs are mandatory and cross-checked at G2, G3 and G5.
- Assumptions are explicit and tracked until resolved.
- Code is reviewed by a second AI pass (code-review) before merge.
- Tests, not claims, define "done".
