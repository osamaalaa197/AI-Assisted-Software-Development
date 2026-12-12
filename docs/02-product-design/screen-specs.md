# Screen Specifications (v1.0 · 2026-12-11 · **written after G2 — not yet approved**, see [approvals.md](../decisions/approvals.md#g2))
One section per screen: purpose, requirements, design rationale **with the alternatives considered**, and the five states every screen must handle. Visual tokens and components: [ui-spec.md](ui-spec.md). Requirement mapping: [screen-fr-matrix.md](screen-fr-matrix.md). Approved prototype: [approvals.md § G2](../decisions/approvals.md#g2).
States: **Empty** (no data) · **Loading** · **Error** (server/network) · **Validation** (user input invalid) · **Success** (action completed).

## SCR-01 Sign in
| | |
|---|---|
| Purpose · roles | Authenticate any user · all (anonymous) |
| Requirements | FR-01, FR-03, FR-32 · TC-001–TC-005, TC-063 |
| Rationale | Username + password only (Q46, no SSO Q48, no self sign-up Q44 / D-09); language switch available before sign-in because Arabic is default but some users read English (Q60) |
| Alternatives considered | Sign-up + "forgot password" links → rejected (Q44, Q47); e-mail login → rejected (C-02 username) |
| Empty | Fields empty, button enabled; focus on username |
| Loading | Button shows progress and is disabled to prevent double submit |
| Error | Network/server error → inline alert "try again"; no field cleared |
| Validation | Empty field → "This field is required"; wrong credentials or inactive user → one generic message (NFR-05) |
| Success | Redirect to Dashboard (DD-01) |

## SCR-02 Dashboard
| | |
|---|---|
| Purpose · roles | Overview of active assets · Admin, Viewer (Q32) |
| Requirements | FR-31, FR-33 · TC-061, TC-062 |
| Rationale | Landing page for both roles (DD-01); total with status bar + per-category bars answer "how many and how healthy" at a glance; every count drills down to the filtered asset list (one result set, Q40) |
| Alternatives considered | Map as landing page → rejected (counts orient faster; map is one click away); charts library pie charts → rejected (bars compare categories more accurately, no dependency) |
| Empty | Zero assets → counts show 0, message "No assets yet" + "Add asset" for Admin |
| Loading | Skeleton blocks in place of numbers |
| Error | "Couldn't load indicators" + Retry |
| Validation | n/a (read-only) |
| Success | Counts shown with "Updated hh:mm" (Q37) |

## SCR-03 Assets — Map view
| | |
|---|---|
| Purpose · roles | See filtered assets spatially · Admin, Viewer |
| Requirements | FR-23–FR-25, FR-27–FR-29, NFR-04 · TC-050–TC-053, TC-058 |
| Rationale | Map beside the result list on desktop, toggle on mobile (DD-02); status by shape + colour + legend (DD-03, NFR-10); clusters coloured by worst status (DD-05); filters shared with list and kept in URL (DD-06) |
| Alternatives considered | Separate map page with its own filters → rejected (Q40 one result set); colour-only markers → rejected (accessibility); category icons → not required (Q14) |
| Empty | No results → empty state in list + "Clear filters"; map stays centred on KSA |
| Loading | List skeleton; map shows previous markers until new ones arrive |
| Error | Tiles fail → notice on map; data fails → error + Retry in list |
| Validation | Date "to" before "from" → inline message on the date filter |
| Success | Markers + count of results; selecting a marker opens a popup (FR-25) |

## SCR-04 Assets — List view
| | |
|---|---|
| Purpose · roles | Browse and find assets as a table/cards · Admin, Viewer |
| Requirements | FR-27–FR-30, FR-33 · TC-054–TC-060 |
| Rationale | Table on desktop, cards on mobile (DD-02); 20 per page, newest first (A-05, Q42); removable filter chips show why results look as they do |
| Alternatives considered | Infinite scroll → rejected (harder to reference "page 3", harder for keyboard users); multiple sort options → not required (Q42) |
| Empty | "No assets match" + Clear filters |
| Loading | Table skeleton rows |
| Error | Error row + Retry |
| Validation | Same as SCR-03 filters |
| Success | Rows with asset number, name, category, status, date; pagination |

## SCR-05 Asset details
| | |
|---|---|
| Purpose · roles | Full record of one asset · Admin (with actions), Viewer (read-only) |
| Requirements | FR-15, FR-14 (delete action), FR-33 · TC-046, TC-049 |
| Rationale | All fields + photo + mini map on one page; actions hidden for Viewer (FR-02, principle 4) |
| Alternatives considered | Side drawer over the map → rejected (no shareable URL, cramped on mobile) |
| Empty | No photo → placeholder "No photo"; no notes → "—" |
| Loading | Skeleton |
| Error | Not found / archived → 404 page with link to assets (TC-048) |
| Validation | n/a |
| Success | After edit/save → toast "Asset AST-… saved" |

## SCR-06 Asset form (add / edit) with map picker
| | |
|---|---|
| Purpose · roles | Register or edit an asset · Admin |
| Requirements | FR-09–FR-13, FR-16, FR-20–FR-22 · TC-026–TC-039 |
| Rationale | Mobile-first form for field use (P-01); status as three large tiles; location by tapping the map + optional GPS (Q21), no manual coordinates; number and date read-only on edit (Q6) |
| Alternatives considered | Coordinates typed by hand → rejected (Q21); multi-step wizard → rejected (8 fields fit one screen; slower in the field) |
| Empty | New asset: status pre-selected "Good" (A-03); map centred on user/KSA with hint "Tap the asset location" |
| Loading | Save button disabled with progress; photo upload progress |
| Error | Server error → alert, data kept |
| Validation | Required fields, 100/1,000 limits with counters, photo type/size, location missing, outside KSA (ui-spec §6) — focus moves to first invalid field |
| Success | Toast with new asset number → details page |

## SCR-07 Delete confirmation dialog
| | |
|---|---|
| Purpose · roles | Confirm soft delete · Admin |
| Requirements | FR-14 · TC-046, TC-047 |
| Rationale | Names the asset number and name to prevent wrong deletes; wording says "delete" (users' term), archiving is internal (UF-04) |
| Alternatives considered | Undo toast instead of dialog → rejected (no restore UI, Q8) |
| Empty / Loading | Confirm button shows progress |
| Error | "Couldn't delete" + keep dialog open |
| Validation | n/a |
| Success | Toast + return to list; asset gone from list/map/dashboard |

## SCR-08 Proximity warning panel (inside SCR-06)
| | |
|---|---|
| Purpose · roles | Warn about same-category assets ≤ 10 m · Admin |
| Requirements | FR-26 · TC-040–TC-045 |
| Rationale | Inline amber panel under the map, nearby markers highlighted, never blocks saving (DD-04, Q30) |
| Alternatives considered | Blocking modal on save → rejected (Q30 warning only; the admin needs to see the map while deciding) |
| Empty | No nearby assets → small green note "No nearby assets of this category" |
| Loading | "Checking nearby assets…" |
| Error | Check failed → neutral note "Couldn't check nearby assets"; saving still allowed |
| Validation | n/a |
| Success | List of nearby assets with number, name, distance and "Open" link |

## SCR-09 Categories
| | |
|---|---|
| Purpose · roles | Manage categories · Admin |
| Requirements | FR-17–FR-19, FR-33 · TC-020–TC-025 |
| Rationale | Table with Arabic name, English name and asset count; delete disabled with reason when used (Q13) |
| Alternatives considered | Inline editing in the table → rejected (two required names per row are clearer in a dialog) |
| Empty | Only if all deleted: "No categories" + Add |
| Loading | Table skeleton |
| Error | Error + Retry |
| Validation | Both names required; duplicate name per language |
| Success | Toast; table updated |

## SCR-10 Users
| | |
|---|---|
| Purpose · roles | Manage accounts · Admin |
| Requirements | FR-04–FR-08 · TC-011–TC-019 |
| Rationale | Table with role and status; own row's role/deactivate disabled with hint (C-03); deactivate instead of delete (NFR-07) |
| Alternatives considered | Delete user → rejected (C-03) |
| Empty | Only the signed-in admin → table with one row |
| Loading | Table skeleton |
| Error | Error + Retry |
| Validation | Server rules shown: last active admin, self change |
| Success | Toast; status badge updated |

## SCR-11 User form / set password dialog
| | |
|---|---|
| Purpose · roles | Create/edit a user; set a password · Admin |
| Requirements | FR-04, FR-06, FR-07 · TC-011–TC-016 |
| Rationale | Dialog keeps the list context; password ≥ 8 (A-04) shown as help text |
| Alternatives considered | Separate page → rejected (few fields) |
| Empty | New user: role preselected Viewer (least privilege) |
| Loading | Save button progress |
| Error | Alert in dialog, data kept |
| Validation | Required fields, username taken (any letter case), password length |
| Success | Dialog closes, toast, list updated |

## Global states (all screens)
403 page (role not allowed) · 401 → sign-in with return URL · 404 page · offline/network error toast · language switch keeps the current page.
