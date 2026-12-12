# Feature Catalogue (v1.0.1)
| Version | Date | Status |
|---|---|---|
| 1.0 | 2026-12-11 | Approved at G1 (D-06) |
| 1.0.1 | 2026-12-12 | **Pending BO acceptance** — editorial: FEAT-00 added as the home of cross-cutting work (no scope change, D-23) |

Features group requirements into deliverable units. Each feature becomes a GitHub issue, is designed in Phase 02, broken into tasks in Phase 03, verified by test cases in Phase 05 and listed in the release that ships it.

| FEAT | Feature | FRs | User stories | Priority | Why it exists |
|---|---|---|---|---|---|
| FEAT-00 | Platform foundation & non-functional quality | — (NFR-01…NFR-12) | — | M | Gives every cross-cutting task (solution set-up, CI, security hardening, backup, performance, accessibility, release) a parent so it traces to requirements. Adds no new function. |
| FEAT-01 | Authentication & sessions | FR-01, FR-02, FR-03, FR-08 | US-01, US-02 | M | BR-06: each user has their own account and permissions are enforced (Q44, Q46, C-04) |
| FEAT-02 | User management | FR-04 – FR-07 | US-03 | M | BR-06: admins manage accounts without self sign-up (Q44, Q45, Q47, C-03) |
| FEAT-03 | Asset registration & editing | FR-09 – FR-13, FR-16, FR-20 | US-04, US-06, US-09 | M | BR-01, BR-03: core inventory and condition tracking |
| FEAT-04 | Asset archiving (soft delete) | FR-14 | US-07 | M | BR-01: remove wrong records while keeping numbers unique (Q2, Q8) |
| FEAT-05 | Asset details | FR-15 | US-08 | M | BR-01: see the full record and photo |
| FEAT-06 | Category management | FR-17 – FR-19 | US-10 | M | BR-01: consistent classification (Q10–Q13) |
| FEAT-07 | Map location picker & KSA validation | FR-21, FR-22 | US-04 | M | BR-02: accurate locations inside Saudi Arabia (Q21, C-08) |
| FEAT-08 | Proximity (duplicate) warning | FR-26 | US-05 | M | BR-04: avoid registering the same asset twice (Q28–Q31, C-01) |
| FEAT-09 | Interactive map view | FR-23 – FR-25 | US-11, US-12 | M | BR-02, BR-03: see all assets and their status spatially |
| FEAT-10 | Search & filter (list + map) | FR-27 – FR-30 | US-13 | M | BR-02: find assets fast, Arabic-aware (Q38–Q42) |
| FEAT-11 | Dashboard | FR-31 | US-14 | M | BR-05: simple overview for all users (Q32–Q37) |
| FEAT-12 | Bilingual UI (AR/EN, RTL/LTR) | FR-32, FR-33 | US-15 | M | BRD general requirement (Q59–Q62) |

NFRs apply across features and are verified by dedicated test cases (performance, security, responsiveness, browsers).

## Coverage check
All 33 FRs are mapped to exactly one feature (FEAT-01…12); all 15 user stories are mapped; all 12 NFRs are carried by FEAT-00 (and verified by dedicated TCs). ✔
