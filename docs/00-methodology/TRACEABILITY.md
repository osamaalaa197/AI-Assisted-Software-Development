# Traceability Model
| Version | Date | Status |
|---|---|---|
| 1.1 | 2026-12-12 | Current (TC-nnn format, D-23) |

Every artifact links **back** to the thing that justified it and **forward** to the thing that delivers or verifies it. Nobody builds anything that is not traced to an approved requirement, and every "why" has a written answer.

```mermaid
flowchart LR
  BA[Business Analysis<br/>Q / C] --> REQ[Requirements<br/>BR · FR · NFR · US]
  REQ --> FEAT[Features<br/>FEAT-nn]
  FEAT --> PLAN[Planning<br/>SCR-nn · ADR-nnn]
  PLAN --> TASK[Tasks<br/>T-nn]
  TASK --> DES[Design<br/>note in task issue]
  DES --> TEST[Testing<br/>TC-nnn written first]
  TEST --> IMPL[Implementation<br/>commits / PRs]
  IMPL --> BUG[Bugs<br/>BUG-nn → FEAT, TC]
  BUG --> TASK
  IMPL --> REL[Releases<br/>v0.1 … v1.0]
```
Order agreed with the participant on 2026-12-11 (replaces the earlier order where tasks and tests were parallel).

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
| Test case | `TC-nnn` (three digits, e.g. TC-038) | `docs/05-qa/test-cases.md` | FEAT, US criteria | execution result |
| Bug | `BUG-nn` | GitHub issue + defect log | FEAT, TC | fix task / PR |
| Release | `vX.Y.Z` | `docs/06-release/RELEASE-NOTES.md` + GitHub release | FEATs shipped | — |

## GitHub mapping
| Concept | GitHub object |
|---|---|
| Release | Milestone `v0.n` per release (slices grouped, see technical-plan §6) |
| Feature | Issue labelled `feature`, title `FEAT-nn: …` |
| Task | Issue labelled `task`, body "Part of FEAT-nn", linked to the feature |
| Bug | Issue labelled `bug`, body "Affects FEAT-nn, found by TC-nnn" |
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
