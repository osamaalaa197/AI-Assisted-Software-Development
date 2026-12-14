# Screen ↔ Feature ↔ Requirement Matrix
| Version | Date | Status |
|---|---|---|
| 1.0.1 | 2026-12-12 | 1.0 recorded at G2 (D-16, not relied on — D-37; G2 approval requested). **1.0.1 pending acceptance** — adds FR-03 to SCR-01 (editorial, D-23) |

| SCR | Screen | Roles | FEAT | FRs | Stories |
|---|---|---|---|---|---|
| SCR-01 | Sign in | All | FEAT-01, FEAT-12 | FR-01, FR-03, FR-32 | US-01, US-15 |
| SCR-02 | Dashboard | All | FEAT-11 | FR-31, FR-33 | US-14 |
| SCR-03 | Assets — Map view (+ popup, legend, filters) | All | FEAT-09, FEAT-10 | FR-23–FR-25, FR-27–FR-29 | US-11–US-13 |
| SCR-04 | Assets — List view (+ filters, pagination) | All | FEAT-10 | FR-27–FR-30, FR-33 | US-13 |
| SCR-05 | Asset details | All (actions: Admin) | FEAT-05 | FR-15, FR-33 | US-08 |
| SCR-06 | Asset form (add / edit) with map picker | Admin | FEAT-03, FEAT-07 | FR-09–FR-13, FR-16, FR-20–FR-22 | US-04, US-06, US-09 |
| SCR-07 | Delete confirmation dialog | Admin | FEAT-04 | FR-14 | US-07 |
| SCR-08 | Proximity warning panel (inside SCR-06) | Admin | FEAT-08 | FR-26 | US-05 |
| SCR-09 | Categories | Admin | FEAT-06 | FR-17–FR-19 | US-10 |
| SCR-10 | Users | Admin | FEAT-02 | FR-04–FR-07 | US-03 |
| SCR-11 | User form / set password dialog | Admin | FEAT-02 | FR-04, FR-06, FR-07 | US-03 |
| (global) | Header: nav, language toggle, sign out; 403/404 pages | All | FEAT-01, FEAT-12 | FR-02, FR-08, FR-32 | US-02, US-15 |

## Coverage check
- FEAT-01 … FEAT-12: all have ≥ 1 screen ✔
- FR-01 … FR-33: all appear ✔ (FR-03 initial admin and FR-08 next-request enforcement are server behaviours, surfaced via SCR-01 and the global 403 handling)

## Proposals (not in approved scope)
| CR | Screens | Note |
|---|---|---|
| CR-01 Light/dark mode | Global header, SCR-01 | See change-requests.md |
| CR-02 Dashboard explorer & insights | SCR-02 (drill-down to SCR-03/04 with region / no-photo chips) | See change-requests.md |
| CR-03 Map view modes | SCR-03, SCR-05, SCR-06 | Imagery licence needs a Phase 03 ADR + BO approval (Q71) |
| CR-04 Advanced dashboard analysis | SCR-02 → SCR-03 (map focus on hot-spot / duplicate pair) | See change-requests.md |
| CR-05 Map information layers | SCR-03 | See change-requests.md |
