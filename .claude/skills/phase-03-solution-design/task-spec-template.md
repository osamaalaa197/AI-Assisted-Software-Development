# Task-level technical spec — template (reusable)
One section per plan task in `docs/03-engineering/task-specs.md`. Point to sources; do not copy them. Fix here every engineering choice the sources leave open, so the AI agent never has to invent one. `scripts/trace/check-task-specs.py` enforces the bold fields.

```markdown
## T-nn — <title> (<slice>)
**Goal.** One sentence: the user-visible or platform outcome.
**Closes.** The TCs of the plan's "TC closed" column (same set and marks; ranges allowed). A TC whose surfaces are built by several tasks is written `TC-nnn (part: …)` in each earlier task and without the mark in exactly **one owning task that depends on all of them** — never close a TC in a task that runs before the screen or endpoint it checks (checked by `check-task-specs.py`).
**Read.** ADRs (with version), API contract sections, data-model tables, FR/NFR/BR/A-ids, prototype screen ids, ui-spec sections.
**Fixed decisions.** Bullets: every choice the sources leave open — names, paths, libraries, limits, order of operations, error codes, transaction boundaries, what is *not* done. Mark choices made here "(fixed here)".
**Parts.** 1. <part> — check: <TC or observable result>. 2. … (each part = one commit; ≤ ~30 min of agent work; ends with a check)
**Data.** (optional) Tables, migrations, seed.
**Errors / edge cases.** (optional) The cases that are easy to miss.
**Depends on.** T-ids · **Unblocks.** T-ids.
```

**Sufficiency test (ask for each task):** could a capable agent that has only the repository build this task and pass its TCs **without making a decision that changes behaviour, data, security, cost or the UI**? If not, add the missing decision here — or, if it is a business decision, ask the BO (`bo-queries.md`).
