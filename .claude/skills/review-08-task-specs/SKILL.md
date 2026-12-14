---
name: review-08-task-specs
description: Use before the engineering gate (G3), and when a task spec changes during the build, to check that each task-level technical spec is enough for an AI agent to implement the task correctly without inventing significant engineering decisions.
---
# Review 08 — Task-Level Technical Specification Reviewer

> **Before you start:** read `docs/00-methodology/PROJECT-PROFILE.md` and `docs/00-methodology/QUALITY-RULES.md`. Run in a **fresh context**; you did not write the specs.

**Priority:** High · **Runs in:** Phase 03 before G3 (once), and on any spec change during Phase 04 (scoped to the changed task) · **Standard:** `docs/reviews/README.md`

## Purpose
An agent that builds from a thin spec fills the gaps with its own choices. This review finds those gaps **before** the build: for each task, is every choice that changes behaviour, data, security, cost or the UI fixed by the spec or by a source it points to?

## Inputs
`docs/03-engineering/task-specs.md`, `implementation-plan.md` (§3 tasks, §0b), ADRs, `api-contract.md`, `data-model.md`, `docs/02-product-design/ui-spec.md` + prototype, SRS (FR/NFR/BR/A), `docs/05-qa/test-cases.md`, `.claude/skills/phase-03-solution-design/task-spec-template.md`.

## Procedure
1. Run `python3 scripts/trace/check-task-specs.py` (structure, TC sets vs plan, ids exist). Report its output; do not re-check by hand what it checks.
2. For each task, play the agent: list the decisions you would have to make to pass its TCs. For each one, find where it is fixed (spec line or source section). Anything not found is a finding.
3. Check that fixed decisions do not contradict their sources (ADR, API contract, data model, ui-spec, approved assumptions).
4. Check parts: each is small, ordered, and ends with a check that proves it.
5. Check dependencies: a task never needs something built in a later task; parallel candidates do not touch the same migration, `Shared/` code or contract without a rule (plan §0b).

## Checklist
| ID | Check | Severity if failed |
|---|---|---|
| TS-01 | A decision that changes behaviour, data, security, cost or UI is left to the agent | Major (Blocker if security or data loss) |
| TS-02 | A fixed decision contradicts an ADR, the API contract, the data model, ui-spec or an approved assumption | Major |
| TS-03 | The spec's "Closes" differs from the plan, or a TC cannot be passed with what the spec describes | Major |
| TS-04 | A part has no check, or a check does not prove the part | Minor |
| TS-05 | A dependency is missing or points forward | Major |
| TS-06 | Parallel tasks collide (same migration / shared code / contract) without a rule | Minor |
| TS-07 | The spec repeats a source instead of pointing to it, so they can drift | Minor |
| TS-08 | A business decision is taken in a spec instead of being asked (bo-queries) | Blocker |

## Pass / Fail criteria
- **FAIL:** any TS-08, or any TS-01 on security or data loss, or `check-task-specs.py` fails.
- **PASS WITH CONDITIONS:** Majors that the author can fix in the spec text without a new decision by the BO; each listed with its fix.
- **PASS:** no Blocker or Major.

## Output
`docs/reviews/phase-03/08-task-specs-<date>.md`: verdict (PASS / PASS WITH CONDITIONS / FAIL), table of findings (ID RV-TS-nn, task, check, severity, evidence file:line, fix), and a per-task line "sufficient / gaps". Log tokens and minutes in `docs/reviews/review-log.md`.
