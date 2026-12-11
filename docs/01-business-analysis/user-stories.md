# User Stories & Acceptance Criteria

## EPIC A — Access
**US-01 Sign in** (FR-01) — M
As a user, I want to sign in with my email and password, so that I can access the system.
- Given an active user, When they enter correct credentials, Then they land on their home page (Admin → Dashboard, Viewer → Map).
- Given wrong credentials, When they submit, Then a generic "invalid email or password" message is shown.
- Given a deactivated user, When they submit correct credentials, Then sign-in is refused.

**US-02 Role permissions** (FR-02) — M
As the authority, I want Viewers to be unable to change data, so that the register stays reliable.
- Given a Viewer, Then no add/edit/delete or admin menu items are visible.
- Given a Viewer, When they call a write API directly, Then the server returns 403.

**US-03 Manage users** (FR-03) — M
As an Admin, I want to create and deactivate user accounts, so that only staff can access the system.
- Given the Admin, When they create a user with name, unique email, role and password, Then the user can sign in.
- Given an existing email, When creating a user, Then "email already used" is shown.
- Given the Admin, When they try to deactivate themselves or the last active admin, Then it is refused.

## EPIC B — Assets
**US-04 Register an asset** (FR-04, FR-05, FR-10, FR-11, FR-14) — M
As an Admin, I want to register an asset with its details, location and photo, so that it is in the inventory.
- Given the form, When name, category, status and location are filled and saved, Then the asset is created with the next `GA-nnnnnn` number and today's registration date.
- Given a missing required field, Then save is blocked and the field shows a message.
- Given a photo > 5 MB or not JPG/PNG/WebP, Then it is rejected with a message.

**US-05 Pick location on map** (FR-14, FR-15) — M
As an Admin, I want to click the map or use my GPS to set the location, so that it is accurate without typing coordinates.
- When I click the map, Then the marker moves there and lat/lng fields update.
- When I type valid lat/lng, Then the marker moves.
- When I tap "use my location" and allow it, Then the marker moves to my position.
- When the location is outside Saudi Arabia, Then save is blocked with "location must be inside Saudi Arabia".

**US-06 Duplicate warning** (FR-20) — M
As an Admin, I want to be warned about nearby assets of the same category, so that I don't register the same asset twice.
- Given an existing Street light at P, When I set a new Street light within 15 m of P, Then a warning lists it (number, name, distance) and highlights it on the map.
- Then I can either open the existing asset, or tick "this is a different asset" and save.
- Given a Tree within 15 m, When registering a Street light, Then no warning is shown.

**US-07 Edit an asset** (FR-06) — M
As an Admin, I want to update an asset's status and data, so that the register reflects reality.
- When I change the status and save, Then the new status shows on the list and map colour.
- Then asset number and registration date are not editable.

**US-08 Delete an asset** (FR-07) — M
As an Admin, I want to delete a wrong asset, so that the inventory is clean.
- When I click delete, Then a confirmation dialog names the asset; on confirm, it disappears from list, map and dashboard.

**US-09 Browse & view details** (FR-08, FR-09) — M
As any user, I want to browse a list and open an asset's details, so that I can find information.
- The list shows 20 per page, sortable by number, name, status and registration date.
- Details show all fields, photo and a mini-map.

## EPIC C — Categories
**US-10 Manage categories** (FR-12, FR-13) — M
As an Admin, I want to manage categories, so that assets are classified consistently.
- I can add a category with Arabic and English names (both required, unique).
- I can rename a category and assets show the new name.
- When I delete a category used by assets, Then it is refused with the number of assets using it.

## EPIC D — Map
**US-11 See all assets on the map** (FR-16, FR-17) — M
As any user, I want to see all assets on a map coloured by status, so that I understand the situation at a glance.
- With 10,000 assets, markers cluster and the map is usable within 3 s.
- A legend explains colours with text.

**US-12 Asset popup** (FR-18) — M
- When I select a marker, Then a popup shows thumbnail, number, name, category, status and a "details" link.

**US-13 Search & filter** (FR-19) — M
As any user, I want to search and filter, so that I find specific assets quickly.
- Typing part of a name or number filters results; selecting categories/statuses narrows them; map and list show the same result set; "clear" resets.

## EPIC E — Dashboard
**US-14 Indicators** (FR-21) — M
As an Admin, I want to see totals by category and status, so that I can monitor the inventory.
- Dashboard shows total, per-category and per-status counts matching the database.
- Clicking a count opens the list with that filter applied.

## EPIC F — Language
**US-15 Switch language** (FR-22) — M
As any user, I want to use Arabic or English, so that I work in my preferred language.
- Default is Arabic RTL; switching to English flips to LTR and translates all labels; the choice persists after reload.
