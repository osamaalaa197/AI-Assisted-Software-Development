# Work Item Lifecycle — features, tasks, tests, bugs
| Version | Date | Status |
|---|---|---|
| 1.0 | 2026-12-12 | Superseded by 1.1 (D-30) |
| 1.1 | 2026-12-13 | Proposed with G3 — one completion rule for task, feature, QA and release; priority never excuses a failing required test; bug closure needs the original re-test and the affected regression (BO feedback 3 §4, D-34) |

Project-independent rules; GeoAssets specifics are only the IDs used in examples. **Where each fact lives** (one source of truth per fact, everything else is generated from it):
| Fact | Source of truth | Copies (generated, never edited by hand) |
|---|---|---|
| Scope: what a feature/task/test **is** | Documents in `docs/` (SRS, features, plan, test cases) | GitHub issue bodies (`gen-backlog.py`) |
| **Status** of a task / feature / bug | **GitHub** issue state + Project board "Stage" field (created by `scripts/github/run-cycle.sh`) | Traceability matrix status column (`gen-matrix.py` from `issue-map.tsv` + GitHub) |
| Test **results** | `docs/05-qa/results/<release>.csv` (CI-generated + manual rows) | Test report (`test-report.py`) and matrix "Result" column |
| Actual time | `TIME-LOG.md` §Build (per task: AI Lead minutes, agent minutes, send-backs, hand-fix minutes, tokens) | Plan-vs-actual table per slice (`build-time.py`) |

## 1. Statuses
| Item | Statuses (GitHub Project field "Stage") | Who moves it | Rule |
|---|---|---|---|
| **Task** `T-nn` | Backlog → **Design** → In progress → In review → **Done**; or **Blocked** (with a "blocked by #n" comment) | AI Lead | Design = the task's section in task-specs.md (written before G3) is read and any open question answered; In review = PR open; Done = PR merged **and** DoD met |
| **Feature** `FEAT-nn` | Not started → In progress → **Ready for acceptance** → **Accepted**; or **Reopened** | AI Lead; *Accepted* by the approver of the release (BO, or AI Lead where delegated) | Computed rule below; a feature is never "Accepted" by the author alone |
| **Bug** `BUG-nn` | New → Confirmed → In progress → Fixed (PR merged) → **Verified** (original problem re-tested and affected regression passed) → Closed; or Rejected (with reason) | AI Lead; Verified by whoever re-runs the TCs | §2: original re-test **and** affected regression must pass on the same build |

## 2. One completion rule (applies to task, feature, QA and release)
A **required test** is any TC linked to a requirement or acceptance criterion that is not an optional enhancement (OE). Its **priority (H/M) only orders the work; it never makes a failure acceptable.**

| Result of a required TC | Counts as passed? |
|---|---|
| Pass (automated in CI, or manual with date, tester, commit and evidence) | **Yes** |
| Fail | No |
| Not run, or Blocked | **No** — not run is not passed |

| Level | Complete when |
|---|---|
| **Task** | Every required TC listed for it passes (table above) + the rest of the Task DoD below |
| **Feature** | Every task Done + every required TC of the feature passes on the release build + no open bug of severity Critical or Major on it |
| **QA (G5)** | Coverage 100 % + execution 100 % + **pass 100 % of required TCs** + no open Critical/Major bug |
| **Release** | Every feature in it Accepted + QA rule above on the tagged build + run guide checked |
| **Bug** | Closed only when **(1)** the TC that reproduces the original problem passes and **(2)** the regression TCs of the affected feature(s) pass, on the same build (recorded in the results file) |

## 2a. Definition of Done (details)
**Task Done** when all hold: task spec (task-specs.md, written before G3) followed, questions answered in the issue · code merged through a PR · every TC listed for the task **passes in CI** (or, for a manual TC, has a recorded Pass with evidence) · architecture test and lint pass · review done as the risk rule requires (plan §8) · task log row written (TIME-LOG §Build) · matrix regenerated.

**Feature Ready for acceptance** when all hold: every task of the feature is Done · every **required** TC of the feature has result **Pass** on the release build in the results file (checked by `test-report.py`; optional `OE` tests do not count) · no open **Critical/Major** bug linked to the feature (checked by hand in GitHub) · visual conformance (TC-081) has no unaccepted difference on its screens.

**Feature Accepted** when the approver has reviewed it on the release build and said so in the feature issue (comment = evidence).

## 3. Situations the BO asked about
| Situation | What happens |
|---|---|
| All tasks are Done but one required TC **fails** | The feature stays **In progress** (it cannot reach "Ready for acceptance"; `test-report.py` lists it as failing). A bug `BUG-nn` is opened against the feature with the TC id; the fix is a task or a PR on the bug; after the fix the TC is re-run and recorded. |
| A required TC is **blocked** (cannot run, e.g. environment) or **not run** | Same as a failure for the feature status: "not proven" is not "done". The blocker is logged on the TC row with a reason and an issue. |
| A bug is found in a feature that was already **Accepted** | Open `BUG-nn` (template links FEAT, the task that introduced it if known, and the TC that should have caught it); move the feature to **Reopened**; fix; add or strengthen the regression TC; re-run the feature's TCs + the full E2E suite (regression); feature returns to Ready for acceptance → Accepted. The reopen and re-accept stay visible in the issue history. |
| A requirement changes after a feature was implemented | Change procedure in TRACEABILITY.md: CR → `impact.py` → approval → affected TCs updated first (test-first) → tasks → re-run → feature re-accepted. |
| A test can only be run by hand (camera, real phone, screen reader, backup restore) | Manual TCs are marked `M` in test-cases.md. They are executed from the written steps and recorded as rows in the results file with **date, tester, build/commit and evidence file** (screenshot/video/log under `docs/05-qa/results/evidence/`). They count in DoD exactly like automated ones. |
| Two sources disagree (GitHub says Done, matrix says not) | The CI job `traceability` fails on every PR if the generated matrix or backlog is stale or `check-coverage.py` fails; status always comes from GitHub, so the matrix is regenerated, never edited. |

## 4. Test measures (they answer different questions)
| Measure | Question | Formula | Where |
|---|---|---|---|
| **Coverage** | Is every requirement tested *on paper*? | items with ≥ 1 required TC ÷ items (AC, FR, R, NFR) | `check-coverage.py` (today 100 %) |
| **Execution** | Have the tests actually been run on this build? | TCs with a result (Pass/Fail/Blocked) ÷ required TCs | `test-report.py` |
| **Pass rate** | Of those run, how many passed? | Pass ÷ executed | `test-report.py` |
A release can have 100 % coverage and still be unproven if execution is below 100 %. **G5 requires coverage 100 %, execution 100 % and pass 100 % of required TCs, whatever their priority, with no open Critical/Major bug (§2).**

## 5. Recording results
`docs/05-qa/results/<release>.csv` with columns `tc,result,date,commit,by,evidence,notes` (`result` ∈ Pass, Fail, Blocked, NotRun). Automated rows are produced from CI test reports: every automated test is named with its TC id (e.g. `TC038_Boundary_rejects_point_in_Red_Sea`), and `test-report.py --junit <files>` turns JUnit XML into rows. Manual rows are added by the tester. The report prints coverage/execution/pass rate per feature and the list of features that are **not** ready.

## 6. Keeping GitHub, documents and matrix consistent
1. Scope changes only in documents → `gen-backlog.py` → issue bodies updated by `create-backlog.sh` (idempotent).
2. Status changes only on GitHub.
3. The matrix is generated from documents + `issue-map.tsv` + results.
4. CI `traceability` job on every PR: `check-coverage.py`, then regenerate plan coverage, backlog and matrix and fail if `git diff` is not empty ("you changed a document but did not regenerate").

## 7. Progress against the plan
Implementation plan §7 (measuring the estimate after approval) and §7a: Project board for status; after each slice a plan-vs-actual table (`build-time.py` from `TIME-LOG.md` §Build) and a forecast to v1.0; variance > 20 % or a critical-path task blocked > 1 day is reported to the BO.
