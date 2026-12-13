# Open review findings — where each one is closed
**2026-12-13 · D-34, updated D-36** (after the gate reviews of plan v5.0 and the security and GIS delta reviews). BO feedback 3 §6: close what affects planning readiness now; tie what can only be verified during implementation to a task and a test. Source reports: [review-log.md](review-log.md). Findings not listed here are closed by a re-review.

## A. Closed in the planning documents (D-34)
| Finding | What was wrong | Fixed in |
|---|---|---|
| RV-GIS-17, RV-GIS-21, RV-GIS-23 | 500 m sea band ambiguous; then the territorial sea accepted against A-02 | Land only, as approved A-02: OSM relation ∩ land polygons, no added tolerance (ADR-008 v2.1); coastal structures asked as a BO decision (G3-review §7) |
| RV-GIS-22 | `/nearby` described as refusing with `OUTSIDE_KSA`; "a land border"; stale default wording | ADR-008 v2.0, TC-038 (200 `insideKsa` on `/nearby`, 422 on POST/PUT), data-model `boundary_source` |
| RV-GIS-18 (rest), RV-GIS-19 (rest) | Wording residues after D-33 | ADR-008 v2.0, api-contract `/assets/nearby` |
| RV-AR-29 | ui-spec lagged behind the prototype for photo and map keyboard rules | ui-spec §4 "Map picker", "Photo field" |
| RV-AR-30 | TC-071 Medium/manual only; TC-057 not E2E | TC-071 now M, E · H; TC-057 I, E |
| RV-AI-12, RV-AI-13 | Pack wording on who proposed decisions; basis of the methodology share | G3-review.md v4.0 |
| RV-GT-22, RV-GT-26, RV-GT-30 | Stale headers, share basis, review-log rows | Headers bumped with D-34; WORKFLOW QR-12 basis; review-log rows |
| RV-AI-05, RV-GT-20 | Pack not on GitHub / CI not green | v3.1 pack pushed (`185f301`, CI run 49121290158 green). **Reopened for plan v5.0 (RV-GT-49): sending condition** — run `run-cycle.sh`, green CI on `main`, links in G3-review §6 |

## B. Verified only during implementation — tied to a task and a test
| Finding | Severity | Task | Test that proves it closed |
|---|---|---|---|
| RV-AR-28 focus lost after Tab out of a date filter and after "Remove photo" | Major | T-09 (form), T-12 (filters) | TC-071 (E2E keyboard cases), axe in E2E |
| RV-SEC-26 certificates (TLS + Data Protection) | Major → condition before G4 | T-01 | TC-067, TC-073; security review after S4 (WORKFLOW) |
| RV-AR-10 residue: fields 40–42 px, dashboard rows 43 px at 390 px | Minor | T-03 (shared field component), T-14 | TC-071 (targets ≥ 44 px), TC-070 at 390 px |
| RV-AR-13 residue: photo error not announced | Minor | T-09 | TC-071 (error linked and announced) |
| RV-AR-14 residue: edit-screen title; EN dashboard separator | Minor | T-09, T-14 | TC-064, TC-071 |
| RV-AR-27 user row buttons without the user's name for screen readers | Minor | T-07 | TC-071 (accessible names), axe |
| RV-AR-31 horizontal overflow at 390 px (measured offline) | Minor | T-03, T-07, T-09 | TC-070 at 390 px; confirmed in the online Arabic UX review |
| RV-AR-21 Arabic UX review was offline (no real tiles, no web font) | Note | — | review-05 runs once on the v0.4 build online (WORKFLOW) |
| RV-AR-03 residue: SCR-06 describes tap only | Minor | T-09 | TC-071 (Enter places the marker) |
| RV-GT-28 RV-SEC-26 carried as a G4 condition | Note | T-01 | as RV-SEC-26 |

## C. Added with D-36 — closed in documents now, verified in the named task
| Finding | Severity | Fixed in (document) | Task | Test |
|---|---|---|---|---|
| RV-GIS-24, RV-GIS-29 | Major | Two-source check with a pass rule (ADR-008 v2.1) | T-02 | TC-085 |
| RV-GIS-25 | Minor | Fixed TC-038 points asserted against the pinned file before fixtures are frozen | T-02 | TC-038 |
| RV-GIS-26 | Minor | `boundary_source.source_version`, `extracted_at`; ER diagram | T-02 | TC-085 |
| RV-GIS-27 | Minor | Demo seeder moved into T-13 | T-13 | TC-084 |
| RV-GIS-28 | Minor | Mid-edge pairs on Saudi–Iraq and Saudi–Jordan borders | T-08 | TC-038 |
| RV-SEC-31 | Major | Failure counter on the normalised username + client IP (ADR-007 v2.0) | T-04 | TC-009 |
| RV-SEC-32 | Minor | Ticket stored in `user_sessions.ticket`; cookie carries the key only | T-04 | TC-005 |
| RV-SEC-33 | Minor | Identity settings listed (A-04, A-06, cookie, stamp validator) | T-04 | TC-001, TC-011 |
| RV-SEC-34 | Minor | `last_seen_at` updated per request; positive cases in TC-078 | T-04 | TC-078 |
| RV-SEC-35 | Minor | Client IP only from known proxies; counters in the database | T-04 | TC-009 |
| RV-GT-41, RV-GT-47 | Major | Task log + `build-time.py`; completion rule in WORKFLOW, TRACEABILITY and scripts | S0 onwards | first task log row; `test-report.py` on v0.1 |
| RV-GT-60, RV-AI-32 | Major | TC-072 kept in full: Chrome, Edge, Firefox automated; Safari on a real iPhone by hand | T-17 | TC-072 |
| RV-GT-49 | Major — **sending condition** | `run-cycle.sh` for plan v5.0 | before sending | links in G3-review §6 |

