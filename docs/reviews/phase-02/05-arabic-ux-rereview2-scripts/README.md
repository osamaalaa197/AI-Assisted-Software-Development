# review-05 scoped re-review 2 (2026-12-13) — reviewer's own scripts
Prototype `docs/02-product-design/prototype/index.html` v1.4.4, SHA-256 `bec0ebd6…51b8b`, snapshot 6117c9a.
1. `python3 prep.py <repo> <outdir>` builds `<outdir>/ux.html`: the two unpkg scripts -> `lstub6.js`, unpkg CSS and Google Fonts removed (no network).
2. `UX=<outdir>/ux.html python3 tN_*.py` (default `/home/claude/scratch/ux/ux.html`). Chromium 1243 headless, Python Playwright, device time zone America/New_York.
| Script | Checks | Output |
|---|---|---|
| t1_photo.py, t1b_enter.py, t1c_enter_diag.py | RV-AR-23/-13: Tab order, Enter/Space open the chooser, valid/invalid file, Remove, Take photo, focus ring, `#ep` linkage, `aria-invalid` | t1_photo.out, t1b_enter.out, t1c_enter_diag.out |
| t2_focus.py | RV-AR-02/-27: pager to both ends, category add/Esc/edit/delete dialogs, user dialogs, row button names | t2_focus.out |
| t3_misc.py | titles, duplicate ids, targets < 44 px at 390 px, sheet date formats, search digits, plurals, Riyadh time, EN bar label, 403 | t3_misc.out |
| t4_radio.py | status radio labels, dashboard rows, brand link; screenshots | t4_radio.out, *.png |
| t5_overflow.py (+ t5b/c/d diagnostics) | horizontal overflow at 390 px; `t5_overflow_v143.out` = same run on v1.4.3 (`ed37d0c`, from GitHub) | t5_overflow.out |
| t6_deskdate.py, t6b_datefocus.py | desktop date range by keyboard; focus after Tab / Enter / Shift+Tab; `_v143.out` = v1.4.3 | t6_*.out |
Note: `expect_file_chooser` in t1/t1b is racy in headless Chromium (EN 3/5); t1c registers the listener first and gets 8/8 — the prototype calls `input.click()` every time.
