# User Stories & Acceptance Criteria (v1.0)
| Version | Date | Status |
|---|---|---|
| 1.0 | 2026-12-11 | Approved at G1 (D-06) |
| 1.0.1 | 2026-12-12 | **Pending BO acceptance** — editorial: criteria numbered `AC-nn.k` and linked to test cases; OE-01/OE-02 marked optional (D-26). No criterion added, removed or changed |
Traced to [SRS v1.0](SRS.md). Every acceptance criterion has an ID (`AC-nn.k`) and the test cases that verify it (→ TC-nnn); `scripts/trace/check-coverage.py` checks that none is uncovered. All stories are **Must** unless marked.

## EPIC A — Access & users
**US-01 Sign in / out** (FR-01, FR-03)
As a user, I want to sign in with my username and password, so that I can use the system.
- **AC-01.1** Given an active user, When they enter the username in any letter case and the correct password, Then they are signed in and land on the Dashboard. → TC-001
- **AC-01.2** Given a correct username but a password with different letter case, Then sign-in fails with a generic "invalid username or password". → TC-002
- **AC-01.3** Given a deactivated user, Then sign-in fails. → TC-003
- **AC-01.4** Given a fresh installation, Then an initial admin account exists and can sign in. → TC-004
- **AC-01.5** When the user signs out, Then protected pages require sign-in again. → TC-005

**US-02 Permissions** (FR-02)
- **AC-02.1** Given a Viewer, Then add/edit/delete, Categories and Users menus are not shown. → TC-006
- **AC-02.2** Given a Viewer, When a write API is called directly, Then the server responds 403 and nothing changes. → TC-007

**US-03 Manage users** (FR-04 – FR-08)
As an Admin, I want to manage user accounts, so that each staff member has their own access.
- **AC-03.1** When I create a user with full name, unique username, role and password, Then they can sign in. → TC-011
- **AC-03.2** When the username already exists in any letter case, Then creation is refused ("username already used"). → TC-012
- **AC-03.3** I can edit a user's name, username and role; I can deactivate and reactivate them; there is no delete. → TC-013, TC-014
- **AC-03.4** I can set a new password for a user; the old password stops working. → TC-015
- **AC-03.5** I cannot deactivate myself or change my own role (controls disabled and server refuses). → TC-016, TC-017
- **AC-03.6** Given User X is signed in, When I deactivate X or change X's role, Then X's next protected request is refused or uses the new role. → TC-018, TC-019

## EPIC B — Assets
**US-04 Register an asset** (FR-09 – FR-11, FR-13, FR-21, FR-22)
As an Admin, I want to register an asset with its data, photo and location, so that it is in the inventory.
- **AC-04.1** Given name, category, status and a map location, When I save, Then the asset is created with the next `AST-nnnnnn` number and the current date-time as registration date. → TC-026
- **AC-04.2** Given any required field missing, Then saving is blocked and the field explains why. → TC-027, TC-039
- **AC-04.3** Given a name > 100 chars or notes > 1,000 chars, Then saving is blocked. → TC-028
- **AC-04.4** Given a photo that is not JPG/PNG or > 5 MB, Then it is rejected with a message. → TC-029, TC-030
- **AC-04.5** Given a name identical to another asset, Then saving is allowed. → TC-031
- **AC-04.6** When I click/tap the map, Then the marker moves there. → TC-036
- **AC-04.7** *(Optional OE-01, not part of acceptance)* When I tap "use my location" and allow it, Then the marker moves to my position. → TC-037
- **AC-04.8** Given a location outside Saudi Arabia, Then saving is refused with "location must be inside Saudi Arabia". → TC-038

**US-05 Proximity warning** (FR-26)
As an Admin, I want to be warned about nearby assets of the same category, so that I don't register one asset twice.
- **AC-05.1** Given an active Street light at P, When I place a new Street light ≤ 10 m from P, Then a warning lists it (number, name, distance) and highlights it on the map. → TC-040
- **AC-05.2** Then I can continue and save without giving a reason, or cancel. → TC-041
- **AC-05.3** Given an active Tree ≤ 10 m from P, When I place a Street light, Then no warning. → TC-042
- **AC-05.4** Given an archived Street light ≤ 10 m, Then no warning. → TC-043
- **AC-05.5** Given a Street light 11 m away, Then no warning. → TC-044
- **AC-05.6** When I edit an existing asset and change its location or category, Then the same check runs, excluding the asset itself. → TC-045

**US-06 Edit an asset** (FR-12, FR-13, FR-20)
- **AC-06.1** I can change name, category, status, location, photo (replace/remove) and notes; asset number and registration date are read-only. → TC-032, TC-034
- **AC-06.2** After changing status, the new status appears in the list, map and dashboard. → TC-033

**US-07 Delete (archive) an asset** (FR-14)
- **AC-07.1** When I click Delete, Then a confirmation names the asset; on confirm it disappears from list, map, search and dashboard. → TC-046
- **AC-07.2** Its asset number is never given to another asset. → TC-047, TC-048

**US-08 Asset details** (FR-15)
- **AC-08.1** Any user can open details: number, name, category, status, registration date (DD/MM/YYYY), notes, photo and a small map. → TC-049

**US-09 Camera capture** (FR-16) — Could · **Optional enhancement OE-02**, not part of system acceptance
- **AC-09.1** On a phone, the photo field offers taking a picture with the camera. → TC-035

## EPIC C — Categories
**US-10 Manage categories** (FR-17 – FR-19)
- **AC-10.1** I can add a category with Arabic and English names; both required. → TC-020
- **AC-10.2** A name that already exists in the same language is refused. → TC-021
- **AC-10.3** Renaming a category keeps its assets; they show the new name. → TC-022
- **AC-10.4** Deleting a category used by any asset (including archived) is refused with an explanation; an unused category can be deleted. → TC-023, TC-024
- **AC-10.5** A fresh installation has Street lights, Trees and Signboards. → TC-025

## EPIC D — Map
**US-11 Map overview** (FR-23, FR-24)
As any user, I want to see active assets on a map distinguished by status, so that I understand the situation at a glance.
- **AC-11.1** The map opens centred on Saudi Arabia showing active assets matching the current filters. → TC-050
- **AC-11.2** Each status has a distinct marker style plus a legend with text labels. → TC-051
- **AC-11.3** With 10,000 assets, the page opens in ≤ 3 s. → TC-053

**US-12 Asset on map** (FR-25)
- **AC-12.1** When I select a marker, Then I see number, name, category, status and photo thumbnail with a link to details. → TC-052

## EPIC E — Search & filter
**US-13 Search and filter** (FR-27 – FR-30)
As any user, I want to search and filter, so that I find assets quickly.
- **AC-13.1** Typing part of a name or number returns matching active assets. → TC-054
- **AC-13.2** Searching "اشارة" finds an asset named "إشارة"; "مدرسه" finds "مدرسة"; text with diacritics matches text without them. → TC-055, TC-056
- **AC-13.3** I can combine category, status and registration date from/to with the search text. → TC-057
- **AC-13.4** The list and the map show the same results; results are paginated, newest first. → TC-058, TC-059
- **AC-13.5** Results return in ≤ 2 s with 10,000 assets. → TC-060

## EPIC F — Dashboard
**US-14 Dashboard** (FR-31)
As any user, I want to see asset totals, so that I can monitor the inventory.
- **AC-14.1** I see total active assets, counts per category and per status; numbers match the database at the moment the page is opened; archived assets are excluded. → TC-061

## EPIC G — Language
**US-15 Language** (FR-32, FR-33)
- **AC-15.1** First visit is in Arabic (RTL). Switching to English flips to LTR and translates all labels; after reload the choice persists on this device. → TC-063
- **AC-15.2** Category names follow the UI language; dates show as DD/MM/YYYY in Riyadh time. → TC-064
