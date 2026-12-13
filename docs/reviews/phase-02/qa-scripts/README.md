# Prototype QA scripts (RV-AR-26)
The scripts behind `visual-qa-2026-12-12.md` and the 2026-12-13 fix checks, kept so the checks can be re-run.
- `reg.py` — loads every screen (AR/EN × proposals off/on × 1366/390 px = 72 screens) and fails on any page error.
- `uxtest.py` — checks for the first Arabic UX review fixes (bidi, plurals, focus, Arabic-Indic digits, dates, sheet, dialogs).
- `rr-fixes.py` — checks for the re-review fixes (keyboard photo picker, focus at pager edges and after dialogs, date input without "/", touch targets ≥ 44 px, titles, Riyadh time, no duplicate ids).
- `lstub6.js` — a minimal Leaflet stand-in so the page runs without network.

Run (Python + Playwright + Chromium): copy `../../../02-product-design/prototype/index.html` to `ux.html` next to the scripts, replace the two `unpkg.com` `<script>` tags with `<script src="lstub6.js"></script>`, set the file URL at the top of each script, then `python3 reg.py`. The independent reviewer's own scripts are in `../rereview-scripts/`.
Last run output: [run-2026-12-13.txt](run-2026-12-13.txt).
Limits: no real map tiles, real phone or screen reader (TC-071/TC-072 are manual in Phase 05).
