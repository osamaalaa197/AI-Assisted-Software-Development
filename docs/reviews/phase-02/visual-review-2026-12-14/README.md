# Visual review pack — prototype v1.4.4 (for the G2 approval)
**2026-12-14 · D-37.** The BO accepted the usability, accessibility, Arabic and date fixes and asked to **complete the visual review and record the actual approval** without assuming a delegation ([BO 2026-12-14](../../../decisions/evidence/2026-12-14-bo-feedback-4.md)). This pack shows every baseline screen of the prototype as it stands, for that decision.

**Prototype:** `docs/02-product-design/prototype/index.html` v1.4.4 · SHA-256 `bec0ebd687389f018ed93c1c9b977c030d007a981d751b7357d9c86b91d51b8b` (approvals.md § G2). Proposals CR-01…05 hidden (future roadmap). Captured headless (Chromium), desktop 1366 px full page and phone 390 × 844 viewport, Arabic and English.

**Limits of this capture:** no network, so map tiles and the web font are not loaded (the map area shows a grey background and a note); the dashboard shows the "select a count" hint of OE-03, which the BO set as a future enhancement — it is not built in v1. The online Arabic UX review on v0.4 covers tiles and fonts (WORKFLOW).

| Screen | Desktop 1366 px | Phone 390 px |
|---|---|---|
| SCR-01 Sign in | [AR 1366](01-login-ar-1366.jpg) · [EN 1366](01-login-en-1366.jpg) | [AR 390](01-login-ar-390.jpg) · [EN 390](01-login-en-390.jpg) |
| SCR-02 Dashboard | [AR 1366](02-dashboard-ar-1366.jpg) · [EN 1366](02-dashboard-en-1366.jpg) | [AR 390](02-dashboard-ar-390.jpg) · [EN 390](02-dashboard-en-390.jpg) |
| SCR-03 Assets — map | [AR 1366](03-assets-map-ar-1366.jpg) · [EN 1366](03-assets-map-en-1366.jpg) | [AR 390](03-assets-map-ar-390.jpg) · [EN 390](03-assets-map-en-390.jpg) |
| SCR-04 Assets — list | [AR 1366](04-assets-list-ar-1366.jpg) · [EN 1366](04-assets-list-en-1366.jpg) | [AR 390](04-assets-list-ar-390.jpg) · [EN 390](04-assets-list-en-390.jpg) |
| SCR-05 Asset details | [AR 1366](05-details-ar-1366.jpg) · [EN 1366](05-details-en-1366.jpg) | [AR 390](05-details-ar-390.jpg) · [EN 390](05-details-en-390.jpg) |
| SCR-06 Asset form (new) + SCR-08 panel area | [AR 1366](06-new-ar-1366.jpg) · [EN 1366](06-new-en-1366.jpg) | [AR 390](06-new-ar-390.jpg) · [EN 390](06-new-en-390.jpg) |
| SCR-06 Asset form (edit) | [AR 1366](07-edit-ar-1366.jpg) · [EN 1366](07-edit-en-1366.jpg) | [AR 390](07-edit-ar-390.jpg) · [EN 390](07-edit-en-390.jpg) |
| SCR-09 Categories | [AR 1366](09-categories-ar-1366.jpg) · [EN 1366](09-categories-en-1366.jpg) | [AR 390](09-categories-ar-390.jpg) · [EN 390](09-categories-en-390.jpg) |
| SCR-10 Users | [AR 1366](10-users-ar-1366.jpg) · [EN 1366](10-users-en-1366.jpg) | [AR 390](10-users-ar-390.jpg) · [EN 390](10-users-en-390.jpg) |
| SCR-07 Delete confirmation dialog | [AR 1366](08-delete-dialog-ar-1366.jpg) · [EN 1366](08-delete-dialog-en-1366.jpg) | [AR 390](08-delete-dialog-ar-390.jpg) · [EN 390](08-delete-dialog-en-390.jpg) |
| SCR-11 User form dialog (add user, with password) | [AR 1366](13-user-form-ar-1366.jpg) · [EN 1366](13-user-form-en-1366.jpg) | [AR 390](13-user-form-ar-390.jpg) · [EN 390](13-user-form-en-390.jpg) |
| 403 page (viewer opens an admin page) | [AR 1366](15-forbidden-ar-1366.jpg) · [EN 1366](15-forbidden-en-1366.jpg) | [AR 390](15-forbidden-ar-390.jpg) · [EN 390](15-forbidden-en-390.jpg) |
| 404 page | [AR 1366](12-not-found-ar-1366.jpg) · [EN 1366](12-not-found-en-1366.jpg) | [AR 390](12-not-found-ar-390.jpg) · [EN 390](12-not-found-en-390.jpg) |

**Live map, added 2026-12-17 (BO message 5, D-41):** captured by the AI Lead from prototype v1.4.5 in a browser with internet, proposals (CR) **off**, so only the baseline submitted for G2 is shown.

| Screen | Arabic | English |
|---|---|---|
| SCR-03 Map (whole Kingdom, clusters, legend) | [AR](16-map-live-ar.png) | [EN](16-map-live-en.png) |
| SCR-08 Proximity warning (street light within 10 m, in the form) | [AR](17-proximity-warning-ar.png) | [EN](17-proximity-warning-en.png) |
| Map popup (asset details on the map) | [AR](18-map-popup-ar.png) | [EN](18-map-popup-en.png) |
| SCR-02 Dashboard v1.4.5 (no drill-down, no "click a count" note) | [AR](19-dashboard-v145-ar.png) | [EN](19-dashboard-v145-en.png) |

**Boundary in the prototype:** the prototype checks "inside KSA" with a simple rectangle, and its demo hint says "tap the sea … to see the boundary error". The real rule is the BO's decision of 2026-12-14 (A-02 revised, ADR-008 v3.1): the approved extent **including the Kingdom's waters**, so a point at sea inside that extent is accepted. The hint shows only how the error looks; the rule itself is built and tested in T-02/T-08 (TC-038, TC-085). The prototype is not changed, so its hash stays the same.

## What changed since the G2 baseline (`b963b5b0…`)
Defect fixes only — no screen, flow or scope change: keyboard photo picker, focus kept at pager edges and after dialogs, `aria-invalid`, 44 px touch targets, unique ids, more date formats, Riyadh time, page titles (D-24, D-33). Details: approvals.md § G2 and ui-spec §13.

## Decision requested (G3-review §7)
| Decision | BO |
|---|---|
| G2 approved for the baseline design at prototype v1.4.4 (this hash) | ☐ approved · ☐ changes requested |
