# User Stories & Acceptance Criteria (v1.0)
| Version | Date | Status |
|---|---|---|
| 1.0 | 2026-12-11 | Approved at G1 (D-06) |
Traced to [SRS v1.0](SRS.md). All stories are **Must** unless marked.

## EPIC A — Access & users
**US-01 Sign in / out** (FR-01, FR-03)
As a user, I want to sign in with my username and password, so that I can use the system.
- Given an active user, When they enter the username in any letter case and the correct password, Then they are signed in and land on the Dashboard.
- Given a correct username but a password with different letter case, Then sign-in fails with a generic "invalid username or password".
- Given a deactivated user, Then sign-in fails.
- Given a fresh installation, Then an initial admin account exists and can sign in.
- When the user signs out, Then protected pages require sign-in again.

**US-02 Permissions** (FR-02)
- Given a Viewer, Then add/edit/delete, Categories and Users menus are not shown.
- Given a Viewer, When a write API is called directly, Then the server responds 403 and nothing changes.

**US-03 Manage users** (FR-04 – FR-08)
As an Admin, I want to manage user accounts, so that each staff member has their own access.
- When I create a user with full name, unique username, role and password, Then they can sign in.
- When the username already exists in any letter case, Then creation is refused ("username already used").
- I can edit a user's name, username and role; I can deactivate and reactivate them; there is no delete.
- I can set a new password for a user; the old password stops working.
- I cannot deactivate myself or change my own role (controls disabled and server refuses).
- Given User X is signed in, When I deactivate X or change X's role, Then X's next protected request is refused or uses the new role.

## EPIC B — Assets
**US-04 Register an asset** (FR-09 – FR-11, FR-13, FR-21, FR-22)
As an Admin, I want to register an asset with its data, photo and location, so that it is in the inventory.
- Given name, category, status and a map location, When I save, Then the asset is created with the next `AST-nnnnnn` number and the current date-time as registration date.
- Given any required field missing, Then saving is blocked and the field explains why.
- Given a name > 100 chars or notes > 1,000 chars, Then saving is blocked.
- Given a photo that is not JPG/PNG or > 5 MB, Then it is rejected with a message.
- Given a name identical to another asset, Then saving is allowed.
- When I click/tap the map, Then the marker moves there; When I tap "use my location" and allow it, Then the marker moves to my position.
- Given a location outside Saudi Arabia, Then saving is refused with "location must be inside Saudi Arabia".

**US-05 Proximity warning** (FR-26)
As an Admin, I want to be warned about nearby assets of the same category, so that I don't register one asset twice.
- Given an active Street light at P, When I place a new Street light ≤ 10 m from P, Then a warning lists it (number, name, distance) and highlights it on the map.
- Then I can continue and save without giving a reason, or cancel.
- Given an active Tree ≤ 10 m from P, When I place a Street light, Then no warning.
- Given an archived Street light ≤ 10 m, Then no warning.
- Given a Street light 11 m away, Then no warning.
- When I edit an existing asset and change its location or category, Then the same check runs, excluding the asset itself.

**US-06 Edit an asset** (FR-12, FR-13, FR-20)
- I can change name, category, status, location, photo (replace/remove) and notes; asset number and registration date are read-only.
- After changing status, the new status appears in the list, map and dashboard.

**US-07 Delete (archive) an asset** (FR-14)
- When I click Delete, Then a confirmation names the asset; on confirm it disappears from list, map, search and dashboard.
- Its asset number is never given to another asset.

**US-08 Asset details** (FR-15)
- Any user can open details: number, name, category, status, registration date (DD/MM/YYYY), notes, photo and a small map.

**US-09 Camera capture** (FR-16) — Could
- On a phone, the photo field offers taking a picture with the camera.

## EPIC C — Categories
**US-10 Manage categories** (FR-17 – FR-19)
- I can add a category with Arabic and English names; both required.
- A name that already exists in the same language is refused.
- Renaming a category keeps its assets; they show the new name.
- Deleting a category used by any asset (including archived) is refused with an explanation; an unused category can be deleted.
- A fresh installation has Street lights, Trees and Signboards.

## EPIC D — Map
**US-11 Map overview** (FR-23, FR-24)
As any user, I want to see active assets on a map distinguished by status, so that I understand the situation at a glance.
- The map opens centred on Saudi Arabia showing active assets matching the current filters.
- Each status has a distinct marker style plus a legend with text labels.
- With 10,000 assets, the page opens in ≤ 3 s.

**US-12 Asset on map** (FR-25)
- When I select a marker, Then I see number, name, category, status and photo thumbnail with a link to details.

## EPIC E — Search & filter
**US-13 Search and filter** (FR-27 – FR-30)
As any user, I want to search and filter, so that I find assets quickly.
- Typing part of a name or number returns matching active assets.
- Searching "اشارة" finds an asset named "إشارة"; "مدرسه" finds "مدرسة"; text with diacritics matches text without them.
- I can combine category, status and registration date from/to with the search text.
- The list and the map show the same results; results are paginated, newest first.
- Results return in ≤ 2 s with 10,000 assets.

## EPIC F — Dashboard
**US-14 Dashboard** (FR-31)
As any user, I want to see asset totals, so that I can monitor the inventory.
- I see total active assets, counts per category and per status; numbers match the database at the moment the page is opened; archived assets are excluded.

## EPIC G — Language
**US-15 Language** (FR-32, FR-33)
- First visit is in Arabic (RTL). Switching to English flips to LTR and translates all labels; after reload the choice persists on this device.
- Category names follow the UI language; dates show as DD/MM/YYYY in Riyadh time.
