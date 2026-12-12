---
name: review-06-release
description: Use in QA and release (before G5 and G6, and before any vN.N tag) to verify the application runs from scratch on a clean machine with documented configuration, database, backup, release notes and evidence.
---
# Review 06 — Release Readiness Reviewer

> **Before you start:** read `docs/00-methodology/PROJECT-PROFILE.md` (project specifics, approvers, risk areas) and `docs/00-methodology/QUALITY-RULES.md` (rules learned; apply those marked for this skill).
**Priority:** High · **Runs in:** Phase 05 (before G5), Phase 06 (before G6), and before each release tag v0.n · **Standard:** `docs/reviews/README.md`

## Purpose
Prevent delivering an application that only works on the developer's machine. The reviewer follows the documentation literally on a clean environment.

## Inputs
`README.md` and run guide (`docs/06-release/`), `docker-compose.yml`, `Dockerfile`, `.env.example`, migrations, seed and backup/restore scripts, `RELEASE-NOTES.md`, test reports and performance results (`docs/05-qa/`), traceability matrix, GitHub Release and tag, known-issues list.

## Procedure
1. Start from a **clean environment**: fresh clone, no cached images/volumes, no local secrets (`docker compose down -v`, `docker system prune` in a throwaway environment or a second machine).
2. Follow the run guide word for word; time it; record every deviation.
3. Sign in with the documented first-admin procedure; run the smoke scenarios (register asset, search, map, dashboard) in Arabic and English.
4. Run backup → wipe → restore; compare data and photos.
5. Check release notes and evidence against the traceability matrix.

## Checklist
| ID | Check |
|---|---|
| RR-01 | Fresh clone → running app with the documented commands (≤ 3, NFR-11) and no undocumented step |
| RR-02 | Prerequisites and versions stated (Docker, ports, disk, RAM); images and packages pinned |
| RR-03 | Configuration documented; `.env.example` complete; app fails fast with a clear message if a required setting is missing |
| RR-04 | Database created by migrations automatically; first admin provisioned once (FR-03); categories seeded (FR-19); demo data optional and off by default |
| RR-05 | Health endpoint and logs show a healthy start; restart keeps data (volumes) |
| RR-06 | Backup and restore scripts work end to end, including photos (NFR-09, TC-069) |
| RR-07 | Smoke scenarios pass on the clean install in AR and EN, desktop and mobile width |
| RR-08 | Test evidence attached: all TC results, coverage of Must FRs = 100 %, performance results with conditions (NFR-04) |
| RR-09 | No open Critical/Major bugs (G5); known issues listed with workaround |
| RR-10 | Release notes list version, date, FEATs shipped, closed BUGs, CR status, known issues, upgrade/run notes |
| RR-11 | Git tag and GitHub Release match the notes; the tagged commit is the one tested |
| RR-12 | Hand-over documents complete: run guide, admin guide (users, categories), backup guide, final report with time and challenges (assignment §5) |
| RR-13 | No secrets, personal data or demo passwords in the repository or release artefacts |

## Pass / Fail criteria
- **FAIL** if RR-01, RR-04, RR-06, RR-07, RR-09 or RR-13 fails — the release cannot be delivered.
- **PASS WITH CONDITIONS** if only documentation items (RR-02, RR-03, RR-10, RR-12) or evidence formatting have Major findings with an owner before G6.
- **PASS** otherwise.

## Output
`docs/reviews/phase-0N/06-release-<date>.md` with the timed clean-install log, smoke results, backup/restore evidence and the release checklist.

## Not in scope
Production hosting (out of scope, Q52); feature correctness beyond smoke scenarios (covered by QA).
