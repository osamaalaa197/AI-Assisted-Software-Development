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

## 5. TC-016 on WebKit ×10 — cause found; fix in this PR, four browsers

Runs of the `tc016-repeat` job (no retry; Playwright's "10 passed" counts the setup test):
- `4316be3`, run 50861284481, job 156983533348: **9 of 10**; repeat 3 failed. Element `<input id="_r_2_" required value="e2e.admin">` (and `_r_3_`, same value). Foreground `#72787f`, background `#fcfdfc`, ratio **4.37** (needs 4.5:1), rule `color-contrast`.
- `6fc1189`, run 50872562104, job 157022985830: **10 of 10**.
- `5139888`, run 50876891272, job 157038027663: **9 of 10**. Foreground `#8e9499`, background `#fbfcfb`, ratio **2.98**.
- `b25528f`, run 50879546280, job 157048709631: **9 of 10**. Foreground `#72787f`, background `#fcfdfc`, ratio **4.37**.
- `84efb16`, run 50882866634, job 157058767072: **10 of 10** (the fifth run, added in this round).

**Cause (from the colour values; the DOM was not sampled during the fade).** `#72787f` is `#1B2530` (the text colour, `--text`, same value in the prototype) at opacity ≈ 0.62 over white: 255 − 0.62 × (255 − 27) = 114 = `0x72`; G 255 − 0.62 × 218 = 120 = `0x78`; B 255 − 0.62 × 207 = 127 = `0x7f`. `#8e9499` is the same colour at ≈ 0.49. A single alpha on all three channels is a fade, not a design token. TC-016 opened the edit dialog and ran axe at once, while `dialog[open]` still animated (`web/src/shared/ui/dialog.css` line 6, `dlg-pop` 0.2 s from opacity 0). So the test read the blend, not the page's colour.

**Fix (test only, no colour, tolerance or rule changed):** `web/e2e/tc011-users.spec.ts`, TC016 waits for the dialog's finite animations to finish before `expectNoAxeViolations`. The `tc016-repeat` job now runs the test ×10 with no retry on `webkit`, `chrome`, `msedge` and `firefox` (Firefox with `E2E_INSECURE_LOCAL=1`, as in D-63). **Result (run 50892538547, head `eafec5e`, the fix included):** `tc016-repeat` ran ×10, no retry, on four browsers. Jobs: webkit `157092207146`, chrome `157092207477`, msedge `157092207222`, firefox `157092207254`: **all four success (10 of 10 each)**. The fix is the wait for the dialog fade (section above); the test was not weakened.

**Reduced motion:** `web/src/shared/ui/dialog.css` line 9 has `@media (prefers-reduced-motion: reduce) { dialog[open] { animation: none; } }`, so the dialog does not animate for users who ask for less motion. Checked by reading the CSS; not measured at run time.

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

## 10. DOM measurements (AI Lead decision 4; CI logs, not local)

Measured in the CI runs with a temporary test (`T17_measure_*` in `web/e2e/tc081-screens.spec.ts`, removed after this section was written). Prototype: `t17-baseline-capture` run 50892538547 (eafec5e); app: `E2E on the compose stack`, run 50889469188 (b4cf99f). Heights are the rendered `getBoundingClientRect` values in px.

**E2 — edit form, first panel (1366 px, AR and EN, same values in both).** Children, in order, with heights:
- Prototype: 71, 69, 71, 70, 124, 119, **71** (last child, margin-bottom 0).
- App: 71, 69, 71, 70, 124, 119. The app has six children.
- **Finding:** the 71 px is the seventh child of the prototype's edit form, the "Registered" row. It is absent from the app's edit form. The new form (`/assets/new`) has six children in both, so the difference is the edit-only row.
- Spec: `docs/02-product-design/screen-specs.md`, SCR-06 Rationale: "number and date read-only on edit (Q6)". The date is the registration date. The app's edit form shows the read-only number (`web/src/features/assets/pages/AssetFormPage.tsx` lines 151–154) and no date row.
- In `ui-spec.md` the word "Registered" appears only in the list filter and the table column (lines 43 and 49); no form row is specified there. The SCR-06 text is the only source found.

**B — dashboard (1366 px, AR and EN).** Status-row sizes are from run 50892538547.
- `.panel.total`: prototype 328 px, app 317 px (**11 px**). Children: the label (`div.help` in the prototype, `h2.help` in the app) is 20 px in both at 13 px; `.v` is 48 px in both at 44 px; `.stack` is 12 px in both; **`.st-rows` is 167 px in the prototype and 156 px in the app**. The 11 px is in the status rows. Status rows: 3 rows, **43 px each in the prototype and 44 px in the app** (`dashboard.css` line 14, `min-height:44px`). That is 3 px, so **the 11 px is not fully explained**: the rest is in `.st-rows` outside the three rows (not measured).
- "By category" heading: prototype `h2` 24 px tall, 16 px font, weight 600, margins 0 / 14 px (from the prototype's global `h2{font-size:16px;margin:0 0 14px;font-weight:600}`, `docs/02-product-design/prototype/index.html` line 91). App `h2` 36 px tall, 24 px font, weight 700, margins 19.92 px top and bottom (the browser default for `h2`; no global `h2` rule in `web/src`). **Defect B (heading part) confirmed in the DOM.**
- The total label in the app is an `h2` (the browser's default heading size is not applied because the class sets 13 px). It matches the prototype's 13 px, so only the heading class differs.

**I — AR page head (390 px, list screen).**
- Both heads are 50 px tall in both sides, so the head does not gain a line in height.
- Prototype: `h1` 131 px wide (the title and the result count are one heading, `<h1>…<span class="count">` in `index.html` line 951), then the segmented control 201×50.
- App: `h1` 68 px wide, then a separate `span.count` 55×23 px (a sibling of the heading, rendered by `AssetListPage.tsx` line 86 in the `actions` slot), then the segmented control 201×50.
- **Finding:** the app puts the result count outside the heading (`span.count` 55×23, a sibling of `h1`); the prototype puts it inside the heading (the `h1` contains the count, 55×22). This changes the head's widths and its line break in AR at 390 px.
- Fonts: the app loads IBM Plex Sans Arabic as files (`@fontsource/ibm-plex-sans-arabic` 5.3.1, imported in `web/src/main.tsx`): the measured resources are `ibm-plex-sans-arabic-arabic-*.woff2` and `…-latin-*.woff2`, 8 of 16 faces loaded on the AR list page. The prototype loads the same family from Google Fonts (`index.html` line 8) and also reports loaded faces. **The font is loaded as a file in the app; it is not the cause.**

**C and H — control heights.** The app applies the mobile rule `min-height:44px` to `.field input` and `.field select` at ≤ 820 px (`web/src/shared/ui/field.css` line 15, `users.css` line 24), on top of the 40 px literal (`field.css` line 5). The prototype has no mobile override: its fields stay at 40 px plus the 2 px border.
- 1366 px, edit form: text input 42 and select 44 in both sides (same).
- 390 px, new form: text input **44 in the app, 42 in the prototype**; select 44 in both; textarea 90 in both; photo button 44 in the app.
- 390 px, list toolbar search input: **42 in both sides** (`asset-list.css` line 9 sets `min-height:40px` and has no mobile raise for `.toolbar input`).
- So the 2 px "C" difference is the app's mobile rule (44) against the prototype's 42, which is the right side of RV-AR-10. The **42 px search input at 390 px is a real gap against RV-AR-10 (≥ 44 px on mobile) in both the app and the prototype**.
- **There is no single control-height token.** Literal `40px` values in `web/src` (not counting heights that are already 44 at mobile): `shared/ui/field.css:5` (`.field input`), `shared/ui/button.css:2` (`.btn`, `min-height:40px`), `shared/ui/button.css:9` (`.icon-btn`, `height:40px`), `features/assets/components/asset-form.css:11` (`.field select, .field textarea`), `features/assets/pages/asset-list.css:9` (`.toolbar input, select, .sheet input, select`), `asset-list.css:73` (`.cat-menu summary`), `features/users/pages/users.css:16` (`.field select`), `features/assets/components/asset-map.css:28` (`.cl.s2`, 40×40 map marker). The mobile `min-height:44px` already covers `.btn.sm`, `.chip`, `.fchip` (`asset-list.css:60`), `.cat-option` (`asset-list.css:82`), `.field input` (`field.css:15`), `.field select` (`users.css:24`) and `.btn` on the sign-in page (`sign-in.css:15`).

## 11. TC-081 compare run on `eecf2d6` (after A, E1 and the regenerated baselines)

Run 50894280018, job `157098174645` (E2E on the compose stack): **40 of 48 TC-081 tests fail**, as before the fix. Width mismatches are gone: every 390 px capture now has the same width on both sides, so E1 is no longer a cause. A is gone: the hint is hidden on the prototype side, and the sign-in form differs only by the mobile field height (group C). The remaining failures are layout and height differences. Each row below comes from the Playwright error of that test (`Expected an image WxH, received WxH` or the pixel count).

| Group | Screen and size | Measured difference (prototype vs app) | Cause (measured or read) | Status |
|---|---|---|---|---|
| **C** field height (the app's mobile 44 px rule) | SCR-01 390 (both langs): 451 vs 455 px; SCR-06 new 390: 788 vs 790; SCR-11 390: 517 vs 519 (1366: 514 vs 510) | 2 px per field (app 44 at ≤ 820 px, `field.css` line 15; prototype 42) | DOM: text input 42 in the prototype, 44 in the app, at 390 px | Open: the app follows RV-AR-10 (44 px on mobile); the prototype does not |
| **E2** edit-only "Registered" row | SCR-06 edit 1366: 745 vs 674; 390: 859 vs 790 | 71 px and 69 px | DOM: the prototype's seventh child is 71 px; the app has no such row (section 10) | Open: confirmed |
| **B** dashboard head button | SCR-02 head 1366: 32 vs 40 px; 390: 44 vs 87 px | Button 32 (prototype) vs 40 (app); at 390 the app's head wraps | DOM: the app's labelled refresh button is taller and wraps under the title at 390 px | Open. The label is a BO question (accepted-by-BO candidates) |
| **B** total panel and heading | SCR-02 total 1366: 329 vs 318 px; "By category" 24 vs 36 px | 11 px; heading 12 px | 11 px: status rows 43 vs 44 px (3 px), rest not measured. Heading: prototype global `h2` 16 px / 600 vs app default `h2` 24 px / 700 | The heading part is a defect; the 11 px needs one more measurement |
| **I** head count placement | SCR-03 and SCR-04 heads 1366: 66 vs 64 px; SCR-09 and SCR-10 AR 390: pixel ratio 0.32 and 0.27 | The count is inside the prototype's heading and outside it in the app | DOM: `span.count` is a sibling of `h1` in the app (section 10) | Open: layout difference confirmed; the 2 px at 1366 is not yet measured |
| **D** details list | SCR-05 1366: 336 vs 236 px (AR and EN, the prototype taller); 390: 533 vs 236 px | The prototype's list is about 100 px taller at 1366 and about 300 px at 390 | Not measured yet (prototype `.dl` grid 150 px label column, padding and dividers) | Open: defect D |
| **G** delete dialog | SCR-07 1366: AR 188 vs 220 px, EN 188 vs 244; 390: AR 191 vs 247, EN 215 vs 247 | The app dialog is taller: a name line and the body paragraph; the prototype has one paragraph | Code: `ArchiveAssetDialog.tsx` lines 33–36, `en.json` line 44; the text is not in ui-spec §6 | Open: BO query Q78 |
| **F** proximity panel | SCR-08 1366: 103 vs 100 px (both langs); 390 AR: 121 vs 124 px; 390 EN: 121 vs 145 px | 3 px (AR); 24 px (EN at 390) | Not measured. The app does not render `proxNote` (`en.json` line 138) | Open: the size is not yet measured; the note is a BO question |

Small height differences not yet explained: SCR-01 AR 1366 (381×381 vs 381×380, 1 px) and the SCR-04 head at 1366 (66 vs 64 px).

## 12. TC-057 — one-off flaky test (AI Lead decision 10)

- Run 50872562104 (head `6fc1189`), job `157022985924` (E2E on the compose stack): chromium, TC-057 "dates typed in other forms…" failed on its first attempt after 5.4 s and passed on retry. Run: https://github.com/osamaalaa197/AI-Assisted-Software-Development/actions/runs/50872562104/job/157022985924
- Not investigated. It did not repeat in the compare run on `eecf2d6` (run 50894280018, job `157098174645`): no "flaky" marker and no failure of TC-057 in its log. Any repeat is to be investigated then.

## 13. T-16 Part 2 flake (TC-069 evidence), one failure

- **Failed once:** run 50892538547 (head `eafec5e`), job `157093409414`, "T-16 Part 2 isolated restore check (TC-069)". Run: https://github.com/osamaalaa197/AI-Assisted-Software-Development/actions/runs/50892538547/job/157093409414
- **Where:** the step "Restore and verify counts, sample photo, and administrator login" exited with code 2. The restore database log shows `FATAL: terminating connection due to administrator command` and `server closed the connection unexpectedly`, so the connection was closed by the server, not by the check. The step before it ("Verify restore rejects a non-empty database") was not the failing step.
- **Passed on the next two heads:** `eecf2d6`, run 50894280018, job 157099346855 (https://github.com/osamaalaa197/AI-Assisted-Software-Development/actions/runs/50894280018/job/157099346855) and `660b761`, run 50896777221, job 157108818593 (https://github.com/osamaalaa197/AI-Assisted-Software-Development/actions/runs/50896777221/job/157108818593). It also passed on `b4cf99f` (job 157083069355).
- **Status:** one failure in four runs. Not investigated further. The re-run of the failed jobs for `eafec5e` was cancelled by a later push (the workflow shares one concurrency group per branch), so it was not repeated on that head. **If it repeats, open a separate investigation** (TC-069 is T-16's evidence, not part of this PR).
