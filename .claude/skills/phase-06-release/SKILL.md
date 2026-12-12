---
name: phase-06-release
description: Use when packaging and delivering a release: run guide, release notes, tagged version and the final experience report (Phase 06).
---
# Phase 06 — Release & Delivery

> **Before you start:** read `docs/00-methodology/PROJECT-PROFILE.md` (project specifics, approvers, risk areas) and `docs/00-methodology/QUALITY-RULES.md` (rules learned; apply those marked for this skill).

## Steps
1. **Clean-machine check**: clone fresh, follow README only, app runs with seed data. Fix any step that fails.
2. **Run guide** (`docs/06-release/RUN-GUIDE.md`): prerequisites, install, configure, run, default accounts, troubleshooting.
3. **Release notes** (`RELEASE-NOTES.md`): version, features (by FR), known issues, out-of-scope items.
4. **Tag** `v1.0.0` and create a GitHub Release with the notes.
5. **Final report** (`FINAL-REPORT.md`): approach, how AI was used per phase, time per phase (from TIME-LOG), challenges, decisions, results, lessons learned.
6. **Deliverables index**: link every phase output, skill and workflow in the root README.

## Self-review checklist
- [ ] Fresh clone runs with ≤3 commands.
- [ ] All phase deliverables linked from README.
- [ ] Time log totals match the report.
- [ ] Known issues are honest and complete.

## Gate G6
BO runs the app from the guide and accepts.

## Independent reviews before the gate
Before presenting the gate, run the reviewer skills marked for this phase in `docs/00-methodology/WORKFLOW.md` (section "Independent reviews"), in a fresh context, and attach their reports from `docs/reviews/`. The gate is not presented while a required review is missing or has an open Blocker. `review-01-gate` runs last.
