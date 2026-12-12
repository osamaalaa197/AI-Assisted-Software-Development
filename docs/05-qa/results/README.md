# Test results
One CSV per release (`v0.1.csv` … `v1.0.csv`) with columns `tc,result,date,commit,by,evidence,notes`; `result` ∈ **Pass, Fail, Blocked, NotRun**.
- **Automated** rows come from CI: `python3 scripts/trace/test-report.py --release v0.1 --junit <JUnit XML files>` (each automated test's name contains its TC id, e.g. `TC038_...`).
- **Manual** rows (TCs marked `M`) are added by the tester with the date, the build/commit tested and an evidence file in `evidence/` (screenshot, short video, log).
- The same command prints coverage, execution and pass rate per feature and lists features not ready for acceptance; `--gate` makes it fail for G5. Rules: [LIFECYCLE.md](../../00-methodology/LIFECYCLE.md).
