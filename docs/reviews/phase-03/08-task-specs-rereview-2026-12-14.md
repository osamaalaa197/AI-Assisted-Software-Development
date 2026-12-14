# Review 08 — Task-Level Technical Specifications — scoped re-review (QR-07)
2026-12-14 · Reviewer: independent agent in a fresh context; did not write the specs or the fixes · Commit reviewed: `24dff1c` (fixes in `f1bd8fc` and `24dff1c` on top of `385aff3`, not pushed) · Scope: RV-TS-01…25 from `docs/reviews/phase-03/08-task-specs-2026-12-14.md` and the changed sections (task-specs.md v1.1, ADR-003 v4.1, ADR-006, ADR-007 v2.2, ADR-008 v3.1, ADR-009 v1.1, ADR-011 v1.2, data-model v1.4, api-contract v1.3, ui-spec §6, TC-038/057/074/083/085, plan v6.1 §3 TC parts). Scripts were run on a copy (`/home/claude/gate9-work`), which was deleted afterwards.

This verdict is advice. It approves nothing.

## Verdict: PASS (0 Blocker, 0 Major; 6 new Minor/Note)
All 13 Majors and all 12 Minors/Notes of the first run are **closed**. The six new findings are text fixes, and none needs the BO. RV-TS-28 (boundary-check fail points) should be fixed **before T-02 starts**, because T-02 is on the critical path.

## `check-task-specs.py`, including planted errors in the new part/owner logic
The unchanged copy gives "Task specs: 18 sections complete and consistent with the plan" (exit 0). I planted these errors, one at a time, on a throw-away copy:

| # | Planted error | Caught? |
|---|---|---|
| 1 | TC-033 marked as a part in both T-14 and T-17 (so it has no owner) | ✅ "owned by no task" |
| 2 | Plan: T-05 no longer depends on T-04 | ✅ TC-001, TC-005 and TC-067 each report "owner … does not depend on T-04" |
| 3 | **Spec only:** T-05 "Depends on" changed to T-03 | ❌ **not caught** (RV-TS-26) |
| 4 | TC-067 owned by both T-04 and T-08 | ✅ two messages |
| 5 | T-09 lists TC-034 without its part mark in the spec (the plan still marks it) | ✅ "owned in the spec but a part in the plan" |
| 6 | TC-061 marked as a part with no owner anywhere | ✅ |
| 7 | T-04 spec writes "TC-001 (API part)", so the mark does not start with "(part" | ✅ caught as a mismatch |
| 8 | Plan: T-11 dropped from T-17's dependencies | ✅ TC-046 and TC-065 reported |

The 14 TCs that are split into parts are computed from the plan: TC-001, 005, 027, 033, 034, 046, 055, 065, 067, **073**, 077, 079, 081 and 083. Every one has exactly one owner, and that owner depends on every task that holds a part.

## Status of RV-TS-01…25
| ID | Was | Status | Evidence |
|---|---|---|---|
| RV-TS-01 | Major | **Closed** | `ArabicText` is built in T-06 (task-specs:118). `name_ar_norm` has a unique index (task-specs:119, data-model:76, :149). Seed recompute (task-specs:54, :119). The plan moved it to T-06 (plan:120). |
| RV-TS-02 | Major | **Closed** | `/assets/nearby` inside check is built in T-08 (task-specs:141, :147) and T-10 adds the list (task-specs:166). api-contract:27 agrees. |
| RV-TS-03 | Major | **Closed** | The part/owner rule is in task-specs:19. Owners are T-05 (TC-001/005), T-09 (TC-027), T-11 (TC-034/083), T-12 (TC-055), T-08 (TC-067), T-03 (TC-079) and T-17 (TC-033/046/065/077/081; task-specs:225-227). It is enforced by the script, see the table above. |
| RV-TS-04 | Major | **Closed** | ADR-011:25 (scope: the image only; dev-only MPL is listed but not gated; order T-01 → T-03). task-specs:34, :75, :80. |
| RV-TS-05 | Major | **Closed** | Custom `UserStore` with three interfaces, identity normaliser, claims factory and stamp format (ADR-007:29, data-model:58, task-specs:89) |
| RV-TS-06 | Major | **Closed** | `login_failures` with a sliding window, reset, 429 not counted and purge in the same request (data-model:108-115, ADR-007:33). `data_protection_keys` (data-model:117). Both are in T-02 (task-specs:47, :55). |
| RV-TS-07 | Major | **Closed** | A dummy hash, exactly one PBKDF2 verification on each path, and a test that counts hasher calls (ADR-007:37, task-specs:92, :97) |
| RV-TS-08 | Major | **Closed** (Minor residue RV-TS-27) | Overpass query and `polygonize` over all outer/inner ways, no clipping tool (ADR-008:26, task-specs:51). geoBoundaries commit and SHA-256 go in SOURCES.md (task-specs:52). Offshore point inside (task-specs:58). |
| RV-TS-09 | Major | **Closed** (Minor residue RV-TS-28) | One definition (ADR-008:28-33), and TC-085 points to it (test-cases:106). The 12–60 km rule applies to open sea only. Narrow waters are checked by overlap and named points. Deciders: the AI Lead, and the BO only for a source or A-02 change (ADR-008:33). See the GIS check below. |
| RV-TS-10 | Major | **Closed** | Riyadh days with an inclusive `to` (api-contract:78). 00:30 Riyadh fixture (test-cases:104, task-specs:184-185). |
| RV-TS-11 | Major | **Closed** (Minor residue RV-TS-30) | 11 rows added to ui-spec §6 (ui-spec:74-84). The extraction reads §6 (task-specs:70), and a missing message fails the build (task-specs:14, :78). |
| RV-TS-12 | Major | **Closed** | The old file is deleted only after commit (task-specs:143, data-model:90). The TC-083 case "replace then forced DB error keeps the old photo" (test-cases:57, task-specs:149). |
| RV-TS-13 | Major | **Closed** | `Shared/Domain/` (ADR-003:27, :36-37, :46; task-specs:11, :57). TC-074 rule (2) is updated (test-cases:135). |
| RV-TS-14 | Minor | Closed | ADR-006:43 (`data:`, tile hosts from configuration, no inline style). task-specs:32, :157, :193 |
| RV-TS-15 | Minor | Closed | Login exemption and Origin check (task-specs:16, :93) |
| RV-TS-16 | Minor | Closed | Web-side parallel rule (plan:60). task-specs:168, :177, :204 |
| RV-TS-17 | Minor | Closed (Note in RV-TS-31) | T-01 points to ADR-011 (task-specs:34). T-04 points to ADR-007 (task-specs:87). |
| RV-TS-18 | Minor | Closed | RV-AR-10/13/14/31 (task-specs:81, :131, :159, :204) |
| RV-TS-19 | Minor | Closed | task-specs:58 (offshore point), :109 (TC ids), :220 (backup content), :211 (TC-053 end point) |
| RV-TS-20 | Minor | Closed | The certificate is not in the backup (ADR-007:39, task-specs:219) |
| RV-TS-21 | Minor | Closed | `shared/lib/i18n`, `src/test`, and routes listed (task-specs:70, :72, :73) |
| RV-TS-22 | Minor | Closed | Digit folding and lower-casing (ADR-009:15, test-cases:102 TC-055) |
| RV-TS-23 | Note | Closed | `MAXVALUE 999999` (data-model:85, task-specs:49) |
| RV-TS-24 | Note | Closed | Role-matrix extension rule (task-specs:16, :94) |
| RV-TS-25 | Minor | Closed | E2E compose with a tile stub (task-specs:74) |

## GIS check of ADR-008 v3.1 §Extraction / §Source check and TC-085 (review-03 GIS-06/07 style)
This is a desk check. I could not fetch the OSM relation or the geoBoundaries files because overpass-api.de is blocked by this session's network policy. The distances below come from known coastline positions, not from the pinned files.

| Question | Finding |
|---|---|
| GIS-06: rule on the server, `ST_Covers`, no tolerance | ✅ ADR-008:24, task-specs:140 ("no tolerance"), :141. The browser shows only the server's answer (ADR-008:33). |
| Is a tolerance or a water exclusion reintroduced? (A-02 revised) | **No.** The 1 km and 12–60 km figures are **check bounds** for comparing two sources. They are not acceptance margins. The acceptance rule stays `ST_Covers` on the relation as published. Grep finds land-only, 500 m and water-exclusion wording only in history rows (ADR-008:24, :56; TIME-LOG:39-40; approvals.md:34; open-findings:7). |
| (b) Open sea, Jeddah 21.4858, 39.1925 | The point is about 2–3 km inland (the coast is near 39.16° E at that latitude). The territorial-sea limit is 12 NM (22.2 km) from the baseline, and Saudi straight baselines run to reefs a few km offshore. That gives an expected nearest sea boundary of about **25–45 km**, inside 12–60 km. A land-only polygon would give 0–3 km, so the rule tells the two apart. **Achievable.** |
| (b) Farasan 16.7031, 42.1167 | The archipelago is enclosed by baselines, so the sea limit lies 12 NM beyond the outer islands (west and south-west). The Saudi–Yemen maritime line (2000 treaty) runs west from about 16.4° N, roughly 30–35 km south. Expected nearest sea boundary: about **30–50 km**. **Achievable**, but closer to the 60 km ceiling than Jeddah. The dry run in RV-TS-28 would confirm it. |
| 21.4858, 39.0500 inside | About 11 km off the Jeddah coast, well within 12 NM → inside. ✅ The "about 10 km" in ADR-008:30 is close enough. |
| (c) Narrow waters: Haql 29.29, 34.94 inside; Nuweiba 28.97, 34.65 outside; Manama outside | Haql is on the Saudi shore, and even a point just offshore lies inside the Saudi half of the gulf, which is about 20 km wide. Nuweiba is on the Sinai shore, about 15 km west of the median line. Manama is Bahraini land. All three are **achievable**, and no fixed distance is required in narrow waters (Aqaba is now handled correctly). |
| (c) "covers no part of a neighbour's geoBoundaries land" | **Predictable false-fail risks** (RV-TS-28). (1) **Tiran and Sanafir** have been Saudi since the 2016/2017 agreement; if the gbOpen EGY file still draws them as Egyptian, (c) fails on about 80 km² of island far from any land border. (2) **Bahrain**: the Saudi–Bahrain line runs only a few km off Bahrain's west coast (Umm an-Nasan, the causeway). A generalised gbOpen BHR coastline could cross it. Bahrain has no land border with Saudi Arabia, so the 1 km allowance never applies there. |
| (a) Land borders within 1 km | This is plausible for Jordan, Iraq and Kuwait. The desert lines with **Yemen (2000 treaty), Oman and the UAE** differ by kilometres between common datasets. That is a fail risk on the critical path (T-02 → T-08). |
| One decider named | ✅ The AI Lead decides whether the extraction or the check is wrong. The BO decides only if a different source or a change to A-02 is needed, and T-08 waits for him (ADR-008:33). TC-085 points to this (test-cases:106), and task-specs:59 agrees. |
| Extraction | ✅ Pinned (ADR-008:26). One gap: how to classify the faces that `polygonize` returns is not stated (RV-TS-27). |

## New findings
| ID | Task | Check | Severity | Evidence (file:line) | Fix |
|---|---|---|---|---|---|
| RV-TS-26 | all | TS-05 (tooling) | Minor | `check-task-specs.py` takes dependencies from the plan only (script:33-39). A spec "Depends on" that drifts from the plan passes (planted error 3). The review-08 skill (step 1) tells reviewers not to re-check by hand what the script checks. | Compare each spec's `**Depends on.**` T-ids with the plan's column, and fail on any difference. |
| RV-TS-27 | T-02 | TS-01 (GIS-07) | Minor | ADR-008:26 and task-specs:51 say "`polygonize` over all outer/inner member ways". `polygonize` returns a face for every closed ring, inner rings included, and the spec does not say which faces to keep. | State it: build rings from `outer` and `inner` separately; result = union(outer faces) − union(inner faces). Or name a standard multipolygon assembler, such as osmium `export` with the "complete" relation option, without land clipping. |
| RV-TS-28 | T-02 | TS-01, TS-03 (GIS-07) | Minor, **fix before T-02** | ADR-008:29, :31. Predictable false fails: Tiran/Sanafir in gbOpen EGY; Bahrain's coastline generalised against a line only a few km offshore; the Yemen/Oman/UAE desert lines under (a). Each one stops T-02 on the critical path, and Tiran could be read as an "extent" (A-02) question for the BO. | Before T-02 starts, the AI Lead downloads the gbOpen files and runs (a)–(c) as a dry run. In ADR-008, state how known treaty changes are handled (Tiran/Sanafir are Saudi under the 2016 agreement: a recorded source difference, not a fail). For BHR/QAT, measure (c) against gbOpen land shrunk by its stated accuracy, or against OSM coastline ways. |
| RV-TS-29 | T-03, T-17 | TS-02 | Minor | task-specs:65 ("matching the approved prototype"), :73 ("visual baseline … of the approved prototype screens"); TC-081 (test-cases:142) and plan:131 say the same. G2 is **not** approved (approvals.md:49). | Write "prototype v1.4.4 (G2 approval requested; the baseline is the version the BO approves)". If the BO asks for changes at G2, the T-03 baseline follows them. |
| RV-TS-30 | T-03, T-07, T-08 | TS-02 | Minor | ui-spec:74: the `PHOTO_DIMENSIONS` text gives only "8,000 px per side", but the code also covers > 40 MP (api-contract:44, ADR-010:15), so a 7,000 × 7,000 photo would get a wrong reason. The Arabic writes "٨٠٠٠" without the separator used at ui-spec:63 ("١٬٠٠٠"). ui-spec:80: the "Username format" text leaves out 3–50 characters (A-06, SRS:152), yet a 2-letter username returns the same code. ui-spec:86 says "review-04 scope" for the Arabic check, which is review-05 (Arabic UX). | Add "or 40 megapixels" and "٨٬٠٠٠". Add "3–50 characters" to the username text. Change the reference to review-05. |
| RV-TS-31 | — | TS-07 | Note | Small drifts. TC-074 still says "(ADR-003 v4.0)" in its text (test-cases:135). data-model:58 cites "ADR-007 v2.1" for the v2.2 store. ADR-006:40 still lists `img-src 'self' https://tile.openstreetmap.org` beside the new :43, and ADR-006 has no version bump. T-01 repeats the CSP string (task-specs:32). | Align the version references. In T-01, point to ADR-006:43 instead of repeating the CSP. |

**Counts (new):** Blocker 0 · Major 0 · Minor 5 · Note 1. **Old:** 25 of 25 closed.

## Per-task result
T-01 sufficient (Note RV-TS-31) · **T-02 sufficient once RV-TS-27/28 are fixed (before T-02 starts)** · T-03 sufficient (RV-TS-29, 30) · T-04 sufficient · T-05 sufficient · T-06 sufficient · T-07 sufficient (RV-TS-30) · T-08 sufficient (RV-TS-30) · T-09 sufficient · T-10 sufficient · T-11 sufficient · T-12 sufficient · T-13 sufficient · T-14 sufficient · T-15 sufficient · T-16 sufficient · T-17 sufficient (RV-TS-29) · T-18 sufficient.

No spec takes a business decision (TS-08 ✅). No BO question arises.

## Log
The AI Lead adds a row to `docs/reviews/review-log.md`: "2026-12-14 · review-08 re-review · task-specs v1.1 @ `24dff1c` · PASS · 0/0/5/1". The reviewer cannot see token counts; take them from the agent run summary.
