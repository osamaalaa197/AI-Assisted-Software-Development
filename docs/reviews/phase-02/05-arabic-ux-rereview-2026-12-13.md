# Arabic UX & Accessibility Reviewer (review-05) — scoped re-review (QR-07), Phase 02 prototype v1.4.3
Date 2026-12-13 · Reviewer context: independent sub-agent, fresh context, repository files only (no access to the authoring chat) · Commit reviewed: `ed37d0c` · Prototype SHA-256 `c69343f5f8026ab2f5361fb68bae677b8e8a4048f73c38f9fbfcee3d16646dd8` (same as approvals.md:49)
Scope: every finding of `docs/reviews/phase-02/05-arabic-ux-2026-12-12.md` (RV-AR-01…22), checked in `docs/02-product-design/prototype/index.html`, `ui-spec.md` (1.4.3 incl. §13), `screen-specs.md`, `design-system/tokens.json` and `docs/05-qa/test-cases.md`. The author's evidence `docs/reviews/phase-02/visual-qa-2026-12-12.md` was checked, not trusted. Skill: `.claude/skills/review-05-arabic-ux/SKILL.md`.

## Method and limits
- The prototype was copied to a scratch folder. The two unpkg `<script>` tags were replaced by the local Leaflet stub `lstub6.js`; the unpkg CSS and Google Fonts links were removed (no network). It ran headless in Chromium 1243 (Python Playwright) at 1366×900 and 390×844 (touch), **Arabic first, then English**, with `ga_lang=ar|en`, `ga_cr=0` (approved baseline) and browser time zone `America/New_York` (to expose device-time bugs). Scripts: `/home/claude/rr/out/rereview-scripts/t1.py…t7.py` (`h.py` helper). Screenshots (36): `/home/claude/rr/out/05-arabic-ux-rereview-shots/` named `<lang>-<width>-<screen>.png`. Page errors: 0 in every run.
- Keyboard checks used real key events (`keyboard.type/press`). A first run that used `fill()` + Tab on the date field showed focus loss; with real typing the date field keeps focus, so that result was discarded as a harness artefact.
- **Not verifiable offline** (unchanged from RV-AR-21): real Leaflet keyboard panning, tiles, markers/clusters, popup layout, IBM Plex Sans Arabic glyphs and diacritic clipping (AR-09), map overlay contrast, screen-reader output, real phone keyboards.

## Verdict: FAIL
Most of the defects are really fixed, and I confirmed this by running the prototype rather than trusting the author's record:
- user text and distances are isolated in `<bdi>`;
- the CLDR plurals are correct for 0/1/2/3–10/11–99/100+;
- Arabic-Indic and Persian digits are normalised in search and date fields;
- the date filter is DD/MM/YYYY text;
- component borders are 3.56:1;
- the mobile filter sheet moves focus in, traps Tab, closes on Esc and returns focus;
- dialogs submit on Enter and mark each field;
- category buttons have names;
- mobile uses cards;
- the asset form's location can be set by keyboard (Enter on the map, or the centre button), and a full registration works by keyboard only.

The skill's fail rule ("AR-12 fails on a core flow: register") is still triggered by a defect the first review missed. **The photo can't be chosen by keyboard at all** (RV-AR-23). Also open:
- focus still drops to `<body>` when the pager reaches its first or last page and after a category dialog saves (RV-AR-02 residue);
- touch targets below 44 px remain on core screens (RV-AR-10 residue);
- none of the fixed behaviours was turned into a test case (RV-AR-24);
- the mobile date field opens a keypad without "/" while the parser requires "/" (RV-AR-25).

## Status of earlier findings
| ID | Sev. | Status | Evidence (file:line, script output, screenshot) | Residual |
|---|---|---|---|---|
| RV-AR-01 | Blocker | **Closed** | `bd()` index.html:659. Used for names in cards, popups (:1004), the details title, the delete dialog (:1015), the proximity list with the distance in its own `<bdi>` (:1051), users and categories. EN proximity line renders correctly: `en-1366-proximity.png` (t4.py `prox_html`). Rule in ui-spec.md §13 (ui-spec.md:141 ff.) | — |
| RV-AR-02 | Blocker | **Partly closed** | `focusKey()` restore (index.html:736–758). Focus stays on the control after chip Space, select arrow, Map/List toggle, pager Next, date change (real typing) and search typing. It moves to `h1` when the control disappears (remove chip, Clear) (t3/t4.py, AR + EN) | **Major:** focus falls to `BODY` when Previous reaches page 1 or Next reaches the last page. The control still exists but is `disabled`, so `focus()` fails and the h1 fallback (:758) is not used. Focus also falls to `BODY` after saving the category dialog (t3.py `dlg_valid_enter.focus`). This contradicts ui-spec §13 "Focus" |
| RV-AR-03 | Blocker | **Partly closed** | Enter on `#pickmap` or the "Place marker at map centre" button places the marker; coordinates and the proximity result appear in `#loc-msg` (`aria-live=polite`) (index.html:1056–1057; t4.py `after_enter_map`). Keyboard-only registration reached `#/asset/<new id>` in AR and EN (t4.py `after_submit`). ui-spec §13 "Keyboard map" | Arrow-key panning relies on Leaflet (not verifiable with the stub). SCR-06 (screen-specs.md) and ui-spec §4 "Map picker" (ui-spec.md:48) still describe only tap and "Use my location". TC-071 not updated → RV-AR-24 (Minor here) |
| RV-AR-04 | Major | **Closed** | 390 px: focus moves to the sheet's Close button; 14 × Tab stay inside; Esc closes and focus returns to `#sheetBtn`; Apply returns focus to `#sheetBtn` with the count (t5.py; index.html:992–1003) | — |
| RV-AR-05 | Blocker | **Closed** | `--border-strong:#7D8B85` (index.html:16). Measured computed borders: input, select, textarea, unpressed chip 3.56:1 on white, 3.28:1 on `#F4F6F5` (t6.py). ui-spec.md:25; tokens.json | — |
| RV-AR-06 | Major | **Partly closed** | `Intl.PluralRules` (index.html:661–663). AR: لا توجد نتائج / نتيجة واحدة / نتيجتان / ٣ نتائج / ١١ نتيجة / ١٠٠ نتيجة; أصل واحد / أصلان / ٣ أصول / ١١ أصلًا / ١٠٠ أصل. EN: 1 result / 2 results (t1.py `plurals`). Used in the count, proximity and category in-use texts. ui-spec §13 Plurals; §6 `{n_assets}` (ui-spec.md:68) | TC-064 has no plural cases → RV-AR-24 |
| RV-AR-07 | Major | **Partly closed** | `norm()` maps ٠–٩ and ۰–۹ (index.html:649). `١٢` → ١٣ نتيجة (same as `12`); `AST-٠٠٠٠١٢` → نتيجة واحدة (t3.py `search`) | TC-055 has no digit case (test-cases.md:100) → RV-AR-24 |
| RV-AR-08 | Major | **Closed** | Cancel is `type="button"` (index.html:670). Enter on empty fields keeps the dialog open with per-field errors; Enter on valid fields saves (rows 3 → 4) (t3.py) | — |
| RV-AR-09 | Major | **Closed** | Text date fields, placeholder `يوم/شهر/سنة` / `DD/MM/YYYY`; `٠١/٠٣/٢٠٢٦` accepted, chip `من ٠١/٠٣/٢٠٢٦`; `31/02/2026` → `aria-invalid=true` + message linked by `aria-describedby` (index.html:984–990; t3.py) | New keypad issue → RV-AR-25 |
| RV-AR-10 | Major | **Partly closed** | Mobile `min-height:44px` for `.btn`, chips, segmented buttons, icon buttons (index.html:420–422). Copy 28 px, refresh, Map/List and chips now ≥ 44 px tall (t5.py) | **Major:** at 390 px, still below ui-spec.md:30 / §13 "≥ 44 × 44 px for every button": back link `A.back` 65×21 on details and form (core flows; index.html:93, :1008, :1021); language button 40×44; pager 40×44; category and user row actions 40×44; status tiles 40 px; inputs 42 px, select 40 px; dashboard status rows 320×43 (t5.py `small`). visual-qa-2026-12-12.md:19 "smallest button height 44 px" is true for height only |
| RV-AR-11 | Major | **Closed** | `aria-label="حذف: الأشجار"` etc. (index.html:1084); no unnamed buttons or links on any screen at 390 px (t5.py `noname` empty) | — |
| RV-AR-12 | Major | **Closed** | ui-spec.md:22–28 equals the prototype variables (index.html:15–17) and tokens.json (text `#1B2530`, muted `#56626D`, maint `#A35505`/`#FBEEDF`, borders `#7D8B85`). Badges measured 4.62 / 4.77 / 5.35:1 | — |
| RV-AR-13 | Major | **Partly closed** | Category, user and password dialogs: per-field errors, `aria-invalid`, `aria-describedby`, focus to the first invalid field (index.html:668, :1086–1089, :1105–1109; t3.py) | Minor: on the asset form, `#fn` and `#fcat` get no `aria-invalid` (t4.py `form_errors` → `null`; setErr :1071 toggles a class only). The photo error `#ep` is not referenced by any input (`aria-describedby` null) |
| RV-AR-14 | Minor | **Partly closed** | `aria-label`s localised (t1.py); `document.title` per screen (index.html:739); 404 explains and links back (t1.py) | Details, 404 and login reuse the previous title ("الأصول · …"; login keeps the last screen's title). EN dashboard bar label uses the Arabic comma: "Good 91، Needs maintenance 36…" (index.html:822). Prototype-only `file://` notice has English "Close" in the AR UI (index.html:699; Note) |
| RV-AR-15 | Minor | **Partly closed** | Viewer = `مستخدم الاستعراض` (index.html, glossary.md:16); in-use message follows ui-spec §6 | ui-spec.md:64 still "5 ميجابايت" with a Western digit (the prototype says ٥) |
| RV-AR-16 | Minor | **Closed** | Coordinates, English category names and usernames sit at the start edge in RTL: `ar-1366-details-dl.png`, `ar-1366-categories-table.png` | — |
| RV-AR-17 | Minor | **Closed** | Demo help text `dir="ltr"` (index.html:1037) | — |
| RV-AR-18 | Minor | **Closed** | Cards on mobile (`.cards` grid, table hidden; `ar-390-assets.png`); ui-spec.md:34 now documents the 5-item bar | — |
| RV-AR-19 | Minor | **Partly closed** | `fmtD` uses `timeZone:"Asia/Riyadh"` (index.html:651); distances one decimal (:652); mobile toast at the bottom (t5.py `toast_rect` 712–760 of 844) | "Updated hh:mm" still uses device time: `hm()` uses `getHours()` (index.html:818). Shown `٠٣:٣٤` / `03:34` with Riyadh at 11:34 (t7.py) |
| RV-AR-20 | Minor | **Closed** | Rows respond to Enter and Space and have `role="link"` (index.html:954, :963); sign-in empty-field validation (:780); `/` hint hidden in Arabic (:947) | — |
| RV-AR-21 | Note | **Open** | Still no online run (tiles, real Leaflet keyboard, font) in the repository; visual-qa-2026-12-12.md:25 lists the same limits | Reviewer with network · before v0.3 UX review |
| RV-AR-22 | Note | N/A (no action) | — | — |

**Counts (RV-AR-01…22):** Closed 11 · Partly closed 9 · Open 1 · Pending BO 0 · N/A 1.

## Checklist results (re-run)
| ID | Result | Evidence |
|---|---|---|
| AR-01 | ✅ | `["ar","rtl"]` / `["en","ltr"]`; pager arrows mirrored (`ar-390-assets.png`) |
| AR-02 | ✅ | RV-AR-01; `en-1366-proximity.png` |
| AR-03 | ✅ | Display per D-11; input digits normalised (RV-AR-07) |
| AR-04 | ✅ (Minor) | DD/MM/YYYY Riyadh in list/details; "Updated" in device time (RV-AR-19) |
| AR-05 | ✅ | Plurals (RV-AR-06) |
| AR-06 | ✅ (Minor) | RV-AR-14 residue |
| AR-07 | ✅ | FR-28 variants + digits through the search box |
| AR-08 | ✅ | Asset form + dialogs, field-level messages |
| AR-09 | Not verifiable offline | Ellipsis on long card names (`ar-390-assets.png`) needs the real font |
| AR-10 | ✅ | Arabic default on first visit; persists after reload |
| AR-11 | ✅ | Text ≥ 4.5:1, components 3.56:1, status shape + text |
| AR-12 | ❌ **core flow (register)** | Photo not keyboard-operable (RV-AR-23); focus loss at pager ends and after dialog save (RV-AR-02) |
| AR-13 | ⚠️ (Minor) | Asset form lacks `aria-invalid`; `#ep` not linked (RV-AR-13) |
| AR-14 | ❌ (Major) | Targets < 44 px (RV-AR-10); numeric keypad on date fields (RV-AR-25) |
| AR-15 | ✅ | Category names and lists follow the UI language |

## Findings (new in this re-review)
| ID | Severity | Finding | Evidence | Required action | Owner / due |
|---|---|---|---|---|---|
| RV-AR-23 | **Blocker** (AR-12 on the register core flow; NFR-10 "keyboard-operable forms") | **The photo cannot be chosen, taken or replaced by keyboard.** "Choose photo" and "Take photo" are `<label class="btn sm">` elements wrapping `<input type="file" hidden>`. The inputs are `display:none` and the labels are not focusable (`tabIndex -1`, no role). The form's Tab order goes name → category → status → notes → map → location buttons → Cancel → Save, and never reaches the photo (t4.py `form_tab_order`, `photo_inputs`, `photo_label_focusable`; AR and EN). Screen readers cannot reach it either. The first review did not report this. ui-spec §4 "Photo field" defines no keyboard behaviour, and T-17 builds the form from this prototype. | index.html:1029 (`<label class="btn sm">…<input type="file" … id="fph" hidden>`); ui-spec.md:50 | Use a real `<button>` that calls `input.click()`, or a visually hidden but focusable file input with a visible focus ring. Link `#ep` with `aria-describedby`. Add the rule to ui-spec §4/§13 and cover it in TC-071 | Product design (AI) · before G3 is sent |
| RV-AR-24 | Major | **None of the review-05 fixes became a test case**, although test cases are the "done" criteria (implementation-plan.md:32) and the original report asked for them. TC-055 has no Arabic-Indic/Persian digit case. TC-064 has no plural cases (1/2/3–10/11+). TC-071 is still "register using keyboard only; contrast ≥ 4.5:1 on text", with no keyboard map placement, no photo by keyboard and no 3:1 component contrast. No TC covers bidi isolation in mixed-script sentences, focus retention after filtering, the filter-sheet focus trap, Enter in dialogs, or the date-field format. TC-081 (visual conformance) cannot catch these behaviours. test-cases.md is still v1.1. | test-cases.md:2, :100, :117, :128; ui-spec §13 | Add or extend TCs (e.g. TC-055 digits, TC-064 plurals and bidi, TC-071 keyboard map, photo and 3:1, a new E2E for focus retention, sheet and dialog keys, date input) and assign them to T-04/T-17/T-18/T-24/T-33. Regenerate plan coverage | AI author · before G3 is sent |
| RV-AR-25 | Major (AR-14 "correct keyboards"; search flow on phones) | **The mobile date filter asks for a numeric keypad but requires "/".** The fields use `inputmode="numeric"`, and `dmyToIso` accepts only `d/m/yyyy`. On a numeric keypad, which offers digits only on iOS, the user cannot type "/", so the date range filter cannot be used on such phones. Not device-tested here (no real phone); it follows from the `inputmode` definition and the parser. | index.html:985 (regex `^(\d{1,2})\/(\d{1,2})\/(\d{4})$`), :986 (`inputmode="numeric"`) | Accept digits only (`ddmmyyyy`) and other separators (`-`, `.`, space), or drop `inputmode="numeric"`. Verify on an iPhone and an Android phone in the TC-072 run | Product design (AI) · before v0.4 (T-24) |
| RV-AR-26 | Minor | **The author's QA record overstates its evidence.** It claims 72 screens loaded with 0 errors, but the repository holds 3 screenshots (`evidence-after-fix/`) and no script or raw output. "Smallest button height on mobile 44 px" omits the 40 px widths and the 21 px back link. My runs agree with its other targeted checks (and found 0 page errors). | visual-qa-2026-12-12.md:2, :7, :19; evidence-after-fix/ (3 files) | Commit the QA script and its output (or a screenshot index) with any future visual-QA claim | AI author · with the next prototype change |
| RV-AR-27 | Minor | **Users table action buttons have identical names on every row** ("تعديل", "إيقاف", "كلمة المرور") with no user name, so a screen-reader list of buttons cannot tell the rows apart. The category buttons already do this correctly. | index.html:1100 (`aria-label="${t("edit")}"`); t1.py `#/users` labels | Use `تعديل: <name>` as for categories | Product design (AI) · before v0.2 (T-12) |

## Recomputed figures
- Contrast, measured from computed styles (t6.py): field, select, textarea and chip border `#7D8B85` = 3.56:1 on `#FFF`, 3.28:1 on `#F4F6F5`; badges Good 4.62, Maint 4.77, Out 5.35; white on primary 6.25. All agree with ui-spec.md:22–28.
- Plurals: 11 values × 2 forms × 2 languages checked (t1.py). All are correct CLDR categories.
- Search: `١٢` = `۱۲` = `12` → 13 results; `AST-٠٠٠٠١٢` → 1; `5` → 48 (unchanged from the first review).
- Focus after 10 keyboard actions on the search flow: 8 keep focus or move it to the heading, 2 lose it (pager at either end). Category dialog save: lost.
- Touch targets < 44 px at 390 px (AR, excluding the prototype bar): login 2, dashboard 5, assets list 5, details 3 (+1 prototype notice), form 8 (+1), categories 8, users 14. EN is the same. The first review counted 7 / 9 / 8 / 15 / 10 / 16 for dashboard, assets, details, form, categories and users.
- Screenshots: 36 (AR + EN × 1366 + 390, 7–9 screens each, plus zoomed proximity, details and category crops).

## Follow-ups created
None. The reviewer does not change the repository. Proposed: one fix task for RV-AR-23, the RV-AR-02/-10 residues and RV-AR-25, with ui-spec §4/§13 updated. A test-case update for RV-AR-24. Then a scoped re-review of these items only. Add a row to `docs/reviews/review-log.md` for this run. Because the prototype hash will change again, add a new post-G2 change row in approvals.md (QR-02).
