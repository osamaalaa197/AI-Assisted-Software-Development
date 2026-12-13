# Gate Approval Records
One record per gate: **what** exactly was approved (artifact, version, commit, file hash), **who** approved, **how**, and **what evidence** exists. A gate decision in the [Decision Log](DECISION-LOG.md) must point to a record here.

**Evidence levels:** `Written` — BO message/e-mail/signed document stored in `docs/decisions/evidence/` · `Verbal` — given verbally, reported by the participant, written confirmation pending · `None`.

## Who may approve
| Gate | Approver | Delegation |
|---|---|---|
| G1 Business Analysis | Business Owner (the manager) | — |
| G2 Product Design | Business Owner | **The BO delegated the approval of the prototype to the AI Lead (Osama Alaa).** Delegation given verbally; written confirmation requested |
| G3 Engineering Plan | Business Owner | — |
| G6 Release | Business Owner | — |

## G1
| Item | Value |
|---|---|
| Gate | G1 — Business Analysis |
| Approved artifacts | SRS v1.0, feature catalogue v1.0, user stories v1.0, glossary v1.0, assumptions A-01…A-05 |
| Commit / tag | `dceb21f` / `phase-01-approved` (2026-12-11 14:56 UTC) |
| Approved by | Business Owner — **verbal**, reported by the AI Lead. **Written confirmation of the approver and the date is requested** (see G3-review §7) |
| Decision | D-06 (submission D-04) |
| Written evidence that exists for this phase | The BO's written answers Q1–Q72 and C-01…C-11 ([bo-queries.md](bo-queries.md)); C-11 says answering the questions is **not** an approval of the phase |

**Changes after approval** (the current files are **not** identical to the approved ones):

| File | SHA-256 at approval (12) | Today (12) | What changed | Type | Impact | Status |
|---|---|---|---|---|---|---|
| SRS.md | `7ec6e9f33f12` | `67805e7fd2c1` | Approval table at the top; §11 origin table BRD → BR → FR/NFR → FEAT; BR-07 added for the bilingual/multi-device requirements | Editorial (traceability). No FR, NFR, priority or rule changed | None on scope, design or plan | **Pending BO acceptance** |
| features.md | `b12e6000dd20` | `762e8201515f` | FEAT-00 "Platform foundation & non-functional quality" added as the parent of cross-cutting tasks; version header; 2026-12-13: no further content change (hash differs only by later header edits) | Editorial (no new function) | Backlog gains one parent issue | **Pending BO acceptance** |
| SRS.md (same file, 2026-12-12 evening) | | | §12 source types; GPS button, camera and drill-down marked **optional enhancements OE-01…03**; FR-16/21/31 wording notes; new assumption **A-06** (username rule) | **Classification correction** + new assumption (D-26) | Required plan −2 h (OE moved to §6.1); 3 TCs no longer part of acceptance | **Pending BO decision** |
| SRS.md (same file, 2026-12-13) | | | §12 sources table: boundary dataset row now "Decided" (BO: engineering decision, Q73 → ADR-008 v2.1, land only) | Status update of an engineering item | None on scope | Pending BO acceptance |
| SRS.md (same file, 2026-12-13, D-36) | | | §assumptions: A-07 added (no SQL Server/Oracle licence assigned; RV-GT-65) | New assumption, pending BO | None on scope | Pending BO acceptance |
| user-stories.md | `309c5488c34b` | `39601e408442` | Criteria numbered `AC-nn.k` and linked to TCs; OE-01/OE-02 marked optional | Editorial + classification (D-26, D-27) | None on scope | Pending BO acceptance |
| glossary.md | `58403e8f7603` | `efaf304251e5` | Version header only | Editorial | None | Pending BO acceptance |

## G2
| Item | Value |
|---|---|
| Gate | G2 — Product Design |
| Approved artifacts | Personas, sitemap, user flows, UI spec (DD-01…DD-18), screen ↔ FR matrix and the **clickable prototype v1.4.2**. `screen-specs.md` was **not** part of it: it was written after the approval (commit `a14e354`) |
| Commit / tag | `ba710cc` / `phase-02-approved` (2026-12-11 19:31 UTC) |
| Prototype SHA-256 approved | `b963b5b0c24162ec41bf426ef73f82bb005b713fe325d92d0744071b1d9612f7` |
| Scope note | Covers the **baseline design only**. CR-01…CR-05, shown behind "Show proposals", are **not approved**: kept as future proposals, outside the current scope unless approved separately (BO direction, 2026-12-12) |
| Approved by | **Osama Alaa (AI Lead), under delegation from the BO** — verbal delegation; written confirmation requested |
| Decision | D-16 |

**Changes after approval:**

| File | SHA-256 at approval (12) | Today (12) | What changed | Type | Impact | Status |
|---|---|---|---|---|---|---|
| prototype/index.html | `b963b5b0c241` | `bec0ebd68738` (full: `bec0ebd687389f018ed93c1c9b977c030d007a981d751b7357d9c86b91d51b8b`) | v1.4.3 (D-24) then **v1.4.4 (D-33)**: keyboard photo picker, focus at pager edges and after dialogs, date input without "/", touch targets ≥ 44 px incl. map controls, unique ids, titles, Riyadh time — after the Arabic UX re-review. Earlier: v1.4.3 Arabic UX & accessibility defect fixes (bidi, focus, keyboard map, contrast, plurals, digits, dates, touch targets, labels, field errors) | Defect correction (D-24) | No screen, flow or field changed | **Pending BO acceptance** (asked in G3-review.md §7) |
| ui-spec.md | `7cc2937bea40` | `0a0f047bfe02` | §13 rules; 2026-12-13 (D-34) keyboard rules for map picker and photo field (RV-AR-29); focus rule for Tab out of a field and "Remove photo" (RV-AR-28) and digit fix (٥ ميجابايت, RV-AR-15) and the design-system link (D-30). Earlier: tokens and contrast figures corrected to the real prototype values; mobile tab bar text matched to the prototype; §13 Arabic/accessibility rules | Correction | Developers build from correct values | Pending |
| screen-fr-matrix.md | `e9655095389c` | `ac6ea93565a5` | FR-03 added to SCR-01; version header and status (D-25) | Editorial | None | Pending |
| personas.md, sitemap.md, user-flows.md | changed | changed | Version header only | Editorial | None | Pending |
| screen-specs.md | — (did not exist) | `8aa7b15fc4db` | Per-screen rationale, alternatives and states | **New document after approval** | Adds detail, no new scope | **Needs review and approval** |

## G3
Pending — submitted with [G3-review.md](../03-engineering/G3-review.md). The BO's decision on G3 is requested **in writing** and will be stored in `docs/decisions/evidence/`.

## Lesson recorded
From G3 onwards every gate decision is requested in writing (message or e-mail) and stored as evidence before the gate is marked passed. Verbal approvals are still recorded, but as `Verbal` until confirmed.

## How these hashes are kept true
The "Today" column is written by `scripts/trace/approvals-hashes.py` and checked on every PR by the CI job `traceability` (`--check`), so a file changed after approval cannot go unrecorded (RV-GT-03, RV-TR-22). The approved hashes were verified against the approval tags on GitHub by the independent re-review of 2026-12-13 (RV-GT-15).
