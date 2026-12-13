# AI Output Independent Reviewer (review-07) — G3 pack v5.1, scoped re-review (QR-07)
Date 2026-12-13 · Reviewer context: independent sub-agent, fresh context. I read repository files only and did not see the authoring chat. · Commit reviewed: snapshot `74ca25a` ("fix gate review of plan v5 (D-36)"). It is read-only, has no `.git` and is not pushed.
Scope: `docs/03-engineering/G3-review.md` v5.1 (77 lines), checked against RV-AI-20…31 (`07-ai-output-G3-pack-v5-2026-12-13.md`). I re-checked every figure against its source: implementation-plan §0–§0d, §3, §4 (generated totals), §8, §9; test-cases Coverage; `time-share.py`.
Method: on a copy, I ran `check-methodology.py`, `check-coverage.py`, `approvals-hashes.py --check`, `time-share.py`, `build-time.py`, `gen-plan-coverage.py`, `gen-backlog.py` and `gen-matrix.py`. All passed, and `diff -r` showed no change. I used the two delta reviews of today: `04-security-delta-2026-12-13.md` and `03-gis-delta-2026-12-13.md`.
The pack lines §5:56 ("results are added here before sending") and §6:61 (cycle links) are placeholders and are not findings. **This review advises; the AI approves nothing.**

## Verdict: FAIL (the skill's AI-04 rule applies; the fixes are small, about 30 min)
- **Closed:** 11 of the 12 earlier findings. The 12th (RV-AI-29) is closed as asked, but the figure it added is now stale (RV-AI-34). In particular, the time section is now honest: target 4–5 h, estimate ≈ 7 h (6–8 h), the activities outside the tasks are counted, and the agent's cost is shown. Every total recomputes from the generated plan.
- **Why it fails:**
  - Two figures are wrong (AI-04): the methodology share and the agent run-time range.
  - One claim is stronger than the plan supports (AI-09): "required tests not reduced", while T-17 narrows TC-072 (NFR-02 browsers).
  - The sea-acceptance consequence of ADR-008 v2.0 is presented "for information" against approved A-02 (escalated from the GIS delta review).

## Earlier findings — status
| ID | Was | Now | Evidence |
|---|---|---|---|
| RV-AI-20 | Major | **Closed** | L11 "≈ 20 دقيقة". plan §6.1 = 8 + 4 + 8 = 20 min |
| RV-AI-21 | Major | **Closed** | L52 "لا مراجعة مستقلة لكل PR". The per-task review-07 DoD has been removed: gen-backlog.py:50, backlog/T-*.md, task.md:22, PR template:12. review-07 SKILL:8 "gate packs only". WORKFLOW:45 says 5 runs |
| RV-AI-22 | Major | **Closed**, with one new residue | L31–37 count the work outside tasks (§0c), the 20 % fix allowance and the range. T-16/17/18 are re-costed. Residue: T-17 achieves its minutes by narrowing TC-072 → RV-AI-32 |
| RV-AI-23 | Minor | **Closed** | L61 "مخطط لها، تُنفَّذ قبل الإرسال"; run-cycle.sh is v5 / D-36 |
| RV-AI-24 | Minor | **Closed** | L55 "على النسخة 3.1"; L56 delta reviews (placeholder) |
| RV-AI-25 | Minor | **Closed** | TIME-LOG §Build has columns for agent minutes and tokens (TIME-LOG:43). (TIME-LOG:47 still says "Notes column", see the gate report) |
| RV-AI-26 | Minor | **Closed** | L27 TC-084 ≤ 300 KB. test-cases:106. architecture:105. ADR-006:30 |
| RV-AI-27 | Minor | **Closed** | T-02 holds the study and TC-038 reference points (plan:100). The method itself is weak → GIS RV-GIS-24, RV-AI-37 |
| RV-AI-28 | Minor | **Closed** | L67 D-01/D-02 row |
| RV-AI-29 | Note | **Closed as asked**, figure now stale → RV-AI-34 | L42 |
| RV-AI-30 | Note | **Closed** | L73 A-07. ADR-004:32–33 |
| RV-AI-31 | Minor | **Closed** | L52 "معظم أنواع" (most kinds) + the WORKFLOW link |

## Checklist results
| ID | Result | Evidence |
|---|---|---|
| AI-01 | ⚠️ | The asks in §7 are complete, but the sea question is not asked as a decision (RV-AI-33) |
| AI-02 | ✅ | No new scope |
| AI-03 | ✅ | Every link resolves (check-methodology: 70 files). The cited ADR versions match their headers (003 v4.0, 004 v3.0, 006 v2.1, 007 v2.0, 008 v2.0, 013 v3.0, 014 v2.0) |
| AI-04 | ❌ | RV-AI-34, RV-AI-35. All other figures recompute (table below) |
| AI-05 | ✅ | No new external facts in the pack |
| AI-09 | ❌ | RV-AI-32, RV-AI-36, RV-AI-37 |
| AI-10 | ✅ | Generators leave no diff; approval hashes PASS |
| AI-06/07/08 | N/A | Document |

## Findings
| ID | Severity | Finding | Evidence | Required action |
|---|---|---|---|---|
| RV-AI-32 | **Major** (AI-09) | **The pack says required tests were not reduced, but the plan narrows the browser test.** L40 says "لم يُخفَّض: المهام والاختبارات المطلوبة" (required tests not reduced). TC-072 (manual, High) and NFR-02 (approved, Q56) require Chrome, **Edge**, Firefox and **Safari (iOS)**. T-17 now runs Playwright Chromium/Firefox/WebKit plus "one real phone (iOS Safari **or** Android Chrome)". WebKit is not Safari, Edge is not named, and if Android is chosen no Safari is tested. This is the kind of paper reduction the BO ruled out (feedback 3 §3) | G3-review.md:40. plan:115. test-cases:132. SRS:113 | Either cost T-17 for TC-072 as written (≈ +15 min) or change TC-072 through a recorded decision shown to the BO. Then make L40 true |
| RV-AI-33 | **Major** (AI-01/AI-09) | **Sea acceptance is offered "for information" when it needs a decision.** L74 offers "land only or a different sea limit" as a business rule the BO *may* decide. In fact the current default (the territorial sea, up to ≈ 22 km offshore) contradicts approved A-02 ("the sea is rejected"), and the BO said no geographic tolerance may be added without approval. L24 "بلا سماحية مضافة" (no added tolerance) is literally true but hides the magnitude | G3-review.md:24, :74. SRS:147. ADR-008:24. GIS delta RV-GIS-23 | Make L74 a decision row with the magnitude, or switch the default to land-only and ask whether coastal structures need sea acceptance |
| RV-AI-34 | **Major** (AI-04) | The methodology share is quoted as "≈ 30 % (≈ 36 %) … `time-share.py`". The script on this commit prints **32.3 % (38.3 %)** of 28.95 h, because the D-36 hour is now logged. The figure understates the metric the BO criticised | G3-review.md:42. `time-share.py` output. TIME-LOG:38 | Re-run the script after the last time-log row and quote the output with its date |
| RV-AI-35 | Minor (AI-04) | Agent run time "≈ 4–8 h" is not what the plan's own per-task range gives: 18 × 10–30 min = **3–9 h** | G3-review.md:39. plan:70 | Write 3–9 h, or narrow the per-task range |
| RV-AI-36 | Minor (AI-09) | L55 says the v5.0 FAILs "أُصلحت في D-36" (were fixed in D-36). Under QR-07 only a re-review closes a finding, and this re-review does not close all of them | G3-review.md:55. QUALITY-RULES QR-07 | "Fixes in D-36; re-review: <verdict>" |
| RV-AI-37 | Minor (AI-09) | "دقة الملف تُقاس في T-02" (the file's accuracy is measured in T-02) overclaims. The T-02 check has no reference to measure against and no pass rule (GIS RV-GIS-24) | G3-review.md:24 | "Checked in T-02 against reference points and a second source" |
| RV-AI-38 | Note | X-01 / L35 count **4** review reports to read; plan §8 and WORKFLOW:45 count **5** runs (G6 gate + review-07 on its pack) | plan:62, :239. G3-review.md:35 | Say "4 reports (G6 gate and its pack review read together)" |

**Counts:** Blocker 0 · Major 3 · Minor 3 · Note 1.

## Recomputed figures
| Pack claim | Source | Recomputed | OK? |
|---|---|---|---|
| 18 tasks ≈ 4.5 h | plan §3 | 30+20+20+20+10+10+12+20+15+12+12+18+15+6+12+10+20+10 = 272 min = 4.53 h. gen-plan-coverage: "272 min" | ✅ |
| Outside tasks ≈ 1.6 h | plan §0c | 40+20+20+18 = 98 min = 1.63 h | ✅ |
| Fix 20 % ≈ 0.9 h | plan §4 | 14+6+2+2+7+2+2+4+3+1+10 = 53 min = 0.88 h | ✅ |
| Total ≈ 7 h (6–8) | plan §4 | 272+98+53 = 423 min = 7.05 h | ✅ (range: see the gate report) |
| OE ≈ 20 min | plan §6.1 | 20 | ✅ |
| Tokens 3–7 M + 1.1 M | plan §0d, §8 | 18 × 150–400 k = 2.7–7.2 M; 5 × 215 k = 1.08 M | ✅ |
| Agent run time 4–8 h | plan §0d | 18 × 10–30 min = 3–9 h | ❌ RV-AI-35 |
| Calendar 2–3 days | plan §0d | estimate, as stated | ✅ |
| Methodology 30 % / 36 % | time-share.py | 32.3 % / 38.3 % | ❌ RV-AI-34 |
| Release stops | plan §9 (generated) | 120 / 146 / 216 / 263 / 325 min (84+36; +12+14; +42+14+14; +22+18+7; +62) | ✅ |
| Critical path | plan §4.1 | 30+20+20+10+10+20+18+15+12+20+10 = 185 of 272 min | ✅ |
| TC-084 300 KB; two real-DB TCs | test-cases:56–57, :106 | TC-082, TC-083; 84 TCs, 81 required (Coverage) | ✅ |
| DB move ≈ 27 h | ADR-013:26–35 | 3+3+2+2+5+6+3+3 = 27 | ✅ |
| Session 8 h / 12 h | ADR-007:37 | same | ✅ |
| G2 hash `b963b5b0…` | approvals-hashes --check | PASS | ✅ |

## Approval honesty
No new human approval is recorded. G3 is "Pending" (approvals.md:11). G1/G2 are stated as verbal. D-34…D-36 name the AI Lead and say "G3 awaits the BO". §8 does not imply that implementation starts before approval.
