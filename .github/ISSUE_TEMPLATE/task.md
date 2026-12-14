---
name: Task (T-nn)
about: One implementation task built by the AI agent from its task spec (task-specs.md) — tests first, then code (plan v6.0)
title: "T-nn: "
labels: task
---
**Part of:** FEAT-nn (#issue) · **Slice:** S? · **Release:** v0.? · **AI Lead time:** ? min
**Requirements:** FR-… / NFR-… · **Decisions:** ADR-… · **Screens:** SCR-…
**Test cases this task must make pass:** TC-…

## Technical spec
Link to the task's section in `docs/03-engineering/task-specs.md` (written and reviewed before G3; a new task gets its section first — template in `.claude/skills/phase-03-solution-design/task-spec-template.md`). Questions the spec does not answer go here; the answer is added to the spec.

## Definition of Done
- [ ] Task spec section exists and `check-task-specs.py` passes; open questions answered in the spec
- [ ] Listed TCs automated and **passing** in CI (failed or not run = not done, LIFECYCLE §2)
- [ ] Architecture test passes (TC-074, ADR-003 v4.0)
- [ ] AI Lead reviewed the PR and tried the feature once (independent reviews only per WORKFLOW risk-based set)
- [ ] Task log row written (AI Lead min, agent min, send-backs, hand-fix min, tokens)
- [ ] Traceability matrix row updated
