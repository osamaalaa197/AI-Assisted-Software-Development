# GitHub backlog
`backlog/` holds one issue body per feature (FEAT-01…12) and task (T-01…34), generated from the approved plan v2.0, plus `index.tsv` (title, release milestone, slice, parent feature).

The AI session cannot write to GitHub (read-only connection, HTTP 403), so the backlog is created once from your machine:
```bash
winget install GitHub.cli        # once
gh auth login                    # once
bash scripts/github/create-backlog.sh     # in Git Bash, from the repo root (DRY_RUN=1 to preview)
python scripts/github/link-matrix.py      # switch the traceability matrix to direct issue links
git add scripts/github/issue-map.tsv docs/05-qa/traceability-matrix.md && git commit -m "chore(github): create backlog issues and link traceability matrix" && git push
```
Creates: 18 labels (feature, task, bug, severities, change-request, slice:S0…S10), 5 milestones (v0.1…v1.0), 12 feature issues and 34 task issues. Each task issue names its parent feature issue, its requirements, its test cases, and an empty **Technical design** section that must be filled before coding. Each feature issue's task list links its task issues. Re-running skips anything that already exists.
Templates for new issues and PRs: `.github/ISSUE_TEMPLATE/` and `.github/pull_request_template.md`.
