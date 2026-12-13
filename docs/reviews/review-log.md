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

**Value so far:** 5 first runs found 10 Blockers and 40 Majors that the author had missed, including a sign-out that did not end the server session, untraced business rules, and approved documents changed without record. The 2 re-review runs (4 reviewers, ≈ 505,000 tokens, 20 min) confirmed most fixes and found 1 more Blocker (photo could not be chosen by keyboard) and 7 more Majors, fixed by the author in D-33; independent re-review of those fixes pending. Dates: the first five runs ran late on 11/12 UTC; their report files carry the local date 12/12.
