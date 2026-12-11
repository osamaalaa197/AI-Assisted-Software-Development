# Traceability Model

Every artifact links **back** to the thing that justified it and **forward** to the thing that delivers or verifies it. Nobody builds anything that is not traced to an approved requirement, and every "why" has a written answer.

```mermaid
flowchart LR
  BRD[BRD] --> BA[BA analysis<br/>Q&A with BO]
  BA --> REQ[Requirements<br/>BR / FR / NFR]
  REQ --> FEAT[Features<br/>FEAT-nn]
  FEAT --> DES[Design<br/>SCR-nn screens]
  FEAT --> PLAN[Planning<br/>ADR-nnn decisions]
  DES --> TASK[Tasks<br/>T-nn]
  PLAN --> TASK
  FEAT --> TC[Test cases<br/>TC-nn]
  TASK --> IMPL[Implementation<br/>commits / PRs]
  TC --> RUN[Test execution]
  RUN --> BUG[Bugs<br/>BUG-nn → FEAT]
  BUG --> TASK
  IMPL --> REL[Release vX.Y<br/>lists FEATs shipped]
```

## ID scheme
| Level | ID | Lives in | Links back to | Links forward to |
|---|---|---|---|---|
| Business requirement | `BR-nn` | SRS §3 | BRD section | FR |
| BO question / answer | `Qnn`, `C-nn` | `docs/decisions/bo-queries.md` | BRD gap | FR / rule |
| Functional / non-functional req. | `FR-nn`, `NFR-nn` | SRS §4–5 | BR, Q | FEAT |
| Feature | `FEAT-nn` | `docs/01-business-analysis/features.md` | FR, US | SCR, T, TC, release |
| User story | `US-nn` | `user-stories.md` | FR | TC (acceptance criteria) |
| Screen | `SCR-nn` | Phase 02 design | FEAT | T |
| Decision (architecture/tech) | `ADR-nnn` | `docs/03-engineering/adr/` | NFR / constraint | T |
| Task | `T-nn` | Implementation plan + GitHub issue | FEAT, SCR, ADR | commit / PR |
| Test case | `TC-nn` | `docs/05-qa/test-cases.md` | FEAT, US criteria | execution result |
| Bug | `BUG-nn` | GitHub issue + defect log | FEAT, TC | fix task / PR |
| Release | `vX.Y.Z` | `docs/06-release/RELEASE-NOTES.md` + GitHub release | FEATs shipped | — |

## GitHub mapping
| Concept | GitHub object |
|---|---|
| Phase | Milestone `Phase 0N – <name>` |
| Feature | Issue labelled `feature`, title `FEAT-nn: …` |
| Task | Issue labelled `task`, body "Part of FEAT-nn", linked to the feature |
| Bug | Issue labelled `bug`, body "Affects FEAT-nn, found by TC-nn" |
| Implementation | Branch `feat/T-nn-<slug>`, PR "Closes #<task issue>" |
| Release | Tag + GitHub Release listing FEATs and closed bugs |

## "Why" rule
Every decision records its reason where it is made:
- Business decisions → BO answer (`Qnn`) or decision log `D-nn` with rationale.
- Design decisions → design rationale section in each Phase 02 deliverable.
- Technical decisions → ADR with context, options considered, decision, consequences.
- Scope cuts → SRS §9 with the BO question that removed them.

## Matrix
The single end-to-end view is `docs/05-qa/traceability-matrix.md`: **BR → FR → FEAT → SCR → T → TC → result → BUG → release**. It is started in Phase 01, extended every phase, and checked at every gate.
