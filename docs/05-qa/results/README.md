# Test results
One CSV per release (`v0.1.csv` … `v1.0.csv`) with columns `tc,result,date,commit,by,evidence,notes`; `result` ∈ **Pass, Fail, Blocked, NotRun**.
- **Automated** rows come from CI: `python3 scripts/trace/test-report.py --release v0.1 --commit <sha> --junit <reports>`. The reports are the CI artifacts of that commit: JUnit XML from Vitest (`web-unit-results/unit.xml`) and Playwright (`playwright-report/test-results/junit.xml`), and `.trx` from `dotnet test` (`test-results/results.trx`). Each automated test's name contains its TC id, e.g. `TC038_...`.
- **TC parts** (task-specs shared rule): a TC passes only when its owning task (the one listing it in "Closes." without "(part …)") is merged, i.e. it has a TIME-LOG §Build row with a Merged time. Until then a passing part is recorded as `NotRun`, with a note naming the owner. A failing part still records `Fail`.
- The traceability matrix's Result column is generated from these files (`gen-matrix.py`).
- **Manual** rows (TCs marked `M`) are added by the tester with the date, the build/commit tested and an evidence file in `evidence/` (screenshot, short video, log).
- The same command prints coverage, execution and pass rate per feature and lists features not ready for acceptance; `--gate` makes it fail for G5. Rules: [LIFECYCLE.md](../../00-methodology/LIFECYCLE.md).
