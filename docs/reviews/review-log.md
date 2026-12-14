# Review log
One row per independent review run (WORKFLOW QR-08). Tokens/minutes come from the agent run summary; "—" = not recorded at the time (runs before 2026-12-12).

| Date | Reviewer | Scope | Report | Verdict | Blocker / Major / Minor / Note | Tokens | Minutes |
|---|---|---|---|---|---|---|---|
| 2026-12-11 | review-02 traceability | Phases 01–03 @ `5f5684b` | [report](phase-03/02-traceability-2026-12-12.md) | FAIL | 1 / 6 / 11 / – | — | — |
| 2026-12-11 | review-03 GIS | Phases 01–03 @ `5f5684b` | [report](phase-03/03-gis-2026-12-12.md) | FAIL | 1 / 6 / 7 / – | — | — |
| 2026-12-11 | review-04 security | Phases 01–03 @ `5f5684b` | [report](phase-03/04-security-2026-12-12.md) | FAIL | 1 / 15 / 9 / – | — | — |
| 2026-12-11 | review-05 Arabic UX | Prototype v1.4.2 + ui-spec @ `5f5684b` | [report](phase-02/05-arabic-ux-2026-12-12.md) | FAIL | 4 / 9 / 7 / – | — | — |
| 2026-12-11 | review-01 gate | G3 pack @ `a0515bf` | [report](phase-03/01-gate-G3-2026-12-12.md) | FAIL | 3 / 4 / 7 / 2 | ≈ 215,000 | 7 |
| 2026-12-13 | review-04 security — **re-review** | RV-SEC-01…25 @ `ed37d0c` | [report](phase-03/04-security-rereview-2026-12-13.md) | PASS WITH CONDITIONS | 0 / 1 new + 3 partly closed / several Minors | ≈ 188,000 (shared with GIS re-review) | 7 (shared) |
| 2026-12-13 | review-03 GIS — **re-review** | RV-GIS-01…16 @ `ed37d0c` | [report](phase-03/03-gis-rereview-2026-12-13.md) | PASS WITH CONDITIONS | 0 / 2 (1 new) / several Minors | (shared above) | (shared) |
| 2026-12-13 | review-02 traceability — **re-review** (+ gate findings RV-GT) | RV-TR-01…20, RV-GT-01…16 @ `ed37d0c` | [report](phase-03/02-traceability-rereview-2026-12-13.md) | FAIL — RV-TR-01 Blocker still open then (closed: verified by review-01 on 13/12) | new: 0 / 3 / 1 / – (RV-TR-21…24) | ≈ 316,617 (one run with the row below) | 13 |
| 2026-12-13 | review-05 Arabic UX — **re-review** | RV-AR-01…22, prototype v1.4.3 @ `ed37d0c` | [report](phase-02/05-arabic-ux-rereview-2026-12-13.md) | FAIL — fixes in D-33 (prototype v1.4.4), independent re-review pending | new: 1 / 2 / 2 / – (RV-AR-23…27) | (shared above) | (shared) |
| 2026-12-13 | review-07 AI output | G3 pack v3.0 @ `52f3f5a` | [report](phase-03/07-ai-output-G3-pack-2026-12-13.md) | FAIL — fixes in D-33, re-review pending | 0 / 4 / 6 / 1 | ≈ 227,992 (one run with the row below) | 8 |
| 2026-12-13 | review-01 gate | G3 @ `52f3f5a` | [report](phase-03/01-gate-G3-2026-12-13.md) | FAIL — fixes in D-33, re-review pending | 1 / 5 / 6 / 2 | (shared above) | (shared) |
| 2026-12-13 | review-05 Arabic UX — re-review 2 | open RV-AR items, prototype v1.4.4 @ `6117c9a` | [report](phase-02/05-arabic-ux-rereview2-2026-12-13.md) | PASS WITH CONDITIONS | 0 / 1 / 3 / 0 (RV-AR-28 Major) | ≈ 279,556 (one run, 4 reviews) | 19 |
| 2026-12-13 | review-03 GIS — re-review 2 | RV-GIS-17, -01 remainder, -18…20 @ `6117c9a` | [report](phase-03/03-gis-rereview2-2026-12-13.md) | PASS | 0 / 0 / 2 / 0 | (shared) | (shared) |
| 2026-12-13 | review-07 AI output — re-review | G3 pack v3.1 @ `6117c9a` | [report](phase-03/07-ai-output-G3-pack-rereview-2026-12-13.md) | PASS | 0 / 0 / 2 / 1 | (shared) | (shared) |
| 2026-12-13 | review-01 gate — re-run | G3 @ `6117c9a` | [report](phase-03/01-gate-G3-rerun-2026-12-13.md) | PASS WITH CONDITIONS (push + green CI) | 0 / 0 / 1 / 0 | (shared) | (shared) |
| 2026-12-13 | review-07 + review-01 on plan v4.0 | G3 @ `88daac9` | — (no report: the run stopped at the usage limit before writing) | not completed | — | not recorded | — |
| 2026-12-13 | review-07 AI output | G3 pack v5.0 @ `99eedca` | [report](phase-03/07-ai-output-G3-pack-v5-2026-12-13.md) | FAIL — fixes in D-36 | 0 / 3 / 7 / 2 | ≈ 225,598 (one run with the row below) | 10 |
| 2026-12-13 | review-01 gate | G3 plan v5.0 @ `99eedca` | [report](phase-03/01-gate-G3-v5-2026-12-13.md) | FAIL — fixes in D-36 | 0 / 10 / 7 / 3 | (shared) | (shared) |
| 2026-12-13 | review-04 security — delta (ADR-007 v2.0) | Identity + session store @ `74ca25a` | [report](phase-03/04-security-delta-2026-12-13.md) | PASS WITH CONDITIONS | 0 / 1 / 4 / 2 | ≈ 231,996 (one run, 4 reviews) | 10 |
| 2026-12-13 | review-03 GIS — delta (ADR-008 v2.0) | boundary source @ `74ca25a` | [report](phase-03/03-gis-delta-2026-12-13.md) | PASS WITH CONDITIONS | 0 / 2 / 6 / 1 | (shared) | (shared) |
| 2026-12-13 | review-07 AI output — re-review | G3 pack v5.1 @ `74ca25a` | [report](phase-03/07-ai-output-G3-pack-v5-rereview-2026-12-13.md) | FAIL — fixes in D-36 (pack v5.2) | 0 / 3 / 3 / 1 | (shared) | (shared) |
| 2026-12-13 | review-01 gate — re-run | G3 plan v5.0 @ `74ca25a` | [report](phase-03/01-gate-G3-v5-rerun-2026-12-13.md) | FAIL — fixes in D-36 | 0 / 2 / 5 / 0 | (shared) | (shared) |
| 2026-12-13 | review-07 AI output — re-review | G3 pack v5.2 @ `21d7cfa` | [report](phase-03/07-ai-output-G3-pack-v52-2026-12-13.md) | PASS WITH CONDITIONS | 0 / 0 / 1 / 0 | ≈ 142,422 (one run with the row below) | 4 |
| 2026-12-13 | review-01 gate — re-run | G3 plan v5.0 @ `21d7cfa` | [report](phase-03/01-gate-G3-v52-2026-12-13.md) | PASS WITH CONDITIONS (GitHub cycle, RV-GT-49) | 0 / 0 / 3 / 1 | (shared) | (shared) |
| 2026-12-14 | review-08 task specs (first run) | task-specs.md v1.0 @ `385aff3` | [report](phase-03/08-task-specs-2026-12-14.md) | PASS WITH CONDITIONS | 0 / 13 / 10 / 2 | ≈ 256,000 (shared with the gate run below) | 11 (shared) |
| 2026-12-14 | review-01 gate | G3 pack v6.0 @ `385aff3` | [report](phase-03/01-gate-G3-v6-2026-12-14.md) | FAIL (0 Blocker) | 0 / 7 / 4 / 1 | (shared) | (shared) |
| 2026-12-14 | review-08 task specs — **re-review** (incl. GIS check of ADR-008 v3.1) | task-specs v1.1 @ `24dff1c` | [report](phase-03/08-task-specs-rereview-2026-12-14.md) | PASS | 0 / 0 / 5 / 1 | ≈ 225,000 (shared with the two runs below) | 9 (shared) |
| 2026-12-14 | review-07 AI output | G3 pack v6.1 @ `24dff1c` | [report](phase-03/07-ai-output-G3-pack-v61-2026-12-14.md) | FAIL (fixed in D-40) | 0 / 2 / 2 / 1 | (shared) | (shared) |
| 2026-12-14 | review-01 gate — re-run | G3 v6.1 @ `24dff1c` | [report](phase-03/01-gate-G3-v61-2026-12-14.md) | FAIL (0 Blocker; text fixes in D-40) | 0 / 2 / 4 / 1 | (shared) | (shared) |

**Value so far:** 5 first runs found 10 Blockers and 40 Majors that the author had missed, including a sign-out that did not end the server session, untraced business rules, and approved documents changed without record. The 2 re-review runs (4 reviewers, ≈ 505,000 tokens, 20 min) confirmed most fixes and found 1 more Blocker (photo could not be chosen by keyboard) and 7 more Majors, fixed in D-33 and confirmed by the scoped re-reviews of 13/12 (one Major left, RV-AR-28, planned in T-09/T-12). The gate review of plan v5.0 found no Blocker but 10 Majors, mostly an under-costed time estimate and documents not brought in line with the new build mode (D-36). Dates: the first five runs ran late on 11/12 UTC; their report files carry the local date 12/12.
