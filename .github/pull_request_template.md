Closes #<task issue> · **Task:** T-nn · **Feature:** FEAT-nn

## What changed (by feature folder)

## Test cases now passing
- TC-…

## Checklist
- [ ] Built from the task's section in task-specs.md; any question the spec did not answer was asked in the issue and added to the spec
- [ ] CI green (unit, integration on PostGIS, architecture test, E2E for the slice, `traceability` job)
- [ ] Screens built only from `shared/ui` + tokens; visual check (TC-081) has no unaccepted difference
- [ ] AI Lead review always; independent reviews only at the points of the WORKFLOW risk-based set (security after S4, GIS after S5, Arabic UX on v0.4, G6) — not per PR
- [ ] Task log row in TIME-LOG.md (§Build), every column: Started (first commit), Merged, AI Lead min, PR review min, Agent min, CI min, send-backs, send-back review min, hand-fix min, defects after merge, tests added, tokens, cost
- [ ] Traceability matrix updated
