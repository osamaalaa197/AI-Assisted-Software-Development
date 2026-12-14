# Traceability Model
| Version | Date | Status |
|---|---|---|
| 1.3 | 2026-12-14 | Current — design step = task spec written before G3 (D-39) |
| 1.2 | 2026-12-12 | Superseded — adds acceptance-criterion IDs, feature completion, exception coverage and change-impact procedure (BO feedback, D-27) |

Every artifact links **back** to the thing that justified it and **forward** to the thing that delivers or verifies it. Nobody builds anything that is not traced to an approved requirement, and every "why" has a written answer.

```mermaid
flowchart LR
  BA[Business Analysis<br/>Q / C] --> REQ[Requirements<br/>BR · FR · NFR · US]
  REQ --> FEAT[Features<br/>FEAT-nn]
  FEAT --> PLAN[Planning<br/>SCR-nn · ADR-nnn]
  PLAN --> TASK[Tasks<br/>T-nn]
  TASK --> DES[Design<br/>task spec, before G3]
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
| Release | Milestone `v0.n` per release (slices grouped: technical-plan §6, AI Lead time: implementation-plan §9) |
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

## When is a feature complete? (business view)
The rule is **LIFECYCLE §2** (one completion rule for task, feature, QA and release); this list only says what it means in traceability terms. A feature is complete when **all** of the following hold (checked by the QA skill, not by the author):
1. Every acceptance criterion `AC-nn.k` of its user stories has ≥ 1 test case, and all those test cases **pass** (evidence recorded).
2. Every business rule `R-nn` that touches its FRs has a passing **negative** test (the rule refused what it must refuse).
3. Every required FR of the feature has a passing test; FRs marked *optional enhancement* (`OE-nn`) do not count.
4. No open Critical or Major bug is linked to the feature (severities as in the bug template; a bug closes only after its original re-test and the affected regression pass).
5. The screens match the approved design (visual check against the prototype, see design system rules).

`python3 scripts/trace/check-coverage.py` proves points 1–3 *on paper* (every item has a test); test **results** prove them in practice (Phase 05).

## How exception cases are covered
Each FR is written with its limits, and each acceptance criterion is a Given/When/Then case. When writing test cases, the QA skill goes through this list for every FR and records the case or "n/a":
| Case type | Example |
|---|---|
| Happy path | Valid asset is saved with the next number |
| Boundary values | 100 / 101 characters, exactly 5 MB / 5 MB + 1 byte, 9.9 m / 10.0 m / 10.1 m |
| Missing / invalid input | Required field empty, wrong file type, location outside KSA |
| Permission | Viewer calls an admin API directly → 403 |
| State | Archived asset, deactivated user, category in use |
| Concurrency | Two admins deactivating each other at the same time |
| Language | Arabic variants, mixed Arabic/English text, RTL layout |
| Failure | Network or server error shows a clear message |

The business rules (`R-nn`) are the main source of negative cases; the check script fails if any rule has no test.

## Changing a requirement after approval
1. **Request:** the BO (or anyone, through the AI Lead) states the change. It gets a `CR-nn` in `docs/decisions/change-requests.md`, or a `D-nn` if it only corrects wording/classification.
2. **Impact:** run `python3 scripts/trace/impact.py <ID>` for every changed ID. It lists the features, stories, criteria, screens, tasks, test cases and documents that use it. The impact (documents, hours, risk) is written into the CR.
3. **Decision:** the approver of every affected gate (see `approvals.md`) accepts or rejects. Nothing is built from a CR before that.
4. **Update:** change the documents, re-run the generators (`gen-plan-coverage.py`, `gen-matrix.py`, `gen-backlog.py`) and `check-coverage.py`; update GitHub issues.
5. **Record:** `approvals.md` gets a "changes after approval" row (file, old/new hash, type, impact, status). A changed document is not called "approved" again until the change is accepted.

Editorial changes (formatting, IDs, links, headers) follow the same steps but are shown to the BO as a list for acceptance rather than as a CR.
