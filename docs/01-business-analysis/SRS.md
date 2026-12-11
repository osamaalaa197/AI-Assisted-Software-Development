# GeoAssets — Software Requirements Specification (SRS)
Version 0.1 (draft for Gate G1) · 2026-12-11 · Source: [BRD](source/BRD.md)

## 1. Purpose & scope
GeoAssets is a bilingual web application for a Saudi public-utilities authority to register field assets with their location, photo and condition, view them on an interactive map, avoid duplicate registrations, and see simple indicators.

**In scope (v1):** authentication & two roles, user accounts, asset CRUD with photo, category management, interactive map (pick, view, colour by status, details, search/filter, nearby-duplicate warning), dashboard, Arabic/English, responsive UI.
**Out of scope (v1):** see §10.

## 2. Actors & permissions
| Capability | Admin | Viewer |
|---|---|---|
| Sign in / out | ✓ | ✓ |
| View assets list, details, map; search & filter | ✓ | ✓ |
| Add / edit / delete asset | ✓ | ✗ |
| Manage categories | ✓ | ✗ |
| View dashboard | ✓ | ✗ *(A-06)* |
| Manage user accounts | ✓ *(A-05)* | ✗ |

## 3. Business requirements
| ID | Requirement |
|---|---|
| BR-01 | Maintain one inventory of all field assets with their data and photo. |
| BR-02 | Know the exact geographic location of every asset and see them on a map. |
| BR-03 | Track each asset's condition (status). |
| BR-04 | Prevent registering the same physical asset more than once. |
| BR-05 | Give management a quick overview of asset counts. |
| BR-06 | Protect data with role-based access. |

## 4. Functional requirements
Priority: **M**ust / **S**hould / **C**ould.

### 4.1 Access & users
| ID | Requirement | Pri | BR |
|---|---|---|---|
| FR-01 | Users sign in with email and password and can sign out. Sessions expire after inactivity (A-13). No self-registration. | M | BR-06 |
| FR-02 | The system enforces the permission matrix in §2 on the server for every request; UI hides actions the user cannot perform. | M | BR-06 |
| FR-03 | Admin can create users (name, email, role, initial password), change role, activate/deactivate, and reset password. An admin cannot deactivate themselves. | M | BR-06 |

### 4.2 Assets
| ID | Requirement | Pri | BR |
|---|---|---|---|
| FR-04 | Admin can add an asset with: asset number, name, category, status, location, photo, notes. Required: name, category, status, location. | M | BR-01 |
| FR-05 | Asset number is generated automatically, unique and read-only, format `GA-000001` (A-02). | M | BR-01 |
| FR-06 | Admin can edit any asset field except asset number and registration date. | M | BR-01, BR-03 |
| FR-07 | Admin can delete an asset after an explicit confirmation; deletion is permanent and also removes the photo (A-07). | M | BR-01 |
| FR-08 | All users can open an asset's details page showing all fields, the photo, and a small map. | M | BR-01 |
| FR-09 | All users can see a paginated, sortable list/table of assets (number, name, category, status, registration date). | M | BR-01 |
| FR-10 | One optional photo per asset: JPG/PNG/WebP, ≤ 5 MB; admin can replace or remove it (A-03). | M | BR-01 |
| FR-11 | Registration date is set automatically by the server at creation and cannot be edited. | M | BR-01 |

### 4.3 Categories
| ID | Requirement | Pri | BR |
|---|---|---|---|
| FR-12 | Admin can add, rename and delete categories. Each has an Arabic and English name, both required and unique. A category in use by any asset cannot be deleted (A-07). | M | BR-01 |
| FR-13 | The system ships with seed categories: Street lights / أعمدة الإنارة, Trees / الأشجار, Signboards / اللوحات الإرشادية. | S | BR-01 |

### 4.4 Interactive map
| ID | Requirement | Pri | BR |
|---|---|---|---|
| FR-14 | When adding/editing an asset, admin sets the location by clicking the map or dragging the marker; latitude/longitude fields stay in sync and can be typed; on mobile, "use my location" fills the current GPS position. | M | BR-02 |
| FR-15 | Locations outside Saudi Arabia's bounding box (lat 16.0–32.5, lng 34.0–56.0) are rejected with a clear message (A-09). | S | BR-02 |
| FR-16 | A map page shows all assets (up to 10,000+) using marker clustering, centred on Saudi Arabia. | M | BR-02 |
| FR-17 | Markers are coloured by status (Good = green, Needs maintenance = amber, Out of service = red) with a legend. | M | BR-03 |
| FR-18 | Selecting a marker shows a popup with photo thumbnail, number, name, category, status and a link to details. | M | BR-02 |
| FR-19 | Users can search by asset number or name and filter by category and status; the same filters apply to the map and the list. | M | BR-02 |
| FR-20 | When the admin sets a location for a new or moved asset, the system lists existing assets **of the same category within 15 m** (A-04). The admin sees them on the map and must confirm "this is a different asset" to save, or cancel. | M | BR-04 |

### 4.5 Dashboard
| ID | Requirement | Pri | BR |
|---|---|---|---|
| FR-21 | Dashboard shows total assets, count per category, and count per status (with simple charts). Clicking a count opens the list filtered accordingly. | M | BR-05 |

### 4.6 Language
| ID | Requirement | Pri | BR |
|---|---|---|---|
| FR-22 | All UI text available in Arabic (RTL, default) and English (LTR); users switch language anytime and the choice is remembered. Category names display in the active language. | M | — |

## 5. Non-functional requirements
| ID | Category | Requirement |
|---|---|---|
| NFR-01 | Platform | Browser-based web application; no installation for end users. |
| NFR-02 | Localisation | Full RTL layout for Arabic; dates in Gregorian format; Western Arabic digits in data fields (A-08). |
| NFR-03 | Responsiveness | Usable from 360 px wide phones to desktops; latest two versions of Chrome, Edge, Safari, Firefox. |
| NFR-04 | Region | Map default view and validation are set for Saudi Arabia. Times in Asia/Riyadh. |
| NFR-05 | Capacity | 50 users (≈10 concurrent) and 10,000 assets without degradation; design headroom to 100,000. |
| NFR-06 | Performance | List/search API p95 < 500 ms; map renders all assets < 3 s on a typical 4G phone; nearby check < 300 ms. |
| NFR-07 | Usability | Add an asset in ≤ 1 minute; core tasks reachable within 2 clicks from the main navigation; clear validation messages in both languages. |
| NFR-08 | Security | Passwords hashed (bcrypt/argon2); HTTPS in production; server-side authorisation on every endpoint; input validation; uploads checked by type and size; protection against OWASP Top-10 (SQLi, XSS, CSRF). |
| NFR-09 | Data protection | Aligned with Saudi PDPL principles: minimum personal data (users only), access restricted by role, record who created/last updated each asset and when. |
| NFR-10 | Maintainability | Single deployable app, documented setup in ≤ 3 commands, automated tests for every FR. |
| NFR-11 | Accessibility | WCAG 2.1 AA contrast; status never conveyed by colour alone (legend + text). |

## 6. Data model
See [BRD-analysis §5](BRD-analysis.md#5-domain-model-draft). Asset fields: `asset_number` (auto, unique), `name` (1–150 chars), `category_id` (required), `status` (enum), `latitude`/`longitude` (decimal, 6 dp ≈ 0.1 m), `photo` (optional), `notes` (≤ 1,000 chars), `registered_at` (auto), audit fields.

## 7. Business rules
| ID | Rule |
|---|---|
| R-01 | Status ∈ {Good, Needs maintenance, Out of service}; default on create = Good. |
| R-02 | Asset number never reused, even after deletion. |
| R-03 | Duplicate check: same category within 15 m → warning requiring confirmation (not a hard block). |
| R-04 | Category in use cannot be deleted. |
| R-05 | Only active users can sign in. |
| R-06 | At least one active admin must always exist. |

## 8. Assumptions (pending BO confirmation)
See [`bo-queries.md`](../decisions/bo-queries.md) — A-02 … A-13 correspond to Q-02 … Q-13 proposed defaults.

## 9. Open questions
All in [`bo-queries.md`](../decisions/bo-queries.md).

## 10. Out of scope (v1)
Maintenance work orders / scheduling · bulk import/export (Excel/Shapefile) · line/polygon assets · offline mode · native mobile apps · notifications · SSO/national-ID login · full change-history per asset · multiple photos per asset · multi-organisation.
