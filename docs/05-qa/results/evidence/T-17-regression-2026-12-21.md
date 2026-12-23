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
| **I. AR head wrap at 390** *(corrected in §16.5: no head difference on these two screens; the failure is the prototype's overflow)* | SCR-09 categories AR 390 (1 test), SCR-10 users AR 390 (1 test) | 2 | `.page-head` same width 352 (prototype 216 tall → app 248 tall); ratio 0.71 (categories) and 0.29 (users) | `screens-scr09-categories-head-ar-390-diff.png`, `screens-scr10-users-head-ar-390-diff.png` | In Arabic at 390 px the app puts the title on its own line above the add button (head 32 px taller). The prototype keeps title and button on one line. EN 390 passes for both screens | **Layout difference at 390 px, RTL only — app behaviour to decide** (it does not overflow the element). Connected to the overflow question in §4 |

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
| **C** field height (the app's mobile 44 px rule) — **reversed: the app meets RV-AR-10, the prototype is below it; accepted, pending BO acceptance (prototype below spec)** | SCR-01 390 (both langs): 451 vs 455 px; SCR-06 new 390: 788 vs 790; SCR-11 390: 517 vs 519 (1366: 514 vs 510) | 2 px per field (app 44 at ≤ 820 px, `field.css` line 15; prototype 42) | DOM: text input 42 in the prototype, 44 in the app, at 390 px | Open: the app follows RV-AR-10 (44 px on mobile); the prototype does not |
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

## 14. Round 3: measurements behind the corrected table (CI run 50901691583, head `7a9be21`)

Measured in the DOM with a temporary test (`T17_measure3_*`, removed after this section). Prototype: `t17-baseline-capture` job; app: `E2E on the compose stack`. Both logs are the same run.

### 14.1 Every control below 44 px, at 390 px, by literal (point 1)
Rule used: visible `button`, `a`, `input`, `select`, `textarea`, `summary` or `role=button` in `header`, `nav`, `main`, with rendered height < 44 px.

| Literal (file:line) | Renders at 390 px? | Measured at 390 px (app) | Verdict |
|---|---|---|---|
| `field.css:5` `.field input` 40 px | Yes | 44 px (not listed) — the mobile rule `field.css:15` sets 44 | **Not a defect.** The prototype has no such rule: 42 px (accepted, prototype below spec) |
| `button.css:2` `.btn` 40 px | Yes | `.btn` 44 px at ≤ 820 px (`button.css` line 13); no `.btn` listed below 44 | **Not a defect** |
| `button.css:9` `.icon-btn` 40×40 | Yes | 44 px at ≤ 820 px (`button.css` line 14); none listed | **Not a defect** |
| `asset-form.css:11` `.field select, textarea` 40 px | Yes | select 44 px, textarea 90 px (new form and edit form) | **Not a defect** |
| `asset-list.css:9` `.toolbar input, select, .sheet …` 40 px | Yes: the search input | **Search input 42 px** (`mh 40px` + 8 px padding), list and map, AR and EN | **Real defect** (RV-AR-10). The prototype is also 42 px, so the TC-081 difference is not this |
| `asset-list.css:73` `.cat-menu summary` 40 px | **No**: `CategoryFilter` sits in `span.desk` (`FilterBar.tsx` line 82) and `.toolbar .desk` is hidden at ≤ 820 px (`asset-list.css` line 57) | not rendered | Not on mobile |
| `users.css:16` `.field select` 40 px | Yes | 44 px at ≤ 820 px (`users.css` line 24); none listed in the user dialog | **Not a defect** |
| `asset-map.css:28` `.cl.s2` 40×40 (and `.cl.s1` 34 px) | Yes: map clusters | `cl s1` 34×34 and `cl s2` 40×40, `role=button` | **Candidate, needs a decision**: a map cluster is interactive, and the tap target is below 44 px. Not a form control |

Not from the literal list but also below 44 px at 390 px (listed so nothing is missed): Leaflet zoom buttons 30×30 (library default), the OpenStreetMap attribution link 14 px, the back link 21 px on the form pages, the brand link 32 px on every page, the visually hidden file and radio inputs (1 px, not targets).

Refresh button at 390 px: not listed in any dashboard measurement, so it is at least 44 px on mobile on both sides. At 1366 px the app's labelled refresh button is 40 px and the prototype's icon button 32 px.

**Real defects in the group:** the toolbar search input (42 px, both sides). **Candidate:** the map cluster markers (34 and 40 px). **Not defects:** the other literals.

### 14.2 The five 1366 baselines (point 2): six files changed, not five
Pixel comparison of the previous committed PNG (`eecf2d6~1`) and the regenerated one (`eecf2d6`), with a small PNG decoder (no dependency, scratch only). The previous images are in scratchpad `old-baseline/`; the new ones are in `web/src/test/visual/baseline/`.

| File | Before → after | Pixels that differ | Largest change (of 255) | Where | Cause |
|---|---|---|---|---|---|
| `scr01-signin-form-ar-1366` | 1366×743 (whole login page) → 381×381 (the form) | not comparable (different region) | — | — | **Intended**: the region is now `.login-form` (A) |
| `scr01-signin-form-en-1366` | same | not comparable | — | — | Intended (A) |
| `scr02-dashboard-head-ar-1366` | 1326×32 | **449 of 42,432** | **246** | x 66–128, y 6–25 (the "Last updated" label and its masked time) | **Masked clock width, not an animation.** The masked time is `<time>` (`DashboardPage.tsx` line 36, `loadedAt` clock in the prototype). Its width changed (prototype AR time "٠٠:٢١" 21 px, EN "00:21" 37 px in the run that measured it; before the change the masked box ended at x = 123, after at x = 127). The label sits beside it and moved 4 px. The label's darkest pixel (luminance 95.6), its dark-pixel count (138) and its mean (231.2) are identical before and after, so the text is not fading |
| `scr04-list-thead-ar-1366` | 1324×45 | **2 of 59,580** | **1** | x = 1323, y 6–8 (table edge) | Rendering noise below visible level (1 of 255). No layout change |
| `scr04-list-thead-en-1366` | 1324×45 | **2 of 59,580** | **1** | x = 0, y 7–9 | Same |
| `scr04-list-toolbar-en-1366` | 1326×66 | **17 of 87,516** | **1** | x 0–1, y 8–58 | Same |

Answer to "is it the animation wait?": **no evidence for it.** The only change that can affect these 1366 captures is the wait for running finite animations (commit `2e1868f`). In the one place where a fade could show (the dashboard label), the text is pixel-identical in darkness; the change is the masked clock. The three table captures change by 1 level of 255 on 2–17 pixels, so they are rendering noise between two CI runs. The clock cause for the dashboard is inferred from the mask width and the measured time strings; it is not a repeat measurement.

### 14.3 B — dashboard heading and total panel (point 4), DOM
- **"Assets by category" heading:** app `h2` 36 px tall (font 24 px, weight 700, line-height 36 px, margins 19.92 px top and bottom, UA default size, no global `h2` rule). Prototype `h2` 24 px tall (font 16 px, weight 600, line-height 24 px, margins 0 and 14 px, global `h2` rule at `index.html` line 91). The 12 px height difference is the line-height of 24 px against 36 px. **Defect B (heading) confirmed.**
- **Total panel, 328 px in the prototype and 317 px in the app (11 px):**
  - Prototype: heading 6 px top margin + 20 px label + three gaps of 4 px (12 px) + three rows of 43 px (129 px) = **167 px**. The rows are direct grid items of `.st-rows` (`index.html` line 104).
  - App: heading 20 px + one gap of 4 px + one container of 132 px (three rows of 44 px, no gap) = **156 px**. The rows sit in one wrapper (`dashboard.css` line 13).
  - **11 px = 6 (heading margin, prototype) + 8 (gaps, prototype has 12, the app has 4) − 3 (row height, the app's rows are 44 px against 43 px in the prototype).** So the "remaining 8 px" is the gaps between rows, and it is structural. **Defect B (status rows) confirmed**, with the row wrapper and the heading margin as the cause.
- The heading's text and the total label are the same size (13 px, both sides), so they are not part of the difference.

### 14.4 F — proximity panel (point 4), DOM
- **Text, confirmed:** for one nearby asset the app says «1 من نفس التصنيف على بعد ١٠ أمتار» (AR; the word is not the singular «أصل واحد», and the digit is followed by a plural phrase) and «1 assets of the same category within 10 m» (EN). The prototype says «أصل واحد من نفس التصنيف» and «1 asset of the same category». **F (plural) confirmed by the text.** The app's key `proxCount` has no plural forms (`en.json` line 88, `ar.json` line 92).
- **Heights, 390 px:** AR app 149 px against prototype 121 px in this run, 124 px against 121 px in the earlier TC-081 run; EN app 170 px in this run, 145 px in the earlier run. The list height depends on the length of the seeded asset names: the test's names are long (`Neighbour3 scr08-proximity …`), so the item wraps to two or more lines; the prototype's mock item is one line (`AST-000161 · Light pole Olaya …`). **The 3 px and 24 px differences are data-driven, not a layout defect.** The mask covers only `ul`, so the wrap still moves the panel's height.
- **Prototype-only paragraph:** the prototype adds a 13 px line («Make sure it is not the same asset…») under the list in the match state: 20 px at 1366, 39 px at 390 (two lines). The app has no such element. This is **Q79** (not decided here).
- So F is a defect for the text (plural). The height difference needs a comparison decision (the list's wrap depends on the names); the note is a BO question.

### 14.5 Corrected table of the 40 failing TC-081 tests (point 3)
Source: the compare run's error for each test (`scratchpad/compare-failures.txt`). Each snapshot is classified by the measurement above. "Real" means a defect that counts; "open" means the cause is not measured yet; "resolved" means it stops failing once the accepted items are accepted or the BO answers.

| Test (screen, lang, size) | Groups in its failing snapshots | Counts as |
|---|---|---|
| scr01 sign-in, AR, 1366 | 1 px height (381×381 vs 381×380), not measured | open |
| scr01 sign-in, AR, 390 | C (prototype below spec, 4 px) | resolved (accepted) |
| scr01 sign-in, EN, 1366 | as AR, 1366 | open |
| scr01 sign-in, EN, 390 | C | resolved (accepted) |
| scr02 dashboard, AR, 1366 | B heading + B status rows (real); clock-masked label (comparison) | **real (B)** |
| scr02 dashboard, AR, 390 | B heading + B status rows (real); head wrap from the labelled refresh button (accepted) | **real (B)** |
| scr02 dashboard, EN, 1366 | as AR, 1366 | **real (B)** |
| scr02 dashboard, EN, 390 | as AR, 390 | **real (B)** |
| scr03 map, AR, 1366 | I (count placement, accepted) + toolbar at 1366 (not measured) | open |
| scr03 map, AR, 390 | I (accepted) | resolved (accepted) |
| scr03 map, EN, 1366 | I + toolbar at 1366 (not measured) | open |
| scr03 map, EN, 390 | I + toolbar at 390 (EN): the toolbar input is 42 px on both sides, so this difference is not the input; cause not measured | open |
| scr04 list, AR, 1366 | I + thead or toolbar at 1366 (not measured) | open |
| scr04 list, AR, 390 | I (accepted) | resolved (accepted) |
| scr04 list, EN, 1366 | I + thead or toolbar at 1366 (not measured) | open |
| scr04 list, EN, 390 | I + toolbar at 390 (EN), as scr03 EN 390 | open |
| scr05 details, AR, 1366 | D (prototype taller by 100 px) | **real (D)** |
| scr05 details, AR, 390 | D (prototype taller by about 300 px) | **real (D)** |
| scr05 details, EN, 1366 | D | **real (D)** |
| scr05 details, EN, 390 | D | **real (D)** |
| scr06 new form, AR, 390 | C (2 px) + the head (not measured) | open |
| scr06 new form, EN, 390 | C (2 px) | resolved (accepted) |
| scr06 edit form, AR, 1366 | E2 (71 px, the «Registered» row) | **real (E2)** |
| scr06 edit form, AR, 390 | E2 (69 px) | **real (E2)** |
| scr06 edit form, EN, 1366 | E2 (71 px) | **real (E2)** |
| scr06 edit form, EN, 390 | E2 (69 px) | **real (E2)** |
| scr07 delete dialog, AR, 1366 | G (wording, BO query Q78): not a defect until the BO answers | resolved for this table (BO question) |
| scr07 delete dialog, AR, 390 | G (Q78) | resolved for this table (BO question) |
| scr07 delete dialog, EN, 1366 | G (Q78) | resolved for this table (BO question) |
| scr07 delete dialog, EN, 390 | G (Q78) | resolved for this table (BO question) |
| scr08 proximity, AR, 1366 | F (plural text, real) + panel height (data, Q79) | **real (F)** |
| scr08 proximity, AR, 390 | F (real) | **real (F)** |
| scr08 proximity, EN, 1366 | F (real) | **real (F)** |
| scr08 proximity, EN, 390 | F (real) | **real (F)** |
| scr09 categories, AR, 390 | ~~I (count placement, accepted)~~ → prototype overflow at 390 (comparison artefact; this screen has no count), §16.5 | resolved (artefact) |
| scr10 users, AR, 390 | ~~I (accepted)~~ → prototype overflow at 390 (comparison artefact; this screen has no count), §16.5 | resolved (artefact) |
| scr11 user dialog, AR, 1366 | 4 px (the app is shorter; not measured) | open |
| scr11 user dialog, AR, 390 | C (2 px) | resolved (accepted) |
| scr11 user dialog, EN, 1366 | 4 px, not measured | open |
| scr11 user dialog, EN, 390 | C (2 px) | resolved (accepted) |

**Totals (40 tests):**
- **16 would still fail if only the real defects were counted:** B ×4 (scr02), D ×4 (scr05), E2 ×4 (scr06 edit), F ×4 (scr08).
- **11 open** (cause not measured yet): scr01 1366 ×2, scr03 1366 ×2, scr03 EN 390, scr04 1366 ×2, scr04 EN 390, scr06 new AR 390, scr11 1366 ×2.
- **13 resolved for this table:** accepted items (C ×5: scr01 390 ×2, scr06 new EN 390, scr11 390 ×2; I ×4: scr03 AR 390, scr04 AR 390, scr09, scr10) and the 4 G tests waiting for Q78. The I parts at 1366 px are in the open group.

### 14.6 Accepted, pending BO acceptance (not applied; record only)
- **C, prototype below spec:** the app's fields are 44 px on mobile (RV-AR-10); the prototype's are 42 px. **Accepted, pending BO acceptance (prototype below spec).** Do not change the app.
- **B, labelled refresh button:** decided in T-14 Q3 (option A, "Refresh data" label). **Accepted, pending BO acceptance.** It causes the head to wrap at 390 px (87 px against 44 px) and the 40 px button against the prototype's 32 px icon button at 1366 px.
- **I, count placement:** the app keeps the count beside the buttons; the prototype puts it inside the heading. **Accepted, pending BO acceptance.** Not a defect. *(Scope corrected in §16.5: SCR-03 and SCR-04 only.)*

### 14.7 Open questions
- **Q78** (delete dialog wording), **Q79** (proximity note): BO queries, see `docs/decisions/bo-queries.md`.
- **Q4**: the TC-081 baselines are **not approved** until the AI Lead reviews them.
- **Map cluster markers** (`asset-map.css:28`, 34 and 40 px, `role=button`): candidate tap-target defect; needs a decision on whether map clusters count as controls.
- **Comparison decisions** (not made here): the F panel's height depends on seeded names; the dashboard label shift depends on the masked clock (the mask could cover the whole `.updated` line, which widens the mask).

## 15. Round 4: the open tests, D, the pins, and the issues (head `35193ca`; measured in CI runs 50918615907, 50920719714, 50927658306 and 50929699731, all with a temporary DOM measurement test with no assertions, removed in the last commit)

### 15.1 Changes in #110 (test code only, no application code)
- **Clock pin (scr02 head):** the masked live clock is given a fixed width of 60 px on both sides before the capture (`pin` option in the spec). Measured cause of the 4 px label shift: the clock's text width changes with the digits and the language (the label sits beside it).
- **Proximity list pin (scr08 panel):** the `ul` is fixed at 80 px with overflow hidden on both sides, so the wrapping of the seeded names no longer changes the height. The prototype-only note under the list (Q79) is **not** hidden: the panel still differs until the BO answers Q79.
- **Baselines:** 11 prototype baselines regenerated from the contact sheet of run 50918615907 (commit `a67fae2`): scr02 head ×4 and scr08 panel ×4 (the two pins), and three captures that differ slightly: scr01 EN 1366 (9 px, by at most 1 level of 255), scr04 thead EN 1366 (2 px, 1 level) and scr01 AR 390 (2 px on one edge, up to 21 levels). **Not approved (Q4).**
- **Result after the pins:** the E2E compare still fails 40 of 48 TC-081 tests (run 50927658306 and run 50929699731; the count is 40; I did not compare the names against the previous list). Expected: scr02 and scr08 still fail for their real causes.

### 15.2 D: asset details (scr05), DOM, AR and EN
| | App | Prototype |
|---|---|---|
| 1366 px: region (screenshot) | 655 × 236 | 624 × 336 (the app is 31 px wider) |
| 1366 px: label column (`dt` width) | 74 px | 150 px |
| 1366 px: row pitch | 34 px (24 px row + 10 px gap) | 49 px (rows with no gap) |
| 390 px: region | 362 × 236, label and value side by side | 362 × 533, label above value |

Spec: SCR-05 says "all fields + photo + mini map on one page" and nothing about label placement, row spacing or mobile stacking; ui-spec has no such rule. The reference is the prototype, which is not approved. **Opened as #115 as a question for the BO: whether the prototype layout is the target.**

### 15.3 The 11 open tests (round 4), each with its cause
| Test | Measured cause | Class | Where it goes |
|---|---|---|---|
| scr01 sign-in AR and EN, 1366 (1 px height) | The form sits 12.5 px higher in the app (top 194.41 against 181.91 in the prototype). Its content is identical inside (every field and button at the same offset). A centred box with a half-pixel edge differs by one row: 380 against 381 px | **noise** (comparison sensitivity; no visible difference inside the form) | Decision for the user: a 1-px tolerance for this region (not built). *Round 5: no tolerance; the form is top-aligned on both sides and both tests pass (§16.3)* |
| scr03 map AR and EN, 1366 (toolbar, 2 px) | The category control: the app has the multi-select disclosure (170 × 42 px), the prototype a single native `select` (148 × 44 px). This moves the search box by 22 px and the toolbar by 2 px. ui-spec §43 says "Category multi-select" | **real**, design: the app follows the written spec | Question for the BO (not yet a query; see 15.5) |
| scr03 map EN, 390 (toolbar) | The search input's placeholder: the app shows the browser default #757575, the prototype the token `--muted` #56626D. `field.css` line 8 sets the token only inside `.field`, and this input is not inside `.field` | **real**, CSS | **New defect candidate, not yet an issue** (not in #114, which covers sizes). The AR text is shorter, so its difference stays under the 2 % threshold. Question for the user: open it? |
| scr03 map EN, 390 (heading) | The page heading is "Map" in the app (EN and AR «الخريطة») and "Assets" in the prototype (both modes). screen-specs SCR-03 is titled "Assets — Map view" | **real** text difference against the written title | Question for the BO / AI Lead (not yet a query) |
| scr04 list AR, 1366 (toolbar) | As scr03 1366 (category control) | **real**, design | As scr03 1366 |
| scr04 list EN, 1366 (toolbar and thead) | Toolbar: as scr03 1366. Thead: the column widths differ: Category 308 px (app) against 200 px (prototype), Status 192 px against 349 px. Column widths are not in the written spec | **real**, layout (widths) | Question for the BO (not yet a query) |
| scr04 list EN, 390 (toolbar) | As scr03 EN 390 (placeholder colour) | **real**, CSS | As scr03 EN 390 |
| scr06 new AR, 390 (heading) | The heading's box, font, weight, colour and ink total are identical (ink 967 against 967). The prototype's ink lies 12 px further right. The prototype's page is **402 px wide** at a 390 px viewport (`document.documentElement.scrollWidth`); the full-page capture reflows at that width, and the right-aligned heading moves 12 px (402 − 14 = 388, the prototype's ink edge) | **comparison artefact** caused by a prototype overflow, not an app defect | Prototype overflow (see 15.4) |
| scr11 user dialog AR and EN, 1366 (4 px) | The password help line: the app has no 4 px space above it (the prototype's `.help` has a top margin of 4 px) and its weight is 500 (the prototype 400). The prototype's dialog is also 1 px wider (459 against 458) | **real**, small: spacing and weight | Question for the BO (no written rule) |

Totals of the 11 open tests: 2 noise (scr01 1366), 1 comparison artefact (scr06 new AR 390), 8 real (4 category control, 2 placeholder colour, 2 help line; the scr03 EN 390 and scr04 EN 1366 also carry the title and column widths).

### 15.4 Prototype overflow at 390 px (new)
`document.documentElement.scrollWidth` at 390 px in the prototype (CI run 50929699731): scr06 new AR 402, EN 446; scr06 edit AR 475, EN 519; scr08 AR 475, EN 519; scr09 AR 446, EN 444; scr10 AR 434, EN 460; scr11 dialog AR 434, EN 460. The app is 390 px on every screen. The prototype is therefore wider than the screen on these screens, and the full-page captures are taken at the wider width. This affects every AR 390 comparison on those screens, including the heading differences recorded as **I** (scr09 and scr10 AR 390). *(Separated in §16.5.)* **Not yet separated:** how much of each I difference is this reflow. It is recorded as a limit of the comparison, not as an app defect.

### 15.5 Questions that are not BO queries yet (the AI Lead decides whether to open them)
1. The category control: ui-spec §43 says "Category multi-select"; the prototype shows a single select.
2. The SCR-03 heading: "Map" in the app, "Assets" in the prototype and in screen-specs SCR-03 "Assets — Map view".
3. The result column widths in the list (no written rule).
4. The password help line's spacing and weight in the dialog (no written rule).

### 15.6 Targets outside the literal list (point 4)
- **Quoted:** NFR-02 (SRS §5): "Latest stable Chrome, Edge, Safari, Firefox." It names browsers and no size. TC-071 (test-cases.md line 132): "touch targets ≥ 44 px on 390 px". NFR-10 names "WCAG 2.1 AA" for contrast only.
- **Written rule for sizes:** ui-spec §182: "≥ 44 × 44 px on mobile for every button, chip, toggle and icon button (RV-AR-10)" (links are not named), and ui-spec §33 (tap target ≥ 44 × 44 px).
- **Which standard:** WCAG 2.1 has no 44 px size rule at AA (2.5.5 Target Size is Level AAA, 44 × 44 CSS px, with inline and spacing exceptions). WCAG 2.2 has 2.5.8 Target Size (Minimum) at Level AA, 24 × 24 CSS px. The 44 px rule is therefore the project's own rule, not a WCAG AA requirement. (The WCAG facts are from the standard as I know it; check the W3C text before the BO decides.)
- **Back link (21 px):** NFR-02 names no size, so it does not fail NFR-02. It fails TC-071 as written. It fails WCAG 2.2 2.5.8 (24 px) and 2.1 2.5.5 (44 px).
- **Covered by the written spec:** the Leaflet zoom buttons (30 × 30 px) and the search input (42 px) are buttons or fields, covered by ui-spec §182 and RV-AR-10 → defect C/H (#114).
- **Not covered:** the map cluster markers, the attribution link, the back link and the brand link → **BO query Q80** (`docs/decisions/bo-queries.md`), pending.

### 15.7 Accepted by the BO (recorded only, pending BO acceptance)
- **C, prototype below spec:** the app's mobile fields and buttons are 44 px (RV-AR-10); the prototype's fields are 42 px. The app is not changed to match.
- **Refresh button (T-14 Q3, option A):** the labelled "Refresh data" button. Side effect the BO must see: the dashboard head wraps at 390 px (87 px against 44 px) and the button is 40 px at 1366 px against the prototype's 32 px icon.
- **Count placement (I):** the count stays beside the buttons. Not a defect. Its 390 px AR differences may include the prototype overflow (15.4), not yet separated. *(Separated in §16.5: count placement applies to SCR-03 and SCR-04, which do not overflow; SCR-09 and SCR-10 have no count, and their AR 390 failure is the prototype overflow.)*
- **Category control** (round 5, AI Lead decision 2): **accepted by BO (prototype differs from spec)**. The app follows ui-spec §43 "Category multi-select" (disclosure, 170 × 42 px); the prototype shows a single native `select` (148 × 44 px). It moves the search box by 22 px and the toolbar by 2 px at 1366 px (scr03 and scr04 toolbar, §15.3). No issue is opened. Like the items above, it is recorded here pending the BO's own acceptance (no entry in `approvals.md`).

### 15.8 Flake: TC-034 EN, WebKit (new in run 50927658306)
`tc034-tc049-details.spec.ts:51`, "admin opens details then archives and returns to the list (EN)", WebKit: axe reported `color-contrast` on the delete dialog's title and text during its 0.2 s fade (fg #dadddd on #f5f7f6, 1.27:1). The same mechanism as TC-016 (D-63 Q3). It passed on the next run (50929699731). **Not fixed here.** If it repeats, the same animation wait used in `tc011-users.spec.ts` can be applied to this test.

### 15.9 Issues opened (label `defect`; one per defect; none fixed in #110)
| Issue | Defect | Spec source | Measured |
|---|---|---|---|
| #111 | F: proximity count has no plural forms (AR and EN) | SRS FR-26, FR-32; Arabic plural rule | `en.json` line 88, `ar.json` line 92 |
| #112 | E2: edit form has no read-only registration date row | BO answer Q6; screen-specs SCR-06; TC-032 | prototype row 71 px; region 745 against 674 px at 1366 px |
| #113 | B: dashboard heading and status-row spacing | none written; prototype (not approved); RV-AR-10 keeps 44 px rows | heading 36 against 24 px; panel 317 against 328 px at 390 px  *Relabelled `bo-question` in round 6 (§17.4).* |
| #114 | C/H: toolbar search input 42 px and Leaflet zoom buttons 30 px at 390 px | ui-spec §182 and §33; RV-AR-10; TC-071 | DOM at 390 px |
| #115 | D: asset details layout (label above value on mobile; label column and row spacing) | none written; prototype (not approved): **BO question** | table in 15.2 |

The re-test for each issue is in its body (the TC-081 screen and region, plus the TC).

## 16. Round 5: AI Lead decisions 1–9 (CI runs 51309179747 on `09b8093` and 51311337574 on `0ee92fd`; temporary measurement removed in `91223d1`)

Nothing in this section accepts, waives or widens anything. Q4 stays open: the TC-081 baselines are pending AI Lead review.

### 16.1 Issues (decisions 1 and 2)
| Issue | What | Label | Basis |
|---|---|---|---|
| #115 | D: asset details layout, **relabelled** from `defect` to `bo-question` (no written rule); measurements kept (§15.2); comment added | `bo-question` | none written; prototype only |
| #119 | Placeholder colour: toolbar search (and, by the CSS, the two date inputs) use the browser default #757575, not `--muted` #56626D; `field.css` line 8 styles placeholders only inside `.field` | `defect` | ui-spec colour tokens (line 27); prototype global rule `input::placeholder{color:var(--muted)}` (line 132); ADR-014 |
| #120 | SCR-03 heading and tab title: "Map" / «الخريطة» (AR checked: same problem) against the written title "Assets — Map view" (screen-specs line 31, sitemap line 11) | `defect` | screen-specs SCR-03 |
| #121 | Tracking: **prototype-only visual differences (pending G2)** — list column widths, password help line (4 px margin, weight 500 against 400), user dialog width (458 against 459 px), proximity panel icon (circle against triangle); related #113, #115, Q78, Q79 | `bo-question` | none written |

- Category control: **no issue**; recorded in §15.7 as "accepted by BO (prototype differs from spec)".
- **For the AI Lead:** #113 (B) has the same basis as #115 (§15.9: no written rule; the prototype is the only reference, G2 pending) but is still labelled `defect`. Not changed in round 5.

### 16.2 Shared dialog wait (decision 3)
- **Helper:** `waitForDialogSettled(locator)` in `web/e2e/support.ts`: waits until the element is visible, then until every finite animation on it and its subtree has finished (infinite ones are skipped; a cancelled animation does not throw).
- **Every axe call after a dialog or sheet (grep of `expectNoAxeViolations`, `axeClean` and `AxeBuilder` in `web/e2e`):**

| File:line | Test | Dialog or sheet |
|---|---|---|
| `tc011-users.spec.ts:49` | TC016_on_your_own_row… | edit-user dialog (replaces the inline wait) |
| `tc034-tc049-details.spec.ts:67` | TC034_TC046_TC049_… (AR, EN) | delete dialog |
| `tc020-tc024-categories.spec.ts:38` | TC024_delete_an_unused… | delete-category dialog |
| `tc020-tc024-categories.spec.ts:55` | TC020_add_with_both_names… | add-category dialog with an error |
| `tc020-tc024-categories.spec.ts:94` | TC024_categories_page_passes_axe… (AR, EN) | add-category dialog |
| `tc057-tc059-asset-list.spec.ts:127` | TC057_filter_sheet… | filter sheet (no animation today; the wait returns at once) |

  The other axe calls run on pages with no open dialog or sheet: TC001, TC006, TC033, TC050, TC063, TC072 (t17-regression), TC081 shell, TC027 (`axeClean`, form page), TC040 (`axeClean`, proximity panel, not a dialog).
- **Repeat ×10, no retry** (job "T-17 dialog axe tests repeated 10 times", 8 tests × 10 = 80 per browser, plus the sign-in setup):

| Run (head) | webkit | chrome | msedge | firefox |
|---|---|---|---|---|
| 51309179747 (`09b8093`) | 80/80 (job 158503595120) | 80/80 (158503595421) | 80/80 (158503595432) | 80/80 (158503595388) |
| 51311337574 (`0ee92fd`) | 80/80 (158511004049) | 80/80 (158511004039) | 80/80 (158511004140) | 80/80 (158511004042) |

  The job stays temporary (removed once these results are accepted).

### 16.3 Sign-in 1 px (decision 4): top-aligned, no tolerance change
- **What was built:** a `layout` option in `tc081-screens.spec.ts`. Before the capture, `.login-main` gets the inline style `place-items: start center; padding-top: 32px` on both sides (app and prototype). The integer-bounds capture was **not needed** and was not built.
- **Measured (DOM, run 51309179747):** form top 32 px on both sides at 1366 and 390 (was 194.41 against 181.91); height 379.1875 px on both sides at 1366.
- **Baselines:** the 4 scr01 prototype baselines were regenerated from the contact sheet of run 51309179747 (commit `3494a6e`): 1366 px 381×381 → **381×380** (the app's size); 390 px same size, re-captured strip. Five other files differed in that capture (scr02 head AR ×2, scr04 thead ×2, scr04 toolbar AR: 2–17 px each, at most 5/255, none above the 0.2 colour threshold): capture noise, **not** committed. All baselines are pending Q4.
- **Result (run 51311337574, `0ee92fd`):** `scr01 AR 1366` and `scr01 EN 1366` **pass**. `scr01 AR 390` and `EN 390` still fail: 390×451 against 390×455 — the accepted item C (the app's 44 px fields against the prototype's 42 px).

### 16.4 TC-081 on `0ee92fd`
**38 of 48 fail** (was 40). The failing list is the round-4 list minus the two scr01 1366 tests (compared test by test). TC-081 shell: 20 of 20 pass.

### 16.5 Count placement and the prototype overflow at 390 px, separated (decision 5) — **record corrected**
Measured in the DOM at a 390 px viewport (no full-page capture, so nothing reflows at the document width), plus an element capture of `.page-head` (`.count` masked), compared with the pixelmatch colour rule (threshold 0.2), first as is, then with `overflow-x: hidden` on `html` and `body` on both sides.

| Screen · 390 | Page width (proto / app) | Head (both sides) | Count | Capture as is | Overflow hidden | Reason (corrected) |
|---|---|---|---|---|---|---|
| scr03 map AR | 390 / 390 | 362×50, one line, toggle at the same place | proto inside the `h1`; app a separate `span` beside the toggle (x 227.5 against 245; 2.6 px higher) | 9.34 % | 9.34 % | **count placement** + heading text (#120: «الخريطة» against «الأصول») |
| scr03 map EN | 390 / 390 | same | same pattern | 6.63 % | 6.63 % | count placement + heading text (#120) |
| scr04 list AR | 390 / 390 | same | same pattern (x 232.5 against 245) | 4.36 % | 4.36 % | **count placement** |
| scr04 list EN | 390 / 390 | same | same pattern | 5.46 % | 5.46 % | count placement |
| scr09 categories AR | **446** / 390 (first pass) | 362×44, title and button identical (h1 99 px at x 277, button 145 px at x 14) | **no count on this screen** | 74.64 % | **0.00 %** | **prototype overflow** (its table is 432 px wide with its own mock names): comparison artefact. **Not count placement** |
| scr09 categories EN | 444 / 390 | identical | none | 0.00 % | 0.00 % | — (passes in TC-081) |
| scr10 users AR | **434** / 390 | 362×44, identical (h1 128 px, button 156 px) | **none** | 33.97 % | **0.00 %** | **prototype overflow** (table 420 px): comparison artefact. **Not count placement** |
| scr10 users EN | 460 / 390 | identical | none | 0.00 % | 0.00 % | — (passes in TC-081) |

- **Correction:** §14.5 and §15.7 had "I (count placement)" for scr09 AR 390 and scr10 AR 390. Neither screen has a count, and their heads are identical once the horizontal overflow is hidden. The reason changes to **prototype overflow at 390 px (comparison artefact)**. The rows are marked in §2, §14.5, §15.4 and §15.7.
- **Count placement** (accepted by the BO, pending his acceptance) now covers only **SCR-03 and SCR-04**, which do not overflow on either side.
- In the AR capture with overflow, Chromium's RTL scroll origin offsets the element capture; in EN it does not (EN 0 % on both screens). The TC-081 test uses a full-page capture at 390 px, which reflows the prototype at its scroll width (§15.4), so the two AR 390 tests fail for the same artefact.

### 16.6 New finding: the app's categories page overflows at 390 px with long unbroken names (candidate, no issue opened)
- Same measurement, app side: **first pass** (95 category rows) 390 px wide in AR and EN. **Second pass** of the same job (143 rows, after the cross-screen tests): **609 px (AR) and 612 px (EN)**. The element past the viewport is the `table` (595–598 px wide; `overflow-x: hidden` on the table itself does not clip it).
- The rows added between the passes come from `t17-cross-screen.spec.ts` (TC-065): category names from `hostile()` and `hostileScript()` in `fixtures.ts` lines 21–22 contain unbroken runs of 22 and 31 characters (`onerror=window.__xss=1>`, `<script>window.__xss=1</script>`). **Which cell widens the table was not measured**; the names are the likely cause.
- Written rule: RV-AR-31 (no horizontal overflow at 390 px); TC-024 asserts it, on a page without such names. **Question for the AI Lead:** open it as a defect (one or two words without spaces in a category name push the categories page wider than a phone screen)?

### 16.7 CI proposal: TC-081 screens in their own job (decision 6) — **proposal only, not built**
- **Measured on `4e7c077`:** the E2E job runs **191** tests: setup 1, chromium 53, webkit 53, visual (shell TC-081) 20, visual-screens 48, chromium-cross 8, webkit-cross 8. Without visual-screens, **143** tests stay gating (not 157).
- **No required checks exist on `main`** (branch protection API: "Branch not protected"; no rulesets). "Gating" is the team's rule "every check green".
- **ci.yml:**
  1. `e2e` job: remove `--project=visual-screens` from the Playwright command (143 tests: setup, chromium, webkit, visual shell, both cross projects), and remove its two TC-081-screens steps (compare/diff-sheet and the `tc081-screens-differences` upload).
  2. New job `tc081-screens` ("T-17 TC-081 screens against the G2 prototype — not gating; pending Q81 and Q4"): same stack steps as `e2e` (checkout, node, mkcert, settings, compose up), Chromium only; runs `npx playwright test --project=visual-screens --output=test-results-screens` with a JUnit file (`test-results-screens/junit.xml`), then the diff sheet, then uploads `tc081-screens-differences` (with the JUnit). **No `continue-on-error`**: the job stays red while differences exist, so the failure stays visible. Side effect: on its own fresh stack it never sees the cross-screen data (§16.6).
  3. The team rule becomes "CI green = every job green except `tc081-screens`, whose result is TC-081 Fail in `v0.1.csv`" — written in `docs/05-qa/results/README.md` and the DECISION-LOG entry. Optional for the repository owner: branch protection with every other job as a required check.
- **Traceability:**
  - `docs/05-qa/results/v0.1.csv`, TC-081: `NotRun` → **`Fail`**, commit = the head reported, evidence = the `tc081-screens` JUnit/job, notes "screens 38 of 48 fail on <sha>; shell 20 of 20 pass; Fail until #111, #112, #114, #119, #120 land or the BO accepts (Q81, #121, #113, #115, Q78, Q79)".
  - `traceability-matrix.md`: regenerated by `gen-matrix.py` from the CSV (the NFR row's pass count); the defects #111–#114, #119, #120 linked as BUG on the row that holds TC-081.
  - `DECISION-LOG.md`: one D-entry (engineering decision) with the options: separate non-gating job (proposed); `continue-on-error` in `e2e` (rejected: shows green while failing); `test.fail`/skip annotations (rejected: hides the differences); no change (rejected: 143 passing tests give no gating signal while TC-081 is red).
- **test-report.py** (`scripts/trace/test-report.py`):
  - Risk after the split: given only the `e2e` JUnit, TC-081 would see only the 20 passing shell tests and become `Pass` (today `NotRun` only because T-17 is not merged).
  - Change: a "required parts" guard: TC-081 is `Pass` only when both a `TC081_shell_` and a `TC081_screen_` test of that commit are in the inputs; with the screen part missing it is `NotRun` ("TC081 screen part not in the reports"); one failing screen test makes it `Fail` (as today). Three unit tests in `scripts/trace/test_test_report.py` (both parts pass → Pass; shell only → NotRun; a failing screen test → Fail). README: the screens JUnit becomes a required input. The script's closing hand-check line ("visual comparison TC-081 accepted") stays.

### 16.8 G2 on the BO list (decision 7)
Added as **Q81** in `docs/decisions/bo-queries.md`: the G2 approval of prototype v1.4.5, with the differences that depend on it (#115, #113, #121, Q78, Q79, the accepted items of §15.7, the baselines of Q4) and those that do not (#111, #112, #114, #119, #120).

### 16.9 Notes
- The commit message of `3494a6e` uses the word the AI Lead asked not to be written (in the negative, next to "(Q4)"). It claims nothing; changing it would need a force-push (not done).
- The contact sheet header still prints "TC-081 (test-cases.md) names: G2 prototype v1.4.4", while test-cases.md says v1.4.5 (D-63 Q9). Not changed here.

## 17. Round 6: Q4 review set, CI job split, #113, categories overflow and date placeholders (AI Lead decisions 1–7; CI run 51321065320 on `bc07c1c`)

Nothing in this section accepts, waives or widens anything. Q4 stays open for the 15 files of §17.1 only.

### 17.1 Q4 review set (decision 1)
- **Scope given by the AI Lead (round 6):** his Q4 approval is dated 2026-12-23 and covers the contact sheet of run 50892538547 (the baselines committed in `eecf2d6`); recorded in D-63 (9). Still under review: the 11 baselines regenerated in `a67fae2` and the 4 sign-in baselines regenerated in `3494a6e`.
- **Sheet:** CI run **51321065320**, job "T-17 Q4 review sheet" (158544146769), artifact **`tc081-q4-review-sheet`** (id 17657521346): `q4-review-sheet.html` and `q4-review-set.txt`. Built by `web/scripts/t17-q4-review-sheet.mjs` from the list `web/scripts/t17-q4-review-set.json`. Each file is read from git at the commit that wrote it, then numbered and named with its SHA-256 and size. No capture.
- **Overlap:** two paths are in both commits (scr01 AR 390 and scr01 EN 1366). Their `a67fae2` versions (#1, #2) are no longer in the tree: the sheet marks them "superseded by 3494a6e (not in use)". The other 13 are the baselines in use at `bc07c1c`.

| # | Commit | File | px | In use |
|---|---|---|---|---|
| 1 | a67fae2 | screens-scr01-signin-form-ar-390.png | 390×451 | superseded by 3494a6e |
| 2 | a67fae2 | screens-scr01-signin-form-en-1366.png | 381×381 | superseded by 3494a6e |
| 3–6 | a67fae2 | screens-scr02-dashboard-head-{ar,en}-{1366,390}.png | 1326×32 / 390×44 | yes |
| 7 | a67fae2 | screens-scr04-list-thead-en-1366.png | 1324×45 | yes |
| 8–11 | a67fae2 | screens-scr08-proximity-panel-{ar,en}-{1366,390}.png | 645×162 / 390×180 | yes |
| 12–15 | 3494a6e | screens-scr01-signin-form-{ar,en}-{1366,390}.png | 381×380 / 390×451 | yes |

  SHA-256 of each file: in `q4-review-set.txt`.

### 17.2 CI job split (decision 2) — built
- **`ci.yml`:**
  - The `e2e` job runs without `--project=visual-screens` and without the two TC-081-screens steps. It is renamed "E2E on the compose stack (Playwright + axe, TC-081 shell visual)".
  - New job **`tc081-screens`**: its own compose stack, Chromium; JUnit at `test-results-screens/junit.xml`; differences sheet; artifact `tc081-screens-differences`. It has **no `continue-on-error`**.
- **Result on `bc07c1c` (run 51321065320):**
  - **E2E job succeeds:** 149 tests ran (the 143 gating tests plus the 6 temporary round-6 measurement tests: 3 ran in chromium-cross, 3 skipped elsewhere): 146 passed, 3 skipped.
  - **`tc081-screens` fails:** 49 tests (48 + setup), 38 failed, 11 passed; the failing list is the same 38 as on `4ebe527`. Its JUnit has 49 test cases, 38 with a failure.
- **`test-report.py` rule (D-64):** a TC made of parts from several jobs is Pass only when every part is in the reports. TC-081 needs `TC081_shell_` and `TC081_screen_`, and a missing part gives NotRun. Unit tests: `scripts/trace/test_test_report.py`, 10 pass (6 earlier and 4 new: both parts → Pass; shell only → NotRun naming the part; a failing screen test → Fail; TC-081 is in the table). The helper now names each JUnit file by the full test name, so two tests of one TC no longer overwrite each other.
  - **Checked on the real reports of `bc07c1c`:** with the E2E JUnit and the `tc081-screens` JUnit, TC-081 = **Fail**; with the E2E JUnit only, TC-081 = **NotRun** ("TC081_screen part not in the reports"). Neither run is Pass.
- **Results and traceability:**
  - `docs/05-qa/results/v0.1.csv` TC-081: NotRun → **Fail** (commit `bc07c1c`, evidence: the `tc081-screens` job URL).
  - `traceability-matrix.md` regenerated: the NFR row now reads "6/17 pass, 1 fail (v0.1 @ bc07c1c)".
  - `docs/05-qa/results/README.md`: both TC-081 reports are required, and the team rule "CI green" now excludes `tc081-screens`, whose red result is recorded, not hidden.
  - D-64 holds the options considered.
- **No branch protection or required checks on `main`** (branch protection API: "Branch not protected"; rulesets: none). "Gating" is the team rule only. The AI Lead adds required checks to **T-18**.
- **Commit contents differ from their messages (pushed; no force-push):** `9f2d6eb` holds only `test-report.py` and its tests, although its message also names the `ci.yml` split. `17249b0`, whose message names only the Q4 review-sheet job, also holds the `ci.yml` split. Cause: a staging step failed in the worktree (its `.git` is a file). The code is the same; only the split between commits differs.

### 17.3 Categories overflow at 390 px (decision 4) — measured, no issue opened
Temporary test in `chromium-cross` (removed). It creates one category with the cross-screen names, then measures `/categories` at 390 px in AR and EN. A DOM-only probe keeps one row and replaces its two names.
- **Before** (63 rows, run's data): page 390 px, table 362 px; widest unbroken run in any name cell 71 px (8 characters).
- **After** adding `hostileScript("… ع")` / `hostile("… en")`: page **609 px (AR) / 612 px (EN)**, table 595 / 598 px. Columns 236 / 190 / 56–59 / 111 px.
- **The overflowing cells:** nameAr, run `<script>window.__xss=1</script>` (31 characters, 216 px, cell 236 px), and nameEn, run `onerror=window.__xss=1>` (23 characters, 170 px, cell 190 px).
- **Cell style:** `overflow-wrap: normal; word-break: normal; white-space: normal` (`web/src/shared/ui/table.css`), so an unbroken run cannot wrap and sets the column's minimum width.
- **So the cause is the long unbroken test names, confirmed.** Each alone overflows: the EN name alone gives 431–436 px, the AR name alone 487–491 px.
- **Where it starts (probe, one row, the other name short):**

| Unbroken run | Latin in nameEn: page px (AR UI / EN UI) | Arabic in nameAr: page px (AR UI / EN UI) |
|---|---|---|
| 10 | 390 / 390 | 390 / 390 |
| 15 | 390 / 390 | 390 / 390 |
| 20 | 393 / 398 | 395 / 391 |
| 22 | 408 / 413 | 410 / 406 |
| 31 | 466 / 471 | 458 / 454 |
| 50 | 591 / 596 | 575 / 571 |
| 100 | 921 / 926 | 875 / 871 |

  The page first passes 390 px between 15 and 20 unbroken characters. A **100-character name with spaces** in both columns fits (390 px).
- **Written limit on the length of a category name:** SRS FR-17 sets **no** length; it requires both names and no repeat within a language. The limit is in the engineering documents: `api-contract.md` line 79, "category nameAr / nameEn | 1–100 chars each"; `data-model.md` lines 75 and 77, "required ≤ 100". Code: `CategoryNameRule.MaxLength = 100`. **No written rule limits a word's length or forbids characters without spaces.** A valid name (≤ 100 characters) can therefore hold a 100-character run, which makes the page 871–926 px wide at 390 px.
- **Written overflow rule:** RV-AR-31 (horizontal overflow at 390 px, `docs/reviews/open-findings.md` line 25); TC-024 checks it, but only with the names it creates (short).
- **Decision for the AI Lead:** defect against RV-AR-31 or not. No issue opened, nothing changed.

### 17.4 #113 relabelled (decision 3)
`defect` → `bo-question`: same basis as #115, no written rule. Measurements kept (§14.3). Comment added; it follows Q81; #121 updated. The defect list in the PR body no longer has it.

### 17.5 #119 date inputs measured (decision 5)
Computed `::placeholder` colour in Chromium, run 51321065320, at 1366 px (date popover open) and 390 px (filter sheet open), AR and EN: the toolbar search and **both date inputs** (`.date-field`, not `.field`) are **rgb(117, 117, 117) = #757575**; `--muted` on the page is #56626d. The issue body now gives the measured values instead of "not measured".

## 18. Round 7: Q4 for 13 baselines and the overflow defect (AI Lead, 2026-12-23)
- **Q4 approved by the AI Lead for the 13 baselines in use** of the review set (contact sheet of run 51322741266): 9 from `a67fae2`, 4 from `3494a6e`. SHA-256 of the committed bytes = the sheet's hashes (checked, 13 of 13). The record is `approvals.md` §G3, row "(T-17, Q4, D-63)", with evidence `docs/decisions/evidence/2026-12-23-ai-lead-q4-tc081-baselines.md`; see also D-63 (10).
  - The 2 superseded `a67fae2` versions are not approved.
  - Any later baseline regeneration needs a new contact sheet and a new review.
  - TC-081 stays **Fail** (38 of 48): the differences are decided separately (§16–§17, Q81).
- **#122** (defect, RV-AR-31): long words without spaces overflow at 390 px. Measured on the categories page (§17.3): 20 unbroken characters → 391–398 px; the cross-screen names (31 + 23) → 609–612 px; 100 characters → 871–926 px. The issue lists every screen with user-entered text and a regression test with a 100-character name without spaces at 390 px in AR and EN. Not fixed in #110.

## 19. Round 8: TC-027 test race (AI Lead decision: a test race, not a flaky app)
- **Failed run:** CI run 51334417796 (head `73e6e4f`, docs-only commit).
  - **Attempt 1:** E2E job https://github.com/osamaalaa197/AI-Assisted-Software-Development/actions/runs/51334417796/job/158589565472 failed. `TC027_required_fields_block_the_save_then_a_full_registration_succeeds_ar_390px` on chromium failed on its first try and on Playwright's retry: `expect(new URL((await checked).url()).searchParams.has('categoryId')).toBe(false)` received `true` (`tc027-tc039-asset-form.spec.ts:70` at that commit). 134 passed; the cross-screen tests did not run.
  - **Attempt 2 (re-run of the failed jobs):** E2E job https://github.com/osamaalaa197/AI-Assisted-Software-Development/actions/runs/51334417796/job/158593512457 passed, 143 of 143.
- **Cause:** placing the marker sends two `GET /api/assets/nearby` requests in parallel. One is the inside-KSA check, `?lat&lng` with no `categoryId` (`web/src/features/assets/api/assets.ts` line 37, T-09 Q6). The other, sent once a category is chosen, is the same-category check with `categoryId` (line 71, T-10). Their answers come in any order. The test waited for the **first** nearby answer and assumed it was the inside-KSA one; in attempt 1 the same-category answer came first.
- **Fix (test code only, `e79f907`):**
  - `isInsideKsaCheck(url)`: path `/api/assets/nearby`, with `lat` and `lng`, without `categoryId`. TC027 (AR, EN) waits for that response with status 200. TC036 uses the same predicate; no category is chosen there, so only that check runs, but its wait no longer accepts any nearby answer.
  - **Same pattern elsewhere (grep of `waitForResponse`, `waitForRequest` and response listeners in `web/e2e`):** `t17-cross-screen.spec.ts` TC065 (proximity panel) waited for the first nearby answer on the edit page; it now waits for the same-category check of its own category (`categoryId` = the test's category). `tc040-tc045-proximity.spec.ts` (`nearbyResponse`, `nearbyResponseFor`) already matches on `categoryId`, and `nearbyResponseFor` also on the category id and the moved longitude: unchanged. No other test waits for a response.
- **Repeat ×10, no retry (run 51337540936, head `7fd63c4`; job "T-17 dialog axe and nearby-wait tests repeated 10 times"):**

| Browser (job) | TC027 AR, EN + TC036 (3 tests ×10) | TC065 proximity AR, EN, cross project with `--no-deps` (2 ×10) | Dialog set (8 ×10) |
|---|---|---|---|
| webkit (158600192939) | 30/30 | 20/20 | 80/80 |
| chrome (158600193728) | 30/30 | 20/20 | 80/80 |
| msedge (158600193264) | 30/30 | 20/20 | 80/80 |
| firefox (158600193277) | 30/30 | 20/20 | 80/80 |

  The same run's E2E job passed 143 of 143.
- **CI on `7fd63c4`:** all 20 jobs of `ci.yml` and `traceability.yml` were checked.
  - 18 succeed. `T-15 performance proof` was first **cancelled** by its 10-minute timeout while installing npm packages and Chromium (no test step reached; job 158600193173). Its re-run succeeded (job 158607464747).
  - `tc081-screens` is red by design (38 of 48, D-64). `backlog-sync` is skipped (push to main only).
