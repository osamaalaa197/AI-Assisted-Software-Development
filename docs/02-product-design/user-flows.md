# User Flows
| Version | Date | Status |
|---|---|---|
| 1.0 | 2026-12-11 | Recorded at G2 on 2026-12-11 (D-16, not relied on — D-37; G2 approval requested); content unchanged since approval; version header added 2026-12-12 |
One flow per Must feature that involves more than a single screen. Alternate and error paths included.

## UF-01 Sign in (FEAT-01)
```mermaid
flowchart LR
  A[Open app] --> B{Signed in?}
  B -- yes --> D[Dashboard]
  B -- no --> C[Sign-in form]
  C --> E{Valid & active?}
  E -- yes --> D
  E -- no --> F[Generic error: invalid username or password] --> C
```
Why a generic error: does not reveal whether a username exists (NFR-05).

## UF-02 Register an asset (FEAT-03, FEAT-07, FEAT-08)
```mermaid
flowchart TD
  A[Admin taps + Add asset] --> B[Form: name, category, status=Good, notes, photo]
  B --> C[Tap map · optional OE-01: 'Use my location']
  C --> D{Inside KSA?}
  D -- no --> E[Inline error under map; marker red outline] --> C
  D -- yes --> F[Proximity check: same category, active, ≤10 m]
  F -- none --> G[Green note: no nearby assets of this category]
  F -- found --> H[Amber panel lists nearby assets + distance, highlighted on map]
  H --> H1{Admin choice}
  H1 -- open existing --> X[Open asset details in new tab]
  H1 -- move marker --> C
  H1 -- continue --> G
  G --> I[Save]
  I --> J{Server validation}
  J -- errors --> K[Field errors shown, data kept] --> B
  J -- ok --> L[Toast 'Asset AST-000123 saved' → details page]
```
Why proximity runs on location change (not only on save): the admin sees the warning while still standing at the asset and can fix the location immediately (C-01, Q30). The check is re-run when the category changes because the rule is per-category.

## UF-03 Edit an asset (FEAT-03, FEAT-08)
Details → Edit → same form pre-filled; number and registration date shown read-only. Changing **location or category** re-runs the proximity check excluding this asset (C-01). Save → details.

## UF-04 Delete (archive) an asset (FEAT-04)
Details → Delete → dialog "Delete AST-000123 — Street light 12? It will be removed from lists, map and dashboard." → Confirm → toast → back to list. Why the wording says "delete" not "archive": users think in terms of deleting; the soft-delete is a data-integrity detail (Q8) not shown in the UI.

## UF-05 Find an asset (FEAT-09, FEAT-10)
```mermaid
flowchart LR
  A[Assets page] --> B[Type in search / pick filters]
  B --> C[Results update after 300 ms pause]
  C --> D{View}
  D -- Map --> E[Markers/clusters for results] --> F[Tap marker → popup] --> G[Details]
  D -- List --> H[Paginated table/cards newest first] --> G
  C -- no results --> I[Empty state + 'Clear filters']
```
Filters persist while switching between map and list (Q40) and are kept in the URL so a filtered view can be shared/bookmarked.

## UF-06 Manage categories (FEAT-06)
Categories → table (AR name, EN name, asset count) → Add/Edit dialog → validation (both required, unique per language) → Save. Delete enabled only when the count is 0; otherwise the button shows a tooltip "Used by N assets" and the server also refuses (Q13).

## UF-07 Manage users (FEAT-02)
Users → table (name, username, role, status) → Add/Edit dialog → Save. Row actions: Deactivate/Reactivate, Set password. For the signed-in admin's own row, role and deactivate controls are disabled with a hint (C-03). Server refuses any change leaving zero active admins (Q45).

## UF-08 Switch language (FEAT-12)
AR/EN toggle in the header → whole UI flips direction immediately → choice saved on the device (Q60).
