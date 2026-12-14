# Independent Reviews — shared standard
Used by the eight reviewer skills in `.claude/skills/review-0N-*`. A review **checks and reports; it never fixes and never approves a gate**. Gates are approved only by the approver named in `docs/decisions/approvals.md` (the BO, or the AI Lead only where the BO delegated **in writing** — at present no delegation, D-37).

## Independence rules (all reviewers)
1. Run in a **fresh context** (a new session or a sub-agent) that reads the repository files only — not the chat in which the work was produced. The author does not review its own work in the same context.
2. Judge against **written criteria** (SRS, BO answers, ADRs, test cases, the skill checklist), never against "looks fine".
3. Every finding cites **evidence**: file + line/section, command output, or screenshot path.
4. Numbers stated in documents (counts, totals, estimates, coverage) are **recomputed**, not trusted.

## Finding severity
| Severity | Meaning | Effect on verdict |
|---|---|---|
| **Blocker** | Violates an approved requirement, BO decision, security rule, or the gate's exit criteria; or evidence is missing for a claim | Verdict = FAIL |
| **Major** | Real defect or gap with a workaround; must be fixed before the next gate | ≥ 1 → PASS WITH CONDITIONS (or FAIL if the skill says so) |
| **Minor** | Quality issue, inconsistency, unclear wording | Listed; does not change verdict |
| **Note** | Observation or suggestion (possible future CR) | Listed |

## Verdicts
| Verdict | When |
|---|---|
| **PASS** | No Blocker, no Major |
| **PASS WITH CONDITIONS** | No Blocker; each Major has an owner and a due point (task, bug or "before G-n") |
| **FAIL** | ≥ 1 Blocker, or the skill's own fail rule triggered |

## Report location and name
`docs/reviews/<phase>/<NN>-<skill>-<YYYY-MM-DD>.md` — e.g. `docs/reviews/phase-03/02-traceability-2026-12-12.md`. A re-review after fixes is a new file; old reports are never edited.

## Report template
```markdown
# <Skill name> — <Phase> review
Date · Reviewer context (fresh session / sub-agent) · Commit reviewed: <hash>
Scope: <files / features / gate>

## Verdict: PASS | PASS WITH CONDITIONS | FAIL
<one-paragraph summary>

## Checklist results
| ID | Check | Result (✅ / ❌ / N/A) | Evidence |

## Findings
| ID | Severity | Finding | Evidence | Required action | Owner / due |
(IDs: RV-<skill code>-nn, e.g. RV-TR-03)

## Recomputed figures
<counts / totals that were re-derived and compared with the documents>

## Follow-ups created
<T-nn / BUG-nn / D-nn / Q-nn created from findings>
```

## What happens to findings
- Blocker / Major in a document → fix in the current phase; **re-review in a fresh context, scoped to the findings, saved as a new report** (QR-07). The author's statement does not close a finding.
- Blocker / Major in software → `BUG-nn` issue linked to FEAT and TC (Phase 04–06).
- Needs a business decision → question to the BO (`bo-queries.md`).
- Suggestion beyond scope → candidate CR (`change-requests.md`).
The Gate Reviewer (review-01) checks that every Blocker/Major from the other reviews of that phase is closed **by a re-review** or conditioned before recommending a gate.

## Logging cost
After each run add a row to [review-log.md](review-log.md) (tokens and minutes from the agent run summary).
