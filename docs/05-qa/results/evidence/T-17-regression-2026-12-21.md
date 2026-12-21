# T-17 regression — results notes and TC-081 differences (2026-12-21)

For the AI Lead. Written for: the AI Lead, who decides each difference below (defect or accepted by the design approver). Nothing in this file accepts, waives or widens anything. Status of the baselines: **pending AI Lead approval** (not approved; the AI Lead has not approved them in writing).

## 1. Runs and versions

| Item | Value |
|---|---|
| PR | #110 (draft), branch `feat/t-17-regression`, issue #32 |
| Head reported on CI before this note | `88f6fa0`, CI run 50864453590 (`ci.yml`) |
| TC-016 WebKit ×10 | run 50861284481 (head `4316be3`), job "T-17 TC016 repeated 10 times on WebKit", job id 156983533348 |
| Prototype used for the baselines | `docs/02-product-design/prototype/index.html`, SHA-256 `fd8e1e338dd3c378ccaebcfdecc5aaa5e943cf8591481eecd7092421005e00ef` (committed LF bytes = working tree). Its changelog marks **v1.4.5** (D-41, 2026-12-16). TC-081 text still says "G2 prototype (v1.4.4)": **to correct by editorial change** |
| G2 status | **Not approved.** `approvals.md` §G2: "Approval requested" |
| Baseline commit | `b6c12f2`. Its message says "AI Lead-approved"; that is **wrong** and cannot be changed without a force-push (asked, not done). This note and the CI step text say "pending AI Lead approval" |

## 2. TC-081 differences — 40 of 48 tests fail, 8 pass

Built from the artifact `tc081-screens-differences` of run 50864453590 (`screens-compare.txt` and the `*-diff.png` files in `test-results-screens/`, non-retry folders). 57 failing regions in 40 tests. Each row names one cause; the region column is the Playwright locator. Sizes are expected (prototype) → received (app), in CSS px. Ratio = differing pixels / all pixels of the element.

**Global or local?** Not global. The 8 passing tests cover the same fonts, colours and table/list components: SCR-06 new 1366 (AR, EN), SCR-09 categories 1366 (AR, EN) and EN 390, SCR-10 users 1366 (AR, EN) and EN 390. Text rendering matches where a cause does not apply.

| Cause | Screens · languages · sizes | Tests | Region(s) and numbers | Diff image (in the artifact, folder `test-results-screens/<test folder>/`) | What differs | Classification |
|---|---|---|---|---|---|---|
| **A. Prototype frame bar** | SCR-01 sign-in · AR, EN · 1366 and 390 | 4 | `.login-wrap` 1366×743→768 (ratio 0.09); 390×819→844 (0.19) | `screens-scr01-signin-form-en-1366-diff.png` (and ar, 390) | The prototype's `.login-wrap` is `min-height: calc(100vh - 25px)` (prototype CSS line 234) to leave room for its own 25 px `.proto-bar`. The app has `100vh`. The whole form sits 25 px higher in the prototype. The prototype also shows a helper line "Prototype: any username except "wrong" signs in." (index.html line 783), which the app does not show. | **Prototype-only behaviour / capture frame**. Not an app defect. The fix belongs in the baseline capture (crop or height), decided by the AI Lead |
| **B. Dashboard refresh button** | SCR-02 dashboard · AR, EN · 1366 and 390 | 4 | `.page-head` 1366: 1326×32→40 (0.05); 390: 362×44→88 (0.08–0.09). `.panel.total` 437×329→318 (0.03); 390: 362×329→318. `.dash .panel:not(.total) h2` 832×24→37 (0.05); 390: 320×25→37 (0.12) | `screens-scr02-dashboard-head-en-1366-diff.png`, `…-total-…`, `…-bycat-…` | The app shows a labelled button "Refresh data" (`DashboardPage.tsx:41–43`, `t('refresh')`), as decided in T-14 Q3 ("A manual 'Refresh data' button"). The prototype shows an icon only. At 390 px the label wraps the head to two lines (88 px). The total panel is 11 px shorter and the "By category" heading 13 px taller in the app: **cause not yet checked** (no DOM available here) | **Prototype-only behaviour** for the button (the app follows T-14 Q3). The panel heights: **unexplained, needs a DOM check** |
| **C. Map and list toolbars (2 px) and AR head wrap at 390** | SCR-03 map and SCR-04 list · AR, EN · 1366 and 390 | 8 | `.page-head` and `.toolbar` at 1366: 1326×66→64 (ratio 0.05–0.08), 362×112→113 at 390. Map head AR 390: 362×50→94 (0.12) | `screens-scr03-map-toolbar-…`, `screens-scr04-list-toolbar-…`, `screens-scr03-map-head-ar-390-diff.png` | The app's toolbar is 2 px shorter (inputs `min-height: 40px`, `asset-list.css:9`); the map head in AR at 390 wraps to two lines (94 px) while the prototype keeps one line | **App spacing (2 px) — needs a decision** (accept or fix). The AR 390 wrap: **layout difference**, same family as cause I |
| **D. Asset details field list** | SCR-05 details · AR, EN · 1366 and 390 | 4 | `main section.panel` 1366: 624×336→655×236 (0.36–0.37); 390: 362×534→237 (0.49) | `screens-scr05-details-fields-en-1366-diff.png`, `…-en-390-diff.png` | The prototype `.dl` has a 150 px label column, 12 px row padding and a divider under each row (prototype CSS line 215–218). The app has `max-content` labels, 10 px gaps and no dividers (`details.css:7–9`). Six rows: 336 px tall in the prototype, 236 in the app. Values are masked, so only layout shows | **App vs prototype design difference** (spacing and dividers). Decide: match the prototype or accept |
| **E1. Prototype wider than 390 px** | SCR-06 new (AR, EN) and edit (AR, EN) · 390 | 4 | new: 388→362 (AR, 0.34), 432→362 (EN, 0.10); edit: 462→362 (AR, 0.08), 506→362 (EN, 0.12) | `screens-scr06-form-new-fields-en-390-diff.png`, `screens-scr06-form-edit-fields-en-390-diff.png` | The prototype's form panel is 432–506 px wide in a 390 px viewport, so the prototype overflows; the app reflows to 362 px. **Evidence (baseline images):** the expected element widths are larger than the viewport. Note: the baseline for new AR 390 also shows the head at 388 px | **Prototype-only behaviour (overflow in the prototype)**. The app is within 390 px. The 390 baseline is not a valid target as captured |
| **E2. Edit form 71 px shorter at 1366** | SCR-06 edit · AR, EN · 1366 | 2 | `main form section.panel` 624×745→674 (size only; no pixel count) | `screens-scr06-form-edit-fields-en-1366-expected.png` / `-actual.png` | The app's edit form is 71 px shorter. The new form at 1366 matches. The difference is specific to the edit page (existing-asset block such as the photo or the remove-photo button). **Cause not yet checked** | **Needs a DOM check and a decision** |
| **F. Proximity panel** | SCR-08 proximity (edit form) · AR, EN · 1366 and 390 | 4 | `.note.warn` 1366: 645×103→100 (0.15–0.22); 390: AR 420→320 (0.40), EN 464→320 (0.41) | `screens-scr08-proximity-panel-en-390-diff.png` | (1) **App defect:** the heading reads "1 assets of the same category within 10 m". The app uses `errors.proxCount` (en.json line 88) for every count with no `_one` key, and T-02 Q4 says the plural form is an i18next plural key. The prototype reads "1 asset …". (2) **Missing element:** the app does not show the prototype's paragraph "Make sure it is not the same asset. You can save anyway, move the marker, or open the existing asset." (`proxNote`): it is not among the T-10 Q6 rows. (3) Icon: the prototype uses a warning triangle, the app a circle icon. (4) Width: the prototype's panel is 420–464 px in a 390 px viewport (prototype overflow, as in E1) | **App defect (1), missing element (2) — decision needed, icon (3) — design decision, width (4) — prototype-only** |
| **G. Delete dialog body** | SCR-07 delete · AR, EN · 1366 and 390 | 4 | `dialog[open]` 1366: 460×188→220 (AR, 0.18), →244 (EN, 0.25); 390: 352×192→248 (AR, 0.25), 216→248 (EN, 0.17) | `screens-scr07-delete-dialog-dialog-en-1366-diff.png` | The prototype puts the asset number and name in one paragraph (`prototype index.html:1021`, `delBody`). The app puts the name on its own paragraph and the sentence "AST-… will be removed from lists, the map and the dashboard." in a second (accessibility snapshot in `error-context.md`) | **Content and layout difference** (app vs prototype). Decide which is the approved copy |
| **H. User dialog height** | SCR-11 user dialog · AR, EN · 1366 and 390 | 4 | 1366: 460×514→510 (size only); 390: 352×518→520 (AR 0.16, EN 0.06) | `screens-scr11-user-dialog-dialog-en-390-diff.png` | 2–4 px vertical difference. Same family as cause C (control height) — **not yet checked** | **Minor — needs a decision**; likely the same control-height cause as C |
| **I. AR head wrap at 390** | SCR-09 categories AR 390 (1 test), SCR-10 users AR 390 (1 test) | 2 | `.page-head` same width 352 (prototype 216 tall → app 248 tall); ratio 0.71 (categories) and 0.29 (users) | `screens-scr09-categories-head-ar-390-diff.png`, `screens-scr10-users-head-ar-390-diff.png` | In Arabic at 390 px the app puts the title on its own line above the add button (head 32 px taller). The prototype keeps title and button on one line. EN 390 passes for both screens | **Layout difference at 390 px, RTL only — app behaviour to decide** (it does not overflow the element). Connected to the overflow question in §4 |

**Count check:** A 4 + B 4 + C 8 + D 4 + E1 4 + E2 2 + F 4 + G 4 + H 4 + I 2 = **40 tests** (SCR-06 counts once for new and edit).

## 3. Decisions for the AI Lead (one per cause)

Choose for each: **defect** (own small fix PR with a regression test, re-test of the failed TC and its neighbours) or **accepted by the design approver with a reason** (BO). The AI Lead does not accept any of them by this note.

1. A — fix the capture (prototype frame), not the app. Decide the capture method.
2. B — prototype icon vs T-14 Q3 label: which is the approved design?
3. C — 2 px toolbar and AR 390 map head: fix or accept.
4. D — details list: match the prototype or accept.
5. E1 — 390 baselines wider than the viewport: remove or fix the prototype.
6. E2 — edit form height at 1366: check the DOM first.
7. F — **plural defect "1 assets"** (likely a defect); missing "Make sure" paragraph (defect or decision); icon.
8. G — dialog copy: which text is approved.
9. H — 2–4 px, same as C.
10. I — AR 390 head wrap: fix or accept.

## 4. /categories overflow at 390 px — evidence status

- **No test measures overflow on /categories.** TC-070 (`t17-regression.spec.ts`) covers register, search, map and details; TC-016 covers users; TC-001 covers sign-in.
- The AR 390 head element on /categories is 352 px wide, inside the 390 px viewport (artifact `screens-scr09-categories-head-ar-390-actual.png`). That does not show page overflow.
- **Added in this PR (measurement only, no assertion):** `DIAG_categories_overflow_390_ar` and `…_en` in `web/e2e/t17-regression.spec.ts`. They attach `overflow-categories-{ar,en}-390.json` (`scrollWidth`, `clientWidth`, `overflowPx`, and the first ten elements past the viewport) and `categories-{ar,en}-390-full.png`.
- **Result on head `6fc1189`:** both tests passed on chrome, msedge and firefox (regression jobs, run 50872562104). The JSON attachments are not in the CI artifacts (`regression-report-chrome` holds only the two PNGs), so the numbers are **not** recorded.
- **Full-page captures** (artifact `regression-report-chrome`, `playwright-report/data/*.png`, both **390 px wide**, the viewport width):
  - EN: "Add category" at the top right, table fits, no horizontal scroll visible.
  - AR: the title "التصنيفات" sits on its own row and the "إضافة تصنيف" button below it; the table fits in the width. This is cause I (§2).
- Conclusion: no page-level overflow is visible at 390 px on /categories in either language. A full-page capture is 390 px wide, so the document is not wider than the viewport. Elements inside an `overflow: hidden` container would not show; none were measured.

## 5. TC-016 on WebKit ×10 (axe colour contrast)

- Run 50861284481 (head `4316be3`), job 156983533348: **9 of 10 repeats passed; repeat 3 failed** with no retry. The Playwright summary line is "1 failed / 10 passed" (the 10 includes the setup test).
- **Element:** `<input id="_r_2_" required value="e2e.admin">` and `<input dir="ltr" id="_r_3_" required value="e2e.admin">` (the username field, same value).
- **Colours and ratio:** foreground `#72787f`, background `#fcfdfc`, **ratio 4.37** (needs 4.5:1). Violation id `color-contrast`.
- The job was removed in `88f6fa0` as "temporary". It is **restored** on this head (`tc016-repeat`, same settings: 10 runs, no retry).
- **Head `6fc1189`, run 50872562104, job "T-17 TC016 repeated 10 times on WebKit" (job id 157022985830): success** (no retry, all 10 runs passed).
- **Head `5139888`, run 50876891272, job 157038027663: failure.** "1 failed, 10 passed" (the 10 includes the setup test), so 9 of 10 repeats passed. Element: `<input id="_r_2_" required value="e2e.admin">` and `<input dir="ltr" id="_r_3_" required value="e2e.admin">`. **Colours: fg `#8e9499`, bg `#fbfcfb`, ratio 2.98** (needs 4.5:1).
- **Head `b25528f`, run 50879546280, job 157048709631: failure.** "1 failed, 10 passed" (setup included). Same element; **fg `#72787f`, bg `#fcfdfc`, ratio 4.37** (the first failure's pair).
- **Summary of the four runs:** 9/10 (`4316be3`, run 50861284481, 4.37), 10/10 (`6fc1189`, run 50872562104), 9/10 (`5139888`, run 50876891272, 2.98), 9/10 (`b25528f`, run 50879546280, 4.37). Three of four runs fail; the failing pair alternates between two values. The same input failed with two different colour pairs: `#72787f` on `#fcfdfc` (4.37) in the first run and `#8e9499` on `#fbfcfb` (2.98) in the last. **The colour of the input changes between runs, so the axe reading is probably taken while a transition or focus state is changing** (not proven; to check: the computed style after the page settles). A fixed colour defect would give the same pair every time. The decision (fix, wait for the state to settle, or exempt) is open with the AI Lead.
- Decision for the AI Lead: the username field fails axe colour contrast on WebKit in two of three runs, with different colours each time (4.37, then 2.98). Either the state of the input is caught mid-transition, or the contrast is really below 4.5:1. Not changed here; the check of the computed style after the page settles comes first.

## 6. test-report.py — the three-browser rule

`scripts/trace/test_test_report.py` runs six cases against `test-report.py` (the report runs in a throw-away release, `unittest-tmp`, removed afterwards). Windows needs `PYTHONUTF8=1` (the report prints ✅/❌):

```
PYTHONUTF8=1 python scripts/trace/test_test_report.py -v
test_a_fail_from_another_source_wins_over_three_passes ... ok
test_a_fail_listed_first_also_wins ... ok
test_a_failure_on_one_browser_is_fail ... ok
test_a_missing_browser_is_notrun_and_named ... ok
test_a_webkit_failure_wins_over_three_passes ... ok
test_pass_on_all_three_is_pass ... ok
Ran 6 tests — OK
```

- failing .NET or Vitest test (no browser project) + green on chrome, msedge, firefox → **Fail** (case 4);
- one browser missing → **NotRun**, the browser is named (case 2);
- green everywhere → **Pass** (case 6);
- WebKit failure + three passes → **Fail** (case 5; the Chromium case is the same code path).

Without `PYTHONUTF8=1` the script stops on Windows with a `UnicodeEncodeError` before it writes results (environment issue, not logic).

## 7. Firefox TLS — limitation (accepted fallback)

The Firefox leg sets `E2E_INSECURE_LOCAL=1` and ignores TLS errors on the **loopback compose stack only**. Trusting the CI CA through enterprise roots did not work (run 50861284481: `SEC_ERROR_UNKNOWN_ISSUER`). TLS is verified on Chrome and Edge. Accepted by the AI Lead as a fallback (D-63).

## 8. TC-081 scope

- **Included:** SCR-01 sign-in, SCR-02 dashboard (head, total, by-category), SCR-03 map (head, toolbar), SCR-04 list (head, toolbar, table head), SCR-05 details, SCR-06 form new and edit, **SCR-07 delete dialog, SCR-08 proximity panel (included, not excluded), SCR-09 categories, SCR-10 users, SCR-11 user dialog.** AR and EN, 1366×768 and 390×844, light theme, element captures, data masked, 2 % threshold (`playwright.config.ts`). 48 tests.
- **Left out, with reasons:** map body, tiles and markers (tile and data dependent; popups are covered by TC-065); dashboard numbers and rows (data, masked); CR proposals behind "Show proposals" (not approved, outside scope, BO direction 2026-12-12); dark theme (TC-081 says light); screens not in the TC text (none in the design list).

## 9. CI on the head `6fc1189` (run 50872562104, `ci.yml`, all jobs read with the check-runs API)

| Job | Result |
|---|---|
| E2E on the compose stack (Playwright + axe, TC-081 visual) | **failure** — 40 failed (all in `visual-screens`, the 40 TC-081 tests of §2), 1 flaky (chromium: TC-057 `dates typed in other forms…` failed on its first attempt after 5.4 s and passed on retry; not investigated), 154 passed |
| T-17 regression on chrome, msedge, firefox | success (the DIAG tests passed on all three) |
| T-17 TC016 repeated 10 times on WebKit | success (§5) |
| T-17 TC-081 screen baselines (artifact, no stack) | success |
| Build and test; Web; supply-chain; boundary; T-15; T-16 Part 1 and Part 2 | success |
| traceability | success |
| backlog-sync | skipped (as on earlier heads) |

The E2E job is red because of the 40 TC-081 differences of §2, which are not accepted, waived or masked here. Nothing else is red. Whether the report counts the flaky chromium attempt as Fail depends on how the JUnit file records retries; not checked here.
