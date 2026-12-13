---
name: Task (T-nn)
about: One implementation task built by the AI agent — design note first, then tests, then code (plan v5.0)
title: "T-nn: "
labels: task
---
**Part of:** FEAT-nn (#issue) · **Slice:** S? · **Release:** v0.? · **AI Lead time:** ? min
**Requirements:** FR-… / NFR-… · **Decisions:** ADR-… · **Screens:** SCR-…
**Test cases this task must make pass:** TC-…

## Technical design (fill in BEFORE coding — process step "Design")
- **Feature folder(s):** `Features/<Name>` (+ `Shared/` if a rule is shared) · `web/src/features/<name>` · prototype screen converted
- **API endpoint(s):** method, path, roles, request/response, error codes
- **Data:** tables/columns/indexes touched, migration needed?
- **Screen(s):** SCR-nn, states handled
- **Risks / open points:**

## Definition of Done
- [ ] Design section drafted by the agent and checked by the AI Lead before the first commit
- [ ] Listed TCs automated and **passing** in CI (failed or not run = not done, LIFECYCLE §2)
- [ ] Architecture test passes (TC-074, ADR-003 v4.0)
- [ ] AI Lead reviewed the PR and tried the feature once (independent reviews only per WORKFLOW risk-based set)
- [ ] Task log row written (AI Lead min, agent min, send-backs, hand-fix min, tokens)
- [ ] Traceability matrix row updated
