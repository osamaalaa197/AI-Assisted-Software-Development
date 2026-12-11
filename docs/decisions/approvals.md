# Gate Approval Records
One record per gate: **what** exactly was approved (artifact, version, commit, file hash), **who** approved, **how**, and **what evidence** exists. A gate decision in the [Decision Log](DECISION-LOG.md) must point to a record here.

**Evidence levels:** `Written` — BO message/e-mail/signed document stored in `docs/decisions/evidence/` · `Verbal` — given verbally, reported by the participant, written confirmation pending · `None`.

## G1
| Item | Value |
|---|---|
| Gate | G1 — Business Analysis |
| Approved artifact | [SRS v1.0](../01-business-analysis/SRS.md), user stories v1.0, feature catalogue v1.0, assumptions A-01…A-05 |
| Commit / tag | `dceb21f` / `phase-01-approved` |
| SRS file SHA-256 at tag | `7ec6e9f33f124de02c2a32798d2c20d1ce8434cf238b337bfcaa950c1c08a72b` |
| Approved by | Business Owner |
| Date | 2026-12-11 |
| Decision | D-06 (submission D-04) |
| Evidence level | **Verbal** — reported by the participant (Osama Alaa) on 2026-12-11 |
| Written evidence that does exist for this phase | The BO's written answers Q1–Q72 and C-01…C-11, reproduced verbatim in [bo-queries.md](bo-queries.md); the BO's note that answering the questions does **not** by itself approve the phase (C-11) |
| Action | Written confirmation of G1 requested together with the G3 submission (see [G3-review.md §7](../03-engineering/G3-review.md)) |

## G2
| Item | Value |
|---|---|
| Gate | G2 — Product Design |
| Approved artifact | Personas, sitemap, user flows, UI spec, screen ↔ FR matrix, [screen specs](../02-product-design/screen-specs.md) and the **clickable prototype v1.4** (`docs/02-product-design/prototype/index.html`) |
| Commit / tag | `ba710cc` / `phase-02-approved` |
| Prototype SHA-256 at tag | `b963b5b0c24162ec41bf426ef73f82bb005b713fe325d92d0744071b1d9612f7` — **identical to the file in the repository today** (no prototype commits after the tag) |
| Scope note | The approval covers the **baseline design**. Proposals CR-01…CR-05 shown in the prototype behind "Show proposals" are **not approved** (status Pending → treated as Deferred, see [change-requests.md](change-requests.md)) |
| Approved by | Business Owner |
| Date | 2026-12-11 |
| Decision | D-16 |
| Evidence level | **Verbal** — reported by the participant on 2026-12-11 |
| Action | Written confirmation of G2 requested together with the G3 submission |

### G2 — post-approval correction (2026-12-12)
| Item | Value |
|---|---|
| What changed | Prototype **v1.4.3**: defect fixes from the independent Arabic UX & accessibility review ([report](../reviews/phase-02/05-arabic-ux-2026-12-12.md)) — bidi isolation, focus kept on re-render, keyboard marker placement, border contrast, sheet focus trap, Arabic plurals, Arabic-Indic digits in search, Enter in dialogs, DD/MM/YYYY date fields, 44 px touch targets, labels, field errors, Riyadh time |
| What did **not** change | Screens, flows, fields, rules, scope, CR status. No new feature |
| New prototype SHA-256 | `c69343f5f8026ab2f5361fb68bae677b8e8a4048f73c38f9fbfcee3d16646dd8` |
| Approved hash (G2) | `b963b5b0…12f7` stays recorded above as what the BO approved |
| Decision | D-24 — classified as a defect correction; the BO is **informed** at G3 and may ask to review it |

## G3
Pending — submitted with [G3-review.md](../03-engineering/G3-review.md). The BO's decision on G3 is requested **in writing** and will be stored in `docs/decisions/evidence/`.

## Lesson recorded
From G3 onwards every gate decision is requested in writing (message or e-mail) and stored as evidence before the gate is marked passed. Verbal approvals are still recorded, but as `Verbal` until confirmed.
