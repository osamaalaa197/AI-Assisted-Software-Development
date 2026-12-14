# Quality rules learned from reviews
| Version | Date | Status |
|---|---|---|
| 1.1 | 2026-12-13 | Superseded — QR-12 added (D-32) |
| 1.2 | 2026-12-13 | Superseded — QR-13, QR-14 (D-34) |
| 1.3 | 2026-12-14 | Current — QR-15 task-level specs before G3 (D-38) |

Each rule exists because a real problem happened on this project. Every skill applies the rules marked for it; review-01 checks them at each gate. New findings that reveal a **cause** (not just an instance) add a rule here.

| ID | Rule | Problem that caused it (evidence) | Applied by | Checked by |
|---|---|---|---|---|
| QR-01 | Roles are defined once (CLAUDE.md + PROJECT-PROFILE). The person who leads the AI is never recorded as the Business Owner; delegated approvals are written down. | CLAUDE.md named the participant as BO after a name replacement (commit `4903db7`; BO feedback 1.1) | all | review-01 GR-13 |
| QR-02 | An approval names exact versions (commit + file hash). A file changed after approval is labelled "pending", and the change is listed in approvals.md with type and impact. Documents created after a gate are never described as part of it. | Approved docs edited and still labelled "Approved"; screen-specs.md presented as approved (RV-GT-03, RV-GT-04) | phase skills | review-01 GR-14 |
| QR-03 | Every requirement and value states its **source type** (customer, assumption, design, engineering, optional, proposal). Items the BO called optional are `OE-nn`, outside acceptance. | GPS, camera and drill-down planned as required (BO feedback 2.4–2.6); username rule without an assumption (RV-GT-14) | phase-01, phase-03 | review-02, review-07 |
| QR-04 | Counts, totals, coverage and estimates are **produced by scripts**, never typed. | Coverage table matched "NFR-05" as "FR-05" (RV-TR-02); 97 vs 98 h (RV-TR-10); stale counts in the G3 pack (RV-GT-04) | all | CI `traceability`, review-02 |
| QR-05 | External facts (versions, limits, prices, licences, support dates) carry a **source link and the date checked**, kept in a research note. | Comparison claims without sources (BO feedback 4.3) | phase-03 | review-07 AI-03 |
| QR-06 | Estimates state their basis, unit and uncertainty, and show review and fix time explicitly; critical path is computed. | Plan had no basis, no review/fix time, no dependencies (BO feedback §7) | phase-03 | review-01 GR-15 |
| QR-07 | A FAIL review is closed only by a **re-review** in a fresh context (scoped to the findings), not by the author's statement. | Fixes declared closed without re-review (RV-GT-02) | WORKFLOW | review-01 GR-16 |
| QR-08 | Required reviews run **before** a gate is presented, chosen by risk; each run is logged with tokens and minutes. | Reviews added after phases 01–03; no cost data (BO feedback 1.4, 9.5) | WORKFLOW | review-01 GR-17 |
| QR-09 | When a body section is superseded, the body is updated (not only an appended "changes" section). | ADR-008/011/013 contradicted their own v1.1 sections (RV-GT-07) | phase-03 | review-02 DC-01 |
| QR-10 | The AI never decides a business rule or overrides the decision owner; a different AI recommendation is recorded next to the decision. | Needed to show who decides (BO feedback §10; ADR-004 v2.0) | all | review-07 |
| QR-12 | Keep the method proportionate: methodology time ≤ 15 % of delivery time, measured per slice; automate a check before adding a reviewer. | Plan grew 98 → 156 h and a large share of phases 00–03 went to methodology (BO feedback 2026-12-13 §6; figure from `time-share.py`) | WORKFLOW | review-01 GR-17 |
| QR-11 | UI is composed only from the design system; visual conformance is tested. | AI redesign risk (BO feedback 3.2); Arabic UX defects in the G2 prototype (v1.4.4) (review-05) | phase-02, phase-04 | review-05, TC-081 |
| QR-13 | Every capability or figure in an ADR or a BO pack is labelled **proven** (source or measurement), **expected** (by design — named task and TC that will prove it) or **estimate** (reasoned, not measured). | BO feedback 3 §1: map payload, database move cost, map library change and isolated rule tests were presented as facts | phase-03, phase-06 | review-07, review-01 |
| QR-14 | One completion rule for task, feature, QA and release: a required test passes, or the item is not done — priority never excuses a failure, a not-run test is not passed; a bug closes only after the original re-test and the affected regression pass. | BO feedback 3 §4 | phase-04, phase-05, phase-06 | `test-report.py`, review-01 |
| QR-15 | Every task has a **task-level technical spec before the engineering gate**: enough for an AI agent to build it without inventing a significant decision; it points to sources instead of copying them; large tasks are split into parts with checks. | BO feedback 4 §4: the plan left the design note to the agent after G3 | phase-03, phase-04 | `check-task-specs.py`, review-08 |

## Order of precedence when instructions disagree
1. BO decisions (DECISION-LOG, approvals.md) 2. CLAUDE.md 3. PROJECT-PROFILE.md 4. WORKFLOW.md / LIFECYCLE.md / TRACEABILITY.md / QUALITY-RULES.md 5. Skills. A conflict found anywhere is fixed in the lower-ranked file and recorded as a D-entry; `scripts/trace/check-methodology.py` catches the mechanical ones in CI.
