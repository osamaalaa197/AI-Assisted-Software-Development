# Gate Approval Records
One record per gate: **what** exactly was approved (artifact, version, commit, file hash), **who** approved, **how**, and **what evidence** exists. A gate decision in the [Decision Log](DECISION-LOG.md) must point to a record here.

**Evidence levels:** `Written` — BO message/e-mail/signed document stored in `docs/decisions/evidence/` · `Verbal` — given verbally, reported by the participant, written confirmation pending · `None`.

## Who may approve
| Gate | Approver | Delegation |
|---|---|---|
| G1 Business Analysis | Business Owner (the manager) | — |
| G2 Product Design | Business Owner | The AI Lead reported a verbal delegation of the prototype approval. **The BO wrote on 2026-12-14 that no delegation or approval is to be assumed unless it was issued explicitly** — so the delegation is **not** relied on: G2 is recorded as approved only when the BO (or a delegation he gives in writing) approves explicitly |
| G3 Engineering Plan | Business Owner | **Approved in writing 2026-12-16** (D-41) |
| G6 Release | Business Owner | — |

## G1
| Item | Value |
|---|---|
| Gate | G1 — Business Analysis |
| Approved artifacts | SRS v1.0, feature catalogue v1.0, user stories v1.0, glossary v1.0, assumptions A-01…A-05 |
| Commit / tag | `dceb21f` / `phase-01-approved` (2026-12-11 14:56 UTC) |
| Approved by | Business Owner — verbal on 2026-12-11 (reported by the AI Lead); **written on 2026-12-14**: "موافق على اعتماد Business Analysis بعد تسجيل القرارات الواردة في هذا الرد", and SRS v1.0.1 corrections accepted ([evidence/2026-12-14-bo-feedback-4.md](evidence/2026-12-14-bo-feedback-4.md)) |
| Written approval covers | SRS **v1.0.2** (= v1.0.1 + the decisions of 2026-12-14: A-02 revised, A-06 approved with case-insensitive uniqueness, A-07 confirmed, OE-01/02 optional, OE-03 and CR-01…05 future roadmap), features, user stories, glossary — at the commit that records D-37 |
| Written approval — exact version (RV-GT-72) | Commit `f1bd8fc` (D-37 recorded, statuses brought in line with the BO's decisions, D-39) · tag `phase-01-approved-v1.0.2` on that commit · SHA-256: SRS.md `e18cc9e2743642634504c0a58abefbe0a76f133682bd47cfa770faa5ce1e2ccc`, features.md `762e8201515fe49afa5b30017da128897632de7f7383bbf9a2a82a4dbe68e66b`, user-stories.md `39601e408442b867d1c8892a9415bb89c4fc36ceaf462332957fca6219f0f92b`, glossary.md `efaf304251e59c307515f335da8ee180fa868f0944ebb592621b21364dff6698`. Any later change to these files needs the BO's acceptance again |
| Evidence level | **Written** |
| Decision | D-06 (submission D-04) |
| Written evidence that exists for this phase | The BO's written answers Q1–Q72 and C-01…C-11 ([bo-queries.md](bo-queries.md)); C-11 says answering the questions is **not** an approval of the phase |

**Changes after approval** (the current files are **not** identical to the approved ones):

| File | SHA-256 at approval (12) | Today (12) | What changed | Type | Impact | Status |
|---|---|---|---|---|---|---|
| SRS.md | `7ec6e9f33f12` | `e18cc9e27436` | Approval table at the top; §11 origin table BRD → BR → FR/NFR → FEAT; BR-07 added for the bilingual/multi-device requirements | Editorial (traceability). No FR, NFR, priority or rule changed | None on scope, design or plan | **Accepted by the BO 2026-12-14** (written; OE-01/02 optional, OE-03 future, A-06 approved) |
| features.md | `b12e6000dd20` | `762e8201515f` | FEAT-00 "Platform foundation & non-functional quality" added as the parent of cross-cutting tasks; version header; 2026-12-13: no further content change (hash differs only by later header edits) | Editorial (no new function) | Backlog gains one parent issue | **Accepted by the BO 2026-12-14** (written; OE-01/02 optional, OE-03 future, A-06 approved) |
| SRS.md (same file, 2026-12-12 evening) | | | §12 source types; GPS button, camera and drill-down marked **optional enhancements OE-01…03**; FR-16/21/31 wording notes; new assumption **A-06** (username rule) | **Classification correction** + new assumption (D-26) | Required plan −2 h (OE moved to §6.1); 3 TCs no longer part of acceptance | **Accepted by the BO 2026-12-14** (written; OE-01/02 optional, OE-03 future, A-06 approved) |
| SRS.md (same file, 2026-12-13) | | | §12 sources table: boundary dataset row now "Decided" (BO: engineering decision, Q73 → ADR-008 v2.1, land only) | Status update of an engineering item | None on scope | **Accepted by the BO 2026-12-14** (SRS v1.0.1 corrections) |
| SRS.md (same file, 2026-12-13, D-36) | | | §assumptions: A-07 added (no SQL Server/Oracle licence assigned; RV-GT-65) | New assumption | None on scope | **Accepted by the BO 2026-12-14** |
| SRS.md (same file, 2026-12-14, D-37) | | | v1.0.2: A-02 revised (approved extent incl. maritime, no tolerance, no water exclusion — BO decision), A-06 approved + case-insensitive, A-07 confirmed, OE-03 and CR-01…05 future roadmap | Recording of BO decisions | As decided by the BO | **Approved in writing 2026-12-14** |
| user-stories.md | `309c5488c34b` | `39601e408442` | Criteria numbered `AC-nn.k` and linked to TCs; OE-01/OE-02 marked optional | Editorial + classification (D-26, D-27) | None on scope | **Accepted by the BO 2026-12-14** (SRS v1.0.1 corrections) |
| glossary.md | `58403e8f7603` | `efaf304251e5` | Version header only | Editorial | None | **Accepted by the BO 2026-12-14** (SRS v1.0.1 corrections) |

## G2
| Item | Value |
|---|---|
| Gate | G2 — Product Design |
| Approved artifacts | Personas, sitemap, user flows, UI spec (DD-01…DD-18), screen ↔ FR matrix and the **clickable prototype v1.4.2**. `screen-specs.md` was **not** part of it: it was written after the approval (commit `a14e354`) |
| Commit / tag | `ba710cc` / `phase-02-approved` (2026-12-11 19:31 UTC). The tag name predates D-37: it marks the version **recorded** on 2026-12-11, not a valid approval. When the BO approves G2, a new tag `phase-02-approved-v1.4.4` marks the version he approved |
| Prototype SHA-256 approved | `b963b5b0c24162ec41bf426ef73f82bb005b713fe325d92d0744071b1d9612f7` |
| Scope note | Covers the **baseline design only**. CR-01…CR-05, shown behind "Show proposals", are **not approved**: kept as future proposals, outside the current scope unless approved separately (BO direction, 2026-12-12) |
| Approved by | Recorded on 2026-12-11 as approved by the AI Lead under a verbal delegation. **Not valid as an approval** after the BO's message of 2026-12-14 ([evidence/2026-12-14-bo-feedback-4.md](evidence/2026-12-14-bo-feedback-4.md)): the BO has **no objection** to the usability, accessibility, Arabic and date fixes, and asks to **complete the visual review and record the actual approval** without assuming a delegation |
| Status | **Approval requested** — visual review pack of prototype v1.4.4 ([visual-review-2026-12-14](../reviews/phase-02/visual-review-2026-12-14/README.md)) sent with the G3 pack (G3-review §7) |
| Decision | D-16 |

**Changes after approval:**

| File | SHA-256 at approval (12) | Today (12) | What changed | Type | Impact | Status |
|---|---|---|---|---|---|---|
| prototype/index.html | `b963b5b0c241` | `fd8e1e338dd3` (full: `fd8e1e338dd3c378ccaebcfdecc5aaa5e943cf8591481eecd7092421005e00ef`) | v1.4.3 (D-24) then **v1.4.4 (D-33)**: keyboard photo picker, focus at pager edges and after dialogs, date input without "/", touch targets ≥ 44 px incl. map controls, unique ids, titles, Riyadh time — after the Arabic UX re-review. Earlier: v1.4.3 Arabic UX & accessibility defect fixes (bidi, focus, keyboard map, contrast, plurals, digits, dates, touch targets, labels, field errors) | Defect correction (D-24) | No screen, flow or field changed | **Pending BO acceptance** (asked in G3-review.md §7) |
| ui-spec.md | `7cc2937bea40` | `e770cb0c9889` | **2026-12-20 (D-55, T-12 Q8): v1.4.5 §6 row for a non-existent date. 2026-12-20 (D-54, T-09 Q11): §6 row "Reload button" added for the asset form `CONFLICT` action (editorial, BO to accept).** 2026-12-14 (D-39): §6 messages added for API codes without prototype text, v1.4.4.** §13 rules; 2026-12-13 (D-34) keyboard rules for map picker and photo field (RV-AR-29); focus rule for Tab out of a field and "Remove photo" (RV-AR-28) and digit fix (٥ ميجابايت, RV-AR-15) and the design-system link (D-30). Earlier: tokens and contrast figures corrected to the real prototype values; mobile tab bar text matched to the prototype; §13 Arabic/accessibility rules | Correction | Developers build from correct values | Pending |
| screen-fr-matrix.md | `e9655095389c` | `2721cf439c1f` | FR-03 added to SCR-01; version header and status (D-25) | Editorial | None | Pending |
| personas.md, sitemap.md, user-flows.md | changed | changed | Version header only | Editorial | None | Pending |
| screen-specs.md | — (did not exist) | `8aa7b15fc4db` | Per-screen rationale, alternatives and states | **New document after approval** | Adds detail, no new scope | **Needs review and approval** |

## G3
| Field | Value |
|---|---|
| Decision | **Approved** — "موافق على اعتماد Engineering Planning & Technical Specifications — G3، وفق الخطة التنفيذية v6.1 والمواصفات الهندسية للمهام v1.1. يمكنك بدء Implementation." |
| Approved by / when | Business Owner, 2026-12-16 |
| Evidence | Written message, stored verbatim: [evidence/2026-12-16-bo-feedback-5-G3-approval.md](evidence/2026-12-16-bo-feedback-5-G3-approval.md) (level: **Written**) |
| Exact version | Commit `d956aa0` (on GitHub main; CI run 49400576599 green) · tag `phase-03-approved` on that commit · SHA-256: implementation-plan.md `0d265b40976e0b4d0aff6e4d0b7649ea32a63431cc22796acb4fbdbeeb5d50f2`, task-specs.md `5b4c80835d3a8fdc0af442edd3f8c7167ef6c0cc84e4312f474782e7174b0f98`, G3-review.md `7898d7791afba1e2fbfe2ef0f0b8ab75801262147472ddc6d0d0174bfd6dd474` |
| Conditions from the BO | Measure from the first task and recalibrate after v0.1 (no re-estimation before); verify the boundary source, accuracy, licence and spatial tests during the related tasks; parallel agents only where they add real value; any substantial engineering change is documented with its impact and goes back for approval; no bug closed before the original re-test and the affected regression pass |
| Not covered | **G2 is not approved** — the BO asks to complete the visual review (live map, proximity warning, map popup) and to remove behaviour that contradicts approved decisions (done in prototype v1.4.5, D-41) |

**Changes after approval:**

| File | SHA-256 at approval (12) | Today (12) | What changed | Type | Impact | Status |
|---|---|---|---|---|---|---|
| task-specs.md | `5b4c80835d3a` | `6f95e7fe3f08` | v1.2: §T-01 "Decisions added during the build" (Q1–Q8, D-42); v1.3: §T-02 "Decisions added during the build" (Q1–Q10, D-43); v1.4: §T-02 Q9 amended and Q11 added after the TC-085 trial run (D-44); v1.5: Q11 control points frozen (D-45); v1.6: §T-03 "Decisions added during the build" (Q1–Q9, D-48); v1.7: §T-04 "Decisions added during the build" (Q1–Q6, D-46) — answers to choices the spec left open, asked before coding as phase-04 step 1 requires; v1.8: Jordan added to the Q77 cases — 2026-12-17: JOR bo_acceptance set to true after approval (Jordan, like Iraq, is not in ADR-008's list; Q77); v1.9: §T-05 "Decisions added during the build" (Q1–Q4, D-49); v1.10: §T-08 "Decisions added during the build" (Q1–Q6, D-52); v1.12: §T-09 "Decisions added during the build" (Q1–Q12, D-54); `leaflet` moves to production dependencies and `@types/leaflet` (MIT, dev-only) is added (Q2) | Clarification within the approved design; no scope, business rule, TC or new dependency beyond ADR-004/010/011 | T-01 to T-05, T-08, T-09; later tasks follow T-01 Q1 (rule-class namespaces), Q5 (`/api/health`) and T-04 Q1 (error codes), Q6 (`Shared/Sessions`), T-05 Q1 (T-07 may replace the faked Viewer with a real one), T-08 Q1 (T-09 reads `version` from the Asset DTO) | **Needs BO acceptance** (proposed as editorial) |
| *(T-01 build, by T-02 Q1)* `src/GeoAssets.Api/GeoAssets.Api.csproj` | — (built after G3, D-42) | — | Direct `Npgsql` reference 11.0.0 → 10.0.x, the line the EF Core 10 provider is built against (EF Core 11 needs net11.0; ADR-002 fixes .NET 10) | Engineering detail of an approved ADR (ADR-004: EF Core + Npgsql) | `/api/health` behaviour unchanged; TC-073 re-run in T-02 | **Needs BO acceptance** (proposed as editorial) |
| *(T-01 build, by T-02 Q2)* `tests/GeoAssets.Tests/Integration/*` | — (built after G3, D-42) | — | The app now migrates and seeds before serving, so T-01 tests that started it with no database (TC-067 headers, TC-073 startup) run on the PostGIS fixture; `TC073_Health_Returns503_WhenDatabaseIsUnreachable` is replaced by `TC073_Health_Returns503_AfterDatabaseStops` (still covers 503) | Test arrangement; no TC removed or weakened in scope | TC-067, TC-073 assertions unchanged | **Needs BO acceptance** (proposed as editorial) |
| *(T-02 build, D-44)* TC-085 check (`scripts/data/check-boundary.py`, ADR-008 v3.1 pass rule) | — (built after G3) | — | (1) Rule (a) measurement clipped to the extent of the geoBoundaries border (Q9 amended); 1 km threshold, Hausdorff, densification unchanged. (2) Second-source exceptions checked with 15 gazetteer control points; **Jordan and Iraq are new** (not in ADR-008's list); (3) two near-border substitutes for missing crossing records (D-45) | Correction of the check's implementation (1) and a new recorded exception (2); no change to the A-02 rule or the boundary data | TC-085 passes with the exceptions recorded in `boundary_source.notes` | **Needs BO acceptance — presented in the v0.1 report (Q77)** |
| *(T-03 build, D-48 Q1)* `src/GeoAssets.Api/Program.cs`, `Dockerfile` | — (built after G3, D-48) | — | The API serves the built SPA (static files + `index.html` fallback that never answers `/api/*`); the image gets a Node build stage for `web/` | Implementation of an approved ADR (ADR-001 one deployable, ADR-005) | Same container and port; CSP and `/api/*` behaviour unchanged | **Needs BO acceptance** (proposed as editorial) |
| *(T-03 build, D-48 Q2)* `src/GeoAssets.Api` OpenAPI document | — (built after G3) | — | `Microsoft.AspNetCore.OpenApi` (MIT) + build-time document to `web/openapi.json`; served only in Development (api-contract) | Implementation of an approved decision (ADR-014: client generated from OpenAPI); one new runtime package, licence on the allow-list | None in Production; the web client is type-checked against the contract | **Needs BO acceptance** (proposed as editorial) |
| *(T-03 build, D-48 Q3)* licence allow-list (ADR-011 v1.2) | — | — | **OFL-1.1 allowed for font packages only** (IBM Plex Sans Arabic, ui-spec §2, self-hosted by ADR-006) | Change to an approved ADR rule; approved by the AI Lead | No paid licence; the font is free (OFL) and already the approved design font | **Needs BO acceptance** |
| *(T-12 build, D-55)* `docs/02-product-design/ui-spec.md` §6 | — (G2 approved 1.4.4) | v1.4.5 | One message row: a date that does not exist (SCR-04 date fields) → «Enter the date as DD/MM/YYYY» / «اكتب التاريخ بالصيغة يوم/شهر/سنة», the prototype's text | Clarification of an approved screen: text already in the G2 prototype, missing from §6; no behaviour, scope or business rule changed | T-12 (TC-057); tests assert the exact text | **Needs BO acceptance** (proposed as editorial) |
| *(T-11 build, D-57 Q4)* `docs/03-engineering/api-contract.md` | — (submitted for G3 as v1.3; 1.4 after T-04) | v1.5 | `DELETE /assets/{id}` takes the version in `If-Match` (400 without, 409 `CONFLICT` when stale); the archive check of TC-083 needs a version on both writes | Change to an approved contract; approved by the AI Lead (D-57 Q4) | Generated `web/openapi.json` and `schema.d.ts` regenerated | Pending BO acceptance as editorial |
| *(T-11 build, D-57 Q3)* `docs/02-product-design/ui-spec.md` §6 | — (G2 approved 1.4.4) | v1.6 (header unchanged) | One message row: «تعذر حذف الأصل. يرجى المحاولة مرة أخرى لاحقاً.» / "Could not delete asset. Please try again later." (SCR-07 failure; key `errors.ARCHIVE_FAILED`) — texts given by the AI Lead | New ui-spec §6 message (D-39 pattern); approved by the AI Lead | `extract-strings` reads the row; no API code | Pending BO acceptance as editorial |
| *(T-11 build, D-57)* `docs/03-engineering/task-specs.md` §T-11 | — (built after G3) | v1.15 | "Decisions added during the build" Q1–Q6 (saved and deleted toasts, the archive error text, `If-Match` on DELETE, the photo file kept, the copy button) and the agent choices listed there | Implementation of approved decisions; Q4 changes the contract (row above) | No behaviour change for approved items | Recorded |
| *(T-12 build, D-53)* `docs/03-engineering/task-specs.md` §T-12 | — (built after G3) | v1.11 | "Decisions added during the build" Q1–Q9: list query format (repeated keys), `q` and `page` limits, `from > to` → `INVALID_VALUE` on both fields, response shape and file places, and the part-2 screen choices (Q6–Q9 confirmed by the AI Lead 2026-12-20) | Clarification within FR-27–FR-30, FR-33, ADR-009 v1.1, api-contract v1.3 `GET /assets`; no scope, business rule, TC or new dependency | T-12 only; T-13 reuses the URL names (`q`, `categoryIds`, `statuses`, `from`, `to`) | **Needs BO acceptance** (proposed as editorial) |
| *(T-04 build, D-46)* `docs/03-engineering/api-contract.md` | — (submitted for G3 as v1.3) | v1.4 | Five error codes added for responses the contract gave only a status: `UNAUTHENTICATED` (401), `FORBIDDEN` (403), `ANTIFORGERY_INVALID` (400), `TOO_MANY_ATTEMPTS` (429 + `Retry-After`), `INTERNAL_ERROR` (500); task-specs v1.7 §T-04 Q1–Q6 | Clarification within ADR-007 v2.2 and TC-076 ("ProblemDetails with a code"); no endpoint, status or business rule changed | T-03 string extraction accepts the codes (401/403/429/500 mapped by status to existing ui-spec §6 rows); T-05 retries once on `ANTIFORGERY_INVALID`; T-03 dev proxy must send a matching `Origin` (Q2) | **Needs BO acceptance** (proposed as editorial) |

## Lesson recorded
From G3 onwards every gate decision is requested in writing (message or e-mail) and stored as evidence before the gate is marked passed. Verbal approvals are still recorded, but as `Verbal` until confirmed.

## How these hashes are kept true
The "Today" column is written by `scripts/trace/approvals-hashes.py` and checked on every PR by the CI job `traceability` (`--check`), so a file changed after approval cannot go unrecorded (RV-GT-03, RV-TR-22). The approved hashes were verified against the approval tags on GitHub by the independent re-review of 2026-12-13 (RV-GT-15).
