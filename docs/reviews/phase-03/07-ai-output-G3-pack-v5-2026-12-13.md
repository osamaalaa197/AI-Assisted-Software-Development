# AI Output Independent Reviewer (review-07) — G3 gate pack v5.0
Date 2026-12-13 · Reviewer context: independent sub-agent, fresh context. I read the repository files and used the GitHub REST API (`gh api`, read-only). I did not see the authoring chat. · Commit reviewed: snapshot "plan v5.0 — AI agent builds, 4-5 h of AI Lead time (D-35)". It is a read-only copy with no `.git` and is not pushed yet; GitHub `main` = `185f301`, plan v3.1.
Scope: `docs/03-engineering/G3-review.md` v5.0 (Arabic, 71 lines). I checked every figure and claim against implementation-plan.md §0/§0a/§0b/§3/§4/§7/§9, architecture.md §8, ADR-003/004/006/007/008/013/014, LIFECYCLE.md, test-cases.md Coverage, approvals.md, DECISION-LOG D-34/D-35, open-findings.md and WORKFLOW.md. Standard: `.claude/skills/review-07-ai-output/SKILL.md`.
Method: on a copy, I ran `check-methodology.py`, `check-coverage.py` (also `--write`), `approvals-hashes.py --check`, `time-share.py`, `gen-plan-coverage.py`, `gen-backlog.py` and `gen-matrix.py`. All passed, and `diff -r` against the snapshot showed no difference. I recomputed the plan totals by hand from the §3 task table.
**This review advises; the AI approves nothing.** The BO-only items in pack §7 are *pending BO*. The line in §5 L52 saying the gate result "is added here before sending" is a placeholder and is not a finding.

## Purpose (AI-01)
The pack must tell the BO accurately what G3 covers, what the 4–5 h scenario does and does not include, and what he is asked to decide. No claim may be stronger than its evidence, and no approval may be claimed that the BO has not given.

## Verdict: FAIL (the skill's AI-04 rule applies; the fixes are small)
- **Totals:** every plan total in §3 recomputes correctly (256 / 27 / 283 min, 94 min at v0.1).
- **Approvals:** no approval is claimed that the BO has not given. §1 marks G1/G2 as verbal, and every post-approval change is *pending*, matching approvals.md.
- **Labels:** the proven/expected/estimate labels are present. The 4.7 h figure is called an estimate, not a measurement, and the main risk is named.
- **Why FAIL:** two figures are wrong (AI-04).
  - §1 states the optional enhancements as **5 hours**; the plan now says **20 min**.
  - §3 says only **5 independent reviews**. The method itself adds a review-07 on 1 PR in 6, and every generated task issue requires a review-07 PASS.
- **Also missing:** the 4–5 h claim does not say what it leaves out (AI-09).

## Checklist results
| ID | Result | Evidence |
|---|---|---|
| AI-01 | ⚠️ | §7 covers G3, G1/G2 written confirmation, SRS v1.0.1, OE/A-06, G2 corrections, v1.4.4, screen-specs and CR-01…05. Missing: the D-01/D-02 acknowledgment that DECISION-LOG:5–6 still says is "asked in G3-review §7" (RV-AI-28) |
| AI-02 | ✅ | No new scope. OE and CR are shown as optional or out of scope; enterprise production is out of scope (Q75) |
| AI-03 | ⚠️ | All links and anchors resolve (check-methodology: 70 files). The ADR versions cited match the ADR headers. Two claims point at tasks or TCs that do not carry them (RV-AI-26, RV-AI-27) |
| AI-04 | ❌ | RV-AI-20 (OE 5 h), RV-AI-21 (5 reviews). Everything else recomputes (table below) |
| AI-05 | ✅ | No new external facts. Licence statements (ODbL, GADM non-commercial) and .NET 10 support are as already sourced in the research note and ADR-008 |
| AI-09 | ❌ | 4–5 h without its exclusions (RV-AI-22). Cycle described as done (RV-AI-23). Agent time "logged by itself" (RV-AI-25). "Every recurring issue became a rule/check" (RV-AI-31) |
| AI-10 | ✅ | The generators leave no diff, and approvals hashes PASS |
| AI-06/07/08 | N/A | Document, not code |

## Findings
| ID | Severity | Finding | Evidence | Required action |
|---|---|---|---|---|
| RV-AI-20 | **Major** (AI-04) | Optional enhancements are stated as "5 ساعات". In v5.0 they total **20 min** of AI Lead time (8 + 4 + 8). "5 h" is the v2.2 hands-on figure | G3-review.md:11 vs implementation-plan.md:188–193, :7 | Write "≈ 20 دقيقة من وقتي (تقدير)" |
| RV-AI-21 | **Major** (AI-04/AI-09) | "Only 5 independent reviews planned" understates the method. The pack also calls the reviews risk-based, but every task requires a review-07 PASS (see the evidence). The AI Lead's minutes for reading these reviews are not in the plan | G3-review.md:39, :49. WORKFLOW.md:37 samples review-07 on **1 PR in 6** (18 PRs → 3 more runs). Generated issue DoD `review-07 (AI output) PASS on the PR` in all 18 `scripts/github/backlog/T-*.md:17` (gen-backlog.py:50) and `.github/ISSUE_TEMPLATE/task.md:22`. PR template :12 calls for review-07 whenever a PR "touches rules, security, spatial or data model", which covers most tasks | State the true number (5 + 3 sampled) **or** remove the per-task review-07 DoD and narrow the PR-template trigger. Then make the pack, WORKFLOW and generators agree |
| RV-AI-22 | **Major** (AI-09) | §3 presents "≈ 4.3 h for 18 tasks … browser check … merge" with no list of what is **not** in it, and several tasks cannot fit their minutes (details below the table) | Missing from the minutes: G6/G-pack and v0.1/slice reports to the BO (plan §7:209, §7a:217), handling re-reviews after Major findings (QR-07), time logging, agent token cost, calendar time. Implausible minutes: T-17 (implementation-plan.md:99, 25 min) includes 4 × 5 min of review reading (:56), which leaves ≈ 5 min for manual TC-072 on 4 browsers incl. iOS Safari, the TC-071 keyboard pass and 390 px. T-16 6 min includes manual TC-069 restore with evidence (:98). T-18 8 min includes TC-073 on a clean machine (:100) | Add one line "خارج الـ 4–5 ساعات: …". Re-cost T-16/T-17/T-18 (see gate review RV-GT-40). If the honest total is above 5 h, say so |
| RV-AI-23 | Minor (AI-09) | §6 describes the GitHub cycle in the present tense, as if it had been run on "this change itself". It has not been run: issues on GitHub are plan v3.1 (#14 "T-01: Solution with 3 projects…"), and `main` = `185f301`. Links are promised in D-34, but this change is D-35, and `run-cycle.sh` still names plan v4 / D-34 | G3-review.md:57. run-cycle.sh:6, :12, :36, :43, :77 | Say "planned — evidence links added after `run-cycle.sh` runs (D-35)". Do not send before the links exist (BO §7) |
| RV-AI-24 | Minor (AI-09) | "Results of the last round" (Arabic UX PWC, GIS PASS, pack PASS, gate PWC) are results on **plan v3.1 @ `6117c9a`**, and the pack does not say so. The D-34 risk-area changes (ADR-007 v2.0 Identity / lockout disabled; ADR-008 v2.0 new boundary source with territorial-sea acceptance) have had no independent review | G3-review.md:52. review-log.md:18–21 | Add "(على النسخة 3.1)" and one line on whether the D-34 security and GIS changes were reviewed or why not |
| RV-AI-25 | Minor (AI-09) | The pack says agent run time "بيتسجل لوحده" (is logged by itself). No mechanism exists: it is written by hand in the Notes column | G3-review.md:36. TIME-LOG.md:40 | "يُسجَّل في سجل الوقت لكل مهمة" |
| RV-AI-26 | Minor (AI-03) | The map-payload example says "expected, measured in T-13", but no TC measures it. Its sources cite TC-058, which tests that list and map return the same results. QR-13 requires a named TC | G3-review.md:27. architecture.md:105. ADR-006:30. test-cases.md:105 | Add a TC with a size threshold, or cite only T-13 and fix the sources |
| RV-AI-27 | Minor (AI-03) | The pack says the boundary file's accuracy is measured in T-02, but T-02 does not include the accuracy study, and the reference-point test TC-038 is closed by T-08 | G3-review.md:24. implementation-plan.md:84, :90. ADR-008:26 | Add the accuracy study and TC-038 (reference points) to T-02, or change the pack to T-08 |
| RV-AI-28 | Minor (AI-01) | D-01/D-02 (lifecycle, gate approvers) are still "pending BO ack (asked in G3-review §7)", but §7 v5.0 no longer asks for them | DECISION-LOG.md:5–6. G3-review.md:59–68 | Add the row back, or update D-01/D-02 |
| RV-AI-31 | Minor (AI-09) | The pack claims that "every recurring kind of finding became a skill rule or an automated check". Stale references still recur (TC-074 still describes the 3-project rule; PROJECT-PROFILE still cites ADR-003 v3.0), and WORKFLOW itself says figures in prose are not automated | G3-review.md:49. test-cases.md:133. PROJECT-PROFILE.md:24. WORKFLOW.md:36 | Soften to "most kinds…" and cite the WORKFLOW table |
| RV-AI-29 | Note | The methodology share is not quoted. `time-share.py` prints 29.9 % today (36.1 % with review fixes). A 15 % target per slice means 1–9 min on slices of 7–61 min | G3-review.md:39 | Quote the script output with its date. Measure the target per release |
| RV-AI-30 | Note | The database row cites ADR-004's TCO, but ADR-004 treats "no database imposed" (Q76) as "no licence available". BO §1 asked about licences the company already has | G3-review.md:20. ADR-004:32 | One line on existing SQL Server/Oracle licences (ask, or state as an assumption) |

**Counts:** Blocker 0 · Major 3 · Minor 7 · Note 2.

## Recomputed figures
| Pack claim | Source | Recomputed | OK? |
|---|---|---|---|
| SRS v1.0: 6 BR, 12 FEAT, 33 FR, 12 NFR, 15 US | SRS.md, features.md, user-stories.md | BR-01…06 (+BR-07 in v1.0.1); FEAT-01…12 (+FEAT-00); 45 FR+NFR rows; 15 US | ✅ |
| G2 hash `b963b5b0…` | approvals.md:41 | same | ✅ |
| 18 tasks | plan §3 | 18 | ✅ |
| ≈ 4.3 h AI Lead time | plan §3 | 20+15+20+20+10+10+12+20+15+12+12+18+15+6+12+6+25+8 = 256 min = 4.27 h | ✅ |
| Fix 10 % ≈ 27 min | plan §4 | 6+3+1+1+4+1+1+2+2+1+5 = 27 | ✅ |
| Total ≈ 4.7 h | plan §4 | 283 min = 4.72 h | ✅ |
| v0.1 ≈ 94 min | plan §9 | 61+33 = 94; then 118 / 183 / 227 / 283 | ✅ |
| Critical path | plan §4.1 (generated) | 173 of 256 min, confirmed by the generator | ✅ |
| OE "5 h" | plan §6.1 | 20 min | ❌ RV-AI-20 |
| 5 independent reviews | WORKFLOW:37, :44 | 5 + 3 sampled review-07 (+ per-task review-07 in issue DoD) | ❌ RV-AI-21 |
| Session 8 h idle / 12 h absolute | ADR-007:37 | same | ✅ |
| DB move ≈ 27 h, estimate | ADR-013:26–36 | 3+3+2+2+5+6+3+3 = 27 (hands-on hours, v4.0 unit, ADR-013:25) | ✅ |
| Real-DB TCs 038, 040–045, 017, 082, 083 | architecture.md:107. test-cases.md | all exist; 082/083 are type I | ✅ |
| Two new real-DB TCs; required TCs | test-cases.md Coverage | TC-082, TC-083; 83 TCs, 80 required, 3 optional | ✅ |
| Last-round results | review-log.md:18–21 | match, but on v3.1 | ⚠️ RV-AI-24 |

## Approval honesty
- No new human approval is recorded. approvals.md §G3 says "Pending".
- G1 and G2 are stated as verbal; the G2 approval is by delegation, with written confirmation requested.
- SRS v1.0.1, OE/A-06, v1.4.4 and screen-specs are all *pending BO*.
- D-34 and D-35 name the AI Lead as the engineering decider and state that "G3 awaits the BO".
- The pack does not say or imply that implementation may start before G3 (§8).

## Follow-ups
After the fixes, run a scoped re-review of RV-AI-20…31 in a fresh context (QR-07) before the pack is sent.
