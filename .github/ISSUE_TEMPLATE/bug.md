---
name: Bug (BUG-nn)
about: A failed test case or an observed defect
title: "BUG-nn: "
labels: bug
---
**Feature:** FEAT-nn (#issue) · **Introduced by (if known):** T-nn / PR # · **Found by:** TC-nnn / review / user · **Release:** v0.n
**Severity:** Critical (data loss, security, system unusable) | Major (a required function fails, no workaround) | Minor (workaround exists) | Trivial (cosmetic)
**Environment:** commit/tag, browser, language (AR/EN), device width

## Steps to reproduce
1.

## Expected (quote the AC / FR / rule)
## Actual
## Evidence (screenshot, log, response)

## Lifecycle (LIFECYCLE.md §1, §3)
- [ ] Confirmed (reproduced) — feature moved to **In progress** (or **Reopened** if it was Accepted)
- [ ] Fix PR: #
- [ ] Regression test: TC-nnn (new or strengthened) — name contains the TC id
- [ ] **Verified:** TC re-run and recorded as Pass in `docs/05-qa/results/<release>.csv`
- [ ] Regression: feature TCs + full E2E suite re-run
