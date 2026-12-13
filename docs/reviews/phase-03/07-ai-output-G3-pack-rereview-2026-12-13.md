# AI Output Independent Reviewer (review-07) — G3 gate pack, scoped re-review (QR-07)
Date 2026-12-13 · Reviewer context: independent sub-agent, fresh context, repository files + GitHub REST API (read-only); no authoring chat · Commit reviewed: `6117c9a` (read-only snapshot, no `.git`; not on GitHub yet)
Scope: RV-AI-01…11 of `docs/reviews/phase-03/07-ai-output-G3-pack-2026-12-13.md`, and **every figure** in `docs/03-engineering/G3-review.md` v3.1 (94 lines), re-checked against its sources. Standard: `.claude/skills/review-07-ai-output/SKILL.md`, `docs/reviews/README.md`.
Method: the generators and checks were run on a copy (no diff against the snapshot afterwards). Plan totals, allowances and stopping points were recomputed with my own parser. SRS, US and FEAT counts were taken by grep, `sha256sum` was run on the prototype, and `time-share.py` was re-derived by hand from TIME-LOG. GitHub was read with `gh api` (commits, CI runs, tags, milestones) and `check-backlog-sync.py`.

## Purpose (AI-01)
The pack must tell the BO accurately what G3 covers and exactly what he is asked to decide, with no claim stronger than its evidence.

## Verdict: PASS
All 11 earlier findings are closed except RV-AI-05 (the green-CI link). That one waits for the push and is a sending condition, not a defect in the text; see the gate re-run (RV-GT-20). The four Majors are fixed:
- §1 now separates the G1 baseline (6 BR, 12 FEAT) from v1.0.1, which is pending.
- §7 lists every pending item in approvals.md.
- §2 names the AI Lead as the decider and records the AI's SQL Server recommendation.
- §5 no longer calls unreviewed fixes "fixed".

Every figure recomputes. Two new Minors: line 15 contradicts line 21 on who proposed the database, and the 27 % methodology share depends on a phase tagging that differs from WORKFLOW's definition. The last row of §5 and the CI link in §4 are placeholders to be filled from this run and the push. That is expected and not a finding.

## Checklist results
| ID | Result | Evidence |
|---|---|---|
| AI-01 | ✅ | §7 (L80–91) covers G3, G1/G2 written confirmation, v1.4.4, SRS v1.0.1 etc., OE-01…03 + A-06, G2 documents + screen-specs, D-01/D-02, Q73–Q76, CR-01…05; each matches a "Pending" entry in approvals.md:28–32, :49–53 or DECISION-LOG.md:5–6 |
| AI-02 | ✅ | No new scope; OE and CR shown as optional / out of scope |
| AI-03 | ✅ (Minor RV-AI-12) | Links resolve (`check-methodology.py`: 69 files link-checked, PASS); decider statements match ADR-004:2, D-28 |
| AI-04 | ✅ | Table below: all match |
| AI-05 | ✅ | .NET 10 LTS to 14 Nov 2028: research note :55 and ADR-002:25 cite the official .NET support policy (verified on 13/12 by the first run; no change since). GPS "5–20 m" removed |
| AI-09 | ✅ (Minor RV-AI-13) | §5 states re-reviews pending; RV-SEC-26 stated as a G4 condition; methodology figure given |
| AI-10 | ✅ | Generators: no diff; `approvals-hashes.py --check` PASS; backlog in sync (50 issues) |

## Status of earlier findings
| ID | Was | Now | Evidence |
|---|---|---|---|
| RV-AI-01 | Major | **Closed** | L8 "SRS v1.0: 6 BR, 12 FEAT, 33 FR, 12 NFR, 15 US · G1 (D-06), verbal". L9 v1.0.1 (BR-07, FEAT-00, AC numbering) "awaiting your acceptance". Matches SRS.md:3–4 and approvals.md:28–29 |
| RV-AI-02 | Major | **Closed** | L11 OE/A-06 "awaiting your decision"; §7 L83–85 (G1 documents, OE-01…03 + A-06, G2 corrections + screen-specs) |
| RV-AI-03 | Major | **Closed** | L21: "decision by Osama Alaa (AI Lead) … AI recommendation was SQL Server 2025" = ADR-004:2, D-28 (see RV-AI-12 for L15) |
| RV-AI-04 | Major | **Closed** | L56–59: "author's edits in D-33; independent re-review: see last row"; L58 traceability Blocker verified by review-01 on 13/12 (01-gate-G3-2026-12-13.md RV-GT-17 text); L56 RV-SEC-26 "closes by review on S0 code (condition before G4)"; L62 placeholder for these results |
| RV-AI-05 | Minor | **Open → sending condition** | L46 "green CI run link: added after the push". `gh api …/commits/6117c9a` → 422; last CI run on `48fd306` = failure (see the gate re-run) |
| RV-AI-06 | Minor | **Closed** | L52 "tokens and minutes recorded from 12/12"; review-log.md:2 explains the "—" rows |
| RV-AI-07 | Minor | **Closed** | L60 review-07 row with link; L61 review-01 rows with links |
| RV-AI-08 | Minor | **Closed** | L64 "defect fixes only (accessibility, Arabic display, dates)"; v1.4.4 marker in the prototype (index.html:413); hash `bec0ebd6…` = sha256sum = approvals.md:49 |
| RV-AI-09 | Minor | **Closed** | L73 GPS risk "(only if OE-01 is built)", no unsourced range |
| RV-AI-10 | Minor | **Closed** | implementation-plan.md:27 "→ 138 h", "+17 h, ≈ 17 %"; :195 "≈ 42 h" |
| RV-AI-11 | Note | **Closed** (figure given) | L40 "≈ 27 %, computed by `time-share.py`; target ≤ 15 % from Phase 04"; basis remark → RV-AI-13 |

**Counts (11):** Closed 10 · Open 1 (RV-AI-05, sending condition).

## Findings (new)
| ID | Severity | Finding | Evidence | Required action | Owner / due |
|---|---|---|---|---|---|
| RV-AI-12 | Minor (AI-03) | L15 says every decision "was proposed by the AI" and is owned by Osama Alaa. Six lines later (L21) and in ADR-004:2, the PostgreSQL decision is the AI Lead's, **against** the AI's SQL Server proposal. The general sentence undoes the correction made for RV-AI-03. | G3-review.md:15, :21; ADR-004:2 | "Each decision is owned by Osama Alaa (AI Lead); all but the database follow the AI's proposal" | AI author · before sending |
| RV-AI-13 | Minor (AI-09; QR-12) | **The basis of "≈ 27 %" is not stated and differs from WORKFLOW's definition.** WORKFLOW.md:49 counts "re-work of documents" as methodology (phase 00). TIME-LOG.md:30–31 book the D-33 re-review fixes (prototype 1.0 h, ADRs/TCs 0.75 h) as phases 02 and 03. The earlier batch of review fixes (D-22…D-24) stays inside the 1.5 h "00–03" row, which the script counts as methodology. By WORKFLOW's definition the share is (6.35 + 1.75) / 23.45 = **34.5 %**. The gate run of 13/12 reported 33.8 % before the split. The split followed RV-GT-26's request, so this is a definition conflict and not a hidden change. The BO's 13/12 concern was exactly this figure. | `time-share.py` → 6.35 / 23.45 h = 27.1 %; TIME-LOG.md:21, :28–32; WORKFLOW.md:49; 01-gate-G3-2026-12-13.md RV-GT-26 | Say in L40 what is counted ("reviews, gate packs and process documents; fixes to deliverables counted in their phase"). Change WORKFLOW:49 to match, or re-tag so that both batches are treated alike, and quote the result | AI author · before sending |
| RV-AI-14 | Note | Placeholders to fill before sending, from these runs: L62 → review-05 re-review 2 **PASS WITH CONDITIONS** (1 Major RV-AR-28), review-03 re-review 2 **PASS**, review-07 re-review **PASS**, review-01 re-run (see its report). L46 → URL of the green CI run on the pushed commit. Also update L57/L59 "see last row". | G3-review.md:46, :57, :59, :62 | Fill them, then re-hash nothing (the pack is not a baselined file) | AI author · before sending |

**Counts — new:** Blocker 0 · Major 0 · Minor 2 · Note 1.

## Recomputed figures (every figure in v3.1)
| Pack (line) | Source | Recomputed | Match |
|---|---|---|---|
| Earlier totals 98 / 116 / 156 h (L3) | plan:27 history | 98 → 110 → 116 → 114 → 156 → 138 | ✅ |
| G1: 6 BR, 12 FEAT, 33 FR, 12 NFR, 15 US (L8) | SRS.md:3–4, :10; approvals.md:28–29 | now 7 BR / 13 FEAT (v1.0.1 adds BR-07, FEAT-00) → 6 / 12 at G1; FR 33, NFR 12 (grep of SRS tables); US-01…15 | ✅ |
| Approved prototype `b963b5b0…` (L10) | approvals.md:49 "Approved" column | same | ✅ |
| OE-01…03 = 5 h (L11) | plan OE table | 2 + 1 + 2 = 5; `gen-plan-coverage.py`: "5 h optional" | ✅ |
| CR-01…05 = 54 h (L12) | plan §6.2 | 4 + 16 + 8 + 14 + 12 = 54 | ✅ |
| 15 decisions (L14) | `adr/` | ADR-001…015, 15 files; owner on all (13 "Decision owner/Decided by", ADR-006/008 → BO via Q75/Q73) | ✅ |
| .NET 10 LTS to Nov 2028 (L19) | research :55, ADR-002:25 | 14 Nov 2028 | ✅ |
| DB move ≈ 3.5 days (L22, L90) | ADR-013:35 | ≈ 27 h ÷ 8 = 3.4 | ✅ |
| 37 tasks, 11 slices, 115 h (L35) | plan §3 (own parser) | 37 rows; S0…S10; Σ 115.0 h (S0 22, S1 13, S2 6, S3 8, S4 20, S5 6, S6 5, S7 8, S8 6, S9 3, S10 18) | ✅ |
| 8 % + 12 % = 23 h (L36) | plan:105 | per-slice rounded 9.1 + 13.9 = 23.0 | ✅ |
| ≈ 138 h ≈ 17 days (L37) | plan:105 | 138.0 h ÷ 8 = 17.25 | ✅ |
| Methodology ≈ 27 % (L40) | `time-share.py` | 6.35 / 23.45 = 27.1 % (by hand: 0.5+0.5+1.0+1.5+0.5+0.25+0.25+0.5+0.35+1.0) | ✅ as computed; basis RV-AI-13 |
| 13 FEAT + 37 T + 5 releases, in sync (L46) | `check-backlog-sync.py`, `gh api` milestones | "Backlog in sync: 50 issues match"; v0.1, v0.2, v0.3, v0.4, v1.0 | ✅ (CI link pending) |
| 81 TCs; 78 required, 3 optional; full coverage (L47) | `check-coverage.py`; test-cases.md:142 | 81 rows; 74 H + 4 M + 3 optional; FR 32/32 (+FR-16 optional), BR 7/7, NFR 12/12 | ✅ |
| 4 independent reviewers (L49) | WORKFLOW.md:39–42 | review-04, -03, -05, -01 | ✅ |
| Security 22 of 25 closed (L56) | 04-security-rereview | 22 closed, 3 partly | ✅ |
| Issues #1–#50 (L58) | `gh api`, issue-map.tsv | 50 | ✅ |
| v1.4.4 `bec0ebd6…` (L64) | sha256sum; approvals.md:49 | `bec0ebd687389f01…d51b8b` | ✅ |
| Q73 default "OSM admin ∩ land + 500 m at sea" (L87) | bo-queries.md:99; ADR-008:16 | consistent | ✅ |
| Q74 8 h / 12 h (L88) | bo-queries.md:100; ADR-007:38 | same | ✅ |
| D-01/D-02 pending (L86) | DECISION-LOG.md:5–6 | "AI, pending BO ack (asked in the G3 pack)" | ✅ |

## Follow-ups created
None (read-only). Proposed: RV-AI-12/-13 text edits and the RV-AI-14 placeholders in the same commit as the push. No further review-07 run is needed for these text-only edits, unless the gate reviewer asks for one. Add a row for this run to `docs/reviews/review-log.md`.
