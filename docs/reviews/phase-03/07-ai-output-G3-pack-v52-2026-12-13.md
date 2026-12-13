# AI Output Independent Reviewer (review-07) — G3 pack v5.2, scoped re-review (QR-07)
Date 2026-12-13 · Reviewer: independent sub-agent, fresh context. I read repository files only and did not see the authoring chat. · Snapshot `21d7cfa`, read-only, no `.git`, not pushed.
Scope: `docs/03-engineering/G3-review.md` v5.2 (77 lines), checked against RV-AI-32…38 (`07-ai-output-G3-pack-v5-rereview-2026-12-13.md`). I recomputed every figure against implementation-plan §0–§0d, §3, §4, §9, test-cases Coverage, `time-share.py`, review-log, ADR-007 v2.0, ADR-008 v2.1 and open-findings.md.
Method: on the copy `/home/claude/gate7-work` (deleted afterwards), I ran check-methodology, check-coverage, approvals-hashes --check, time-share, build-time, gen-plan-coverage, gen-backlog and gen-matrix. All passed, and `diff -r` against the snapshot showed no change.
The GitHub-cycle links in §6:61 are a placeholder until `run-cycle.sh` runs, so they are not a finding. **This review advises; the AI approves nothing.**

## Verdict: PASS WITH CONDITIONS
- All 7 earlier findings are closed.
- Every figure in the pack recomputes from its source.
- One Minor remains (AI-10, version labels). Fix it before sending; it needs no further re-review.

## Earlier findings — status
| ID | Was | Now | Evidence |
|---|---|---|---|
| RV-AI-32 | Major | **Closed** | L40 names TC-072 on Chrome, Edge, Firefox and Safari. TC-072 is test-cases:133 (Playwright `chrome`/`msedge`/Firefox, plus a real iPhone in Safari). T-17 is plan:116 at 25 min. Phone CA trust is in X-05 (plan:66) |
| RV-AI-33 | Major | **Closed** | The default is now land only, matching A-02 (L24, ADR-008:24, data-model:120, TC-038 coastal points). L74 is a decision row for coastal structures |
| RV-AI-34 | Major | **Closed** | L42 says ≈ 34 % / ≈ 40 %. `time-share.py` gives 34.0 % / 39.9 % of 29.70 h, the last TIME-LOG row included |
| RV-AI-35 | Minor | **Closed** | L39 says 3–9 h. 18 × 10–30 min = 3–9 h (plan:71) |
| RV-AI-36 | Minor | **Closed** | L55: "fixes in 5.2, reviewed again before sending" |
| RV-AI-37 | Minor | **Closed** | L24: "checked against a second source with a defined pass rule (TC-085)". ADR-008:26 and test-cases:106 hold the rule |
| RV-AI-38 | Note | **Closed** | plan X-01:62 says "G6 (gate and its pack review read together)". WORKFLOW counts 5 runs |

## Checklist
| ID | Result | Evidence |
|---|---|---|
| AI-01 | ✅ | The asks in §7 are complete, and the sea question is now a decision row (L74) |
| AI-02 | ✅ | No new scope. TC-085 verifies existing FR-22 / A-02 |
| AI-03 | ✅ | The links resolve (check-methodology: 70 files). The ADR versions cited match the headers (003 v4.0, 004 v3.0, 006 v2.1, 007 v2.0, 008 v2.1, 013 v3.0, 014 v2.0). See RV-AI-39 for the v2.0 label |
| AI-04 | ✅ | See the table below |
| AI-05 | ✅ | No new external facts |
| AI-09 | ✅ | "Expected" and "estimate" labels are kept. The target and the estimate are separated (L29–L38) |
| AI-10 | ⚠️ | RV-AI-39 |
| AI-06/07/08 | N/A | The output is a document |

## Recomputed figures
| Pack claim | Source | Recomputed | OK |
|---|---|---|---|
| 18 tasks ≈ 4.6 h (L34) | plan §3 | 30+20+20+20+10+10+12+20+15+12+12+18+15+6+12+10+25+10 = 277 min = 4.62 h. gen-plan-coverage gives "277 min" | ✅ |
| Outside tasks ≈ 2.1 h (L35) | plan §0c | 40+20+20+18+30 = 128 min = 2.13 h | ✅ |
| Fix 20 % ≈ 0.9 h (L36) | plan §4 | 14+6+2+2+7+2+2+4+3+1+11 = 54 min | ✅ |
| Total ≈ 7.7 h, range 6.5–9 (L37) | plan §4:134 | 277+128+54 = 459 min = 7.65 h. The range is an estimate, as labelled | ✅ |
| OE ≈ 20 min (L11) | plan §4:135 | 20 | ✅ |
| Agent 3–9 h; tokens 3–7 M + 1.1 M (L39) | plan §0d, §8 | 18 × 10–30 min = 3–9 h. 18 × 150–400 k = 2.7–7.2 M. 5 × 215 k = 1.08 M | ✅ |
| Methodology ≈ 34 % / ≈ 40 % (L42) | time-share.py | 34.0 % / 39.9 % | ✅ |
| Release stops (L41; plan §9) | plan §4 | 84+36 = 120; +12+14 = 146; +42+14+14 = 216; +22+18+7 = 263; +68 = 331 | ✅ |
| Critical path | plan §4.1 | 30+20+20+10+10+20+18+15+12+25+10 = 190 of 277 min (generator agrees) | ✅ |
| SRS 6 BR / 12 FEAT / 33 FR / 12 NFR / 15 US (L8) | check-coverage, gen-backlog | FR 32 + optional FR-16 = 33; 13 features incl. FEAT-00; 15 US | ✅ |
| Two real-database TCs (L49); TC-084 300 KB (L27) | test-cases | TC-082, TC-083; TC-084. Coverage: 85 TCs, 82 required | ✅ |
| Session 8 h / 12 h (L21) | ADR-007 | same | ✅ |
| DB move ≈ 27 h (L25) | ADR-013 | 3+3+2+2+5+6+3+3 = 27 | ✅ |
| Review results (L55–56) | review-log:22–25 | v5.1: FAIL/FAIL. Security and GIS deltas: PWC | ✅ |

## Findings
| ID | Severity | Finding | Evidence | Fix |
|---|---|---|---|---|
| RV-AI-39 | Minor (AI-10 / QR-02) | **Three version labels each cover different content.** The pack asks the BO to approve "plan v5.0" (L3, L66). The plan's content has changed under that same label three times: 4.7 h at `99eedca`, 7 h at `74ca25a`, and 7.7 h with TC-085 now. The plan's v5.0 row still says "same required tests" (plan:11), but TC-085 is now required. ADR-007 also gained the RV-SEC-31…35 rules (ADR-007:33–37) and is still labelled "v2.0", the label of the version the delta review checked. test-cases is still "1.4" (:2), with no entry for TC-085 or the TC-009, TC-038 and TC-072 edits | G3-review.md:3, :21, :66. plan:11. ADR-007:2. test-cases:2 | Bump the labels: plan v5.1 (D-36 re-review fixes), ADR-007 v2.1, test-cases 1.5, each with a one-line change note. Cite the new labels in the pack. See also gate RV-GT-69 |

**Counts:** Blocker 0 · Major 0 · Minor 1 · Note 0.

## Approval honesty
No new human approval is recorded, and G3 is still Pending (approvals.md:58). A-07 is "pending BO" (SRS:152, approvals.md:32). §8 starts work only after approval.
