# UI Specification & Design System
Applies to all screens in [screen-fr-matrix.md](screen-fr-matrix.md). Every choice lists **why**.

## 1. Design principles
| # | Principle | Why |
|---|---|---|
| 1 | **Map and list are one result set** | Q40: filters apply to both; users switch views without losing context |
| 2 | **Mobile-first forms, desktop-first tables** | P-01 registers assets in the field; P-02 browses at a desk |
| 3 | **Warn, don't block** | Q30/Q31: proximity is a warning; only hard rules (KSA boundary, required fields) block |
| 4 | **Hide what you can't use** | FR-02: Viewers never see admin actions; less clutter than disabled buttons |
| 5 | **RTL-first** | Arabic is the default (Q60); designing RTL first avoids mirrored-layout bugs |
| 6 | **Status is never colour alone** | NFR-10 / WCAG: shape + colour + text label |

## 2. Design tokens
| Token | Value | Why |
|---|---|---|
| Font | **IBM Plex Sans Arabic** (one family for AR and EN) | Free (OFL), designed for Arabic+Latin pairing, consistent metrics in both directions |
| Base size | 16 px body, 14 px table, 24/20/18 px headings | Readable on phones; tables need density |
| Primary | `#0B6E4F` (deep green) | Neutral public-sector feel; AA contrast with white text (6.6:1) |
| Surface / bg | `#FFFFFF` / `#F5F7F6` | Calm background so markers stand out |
| Text | `#1F2933`, muted `#5F6B76` | ≥ 4.5:1 on both surfaces |
| Status — Good | `#1E7B34` green · ● circle | Universal "OK" |
| Status — Needs maintenance | `#B25E09` amber · ▲ triangle | Warning convention |
| Status — Out of service | `#B3261E` red · ■ square | Stop/critical convention |
| Radius / spacing | 8 px radius; 4-px spacing scale (4, 8, 12, 16, 24, 32) | Consistent rhythm |
| Tap target | ≥ 44 × 44 px | Field use with gloves/sun glare |

## 3. Layout
- **Desktop (≥ 1024 px):** top bar (logo, nav, language, user menu). Assets page = filter bar on top, then map (≈ 65%) beside a result list (≈ 35%), with a toggle to a full-width table.
- **Mobile (< 768 px):** compact header; bottom tab bar (Dashboard, Assets, + Add (admin), More); Assets page shows Map **or** List with a segmented toggle; filters in a bottom sheet.
- Direction: `dir="rtl"` for Arabic, `dir="ltr"` for English; logical CSS properties (margin-inline-start) so one stylesheet serves both.

## 4. Components
| Component | Spec | States |
|---|---|---|
| Filter bar | Search input (name/number) · Category multi-select · Status chips (3) · Registered from/to date · Clear | Active filter count badge on mobile |
| Status badge | Shape icon + text in status colour on 10% tint | — |
| Map marker | Shape per status, 28 px; selected = enlarged with white ring | default / selected / highlighted (proximity) |
| Cluster | Circle with count; colour = most severe status inside | Why: lets users spot problem areas at low zoom |
| Popup | Thumbnail (or category placeholder), number, name, category, status badge, "View details" | — |
| Asset card (mobile list) | Number · name · category · status badge · date | — |
| Table (desktop list) | Columns: Number, Name, Category, Status, Registered; 20 rows/page; default order newest first | loading skeleton / empty / error |
| Form field | Label above, required marker `*`, help text, inline error below in red with icon | default / focus / error / disabled |
| Map picker | Map 320 px tall (mobile) with centred hint "Tap the asset location"; "Use my location" button; shows lat/lng read-only under map | no location / valid / outside KSA |
| Proximity panel | Amber panel under the map: "N assets of the same category within 10 m" + list (number, name, distance m, open link); nearby markers pulse on map | hidden / no-match note / match |
| Photo field | Drop zone / "Choose photo" (+ "Take photo" on mobile, FR-16), preview, Remove | empty / uploading / preview / error |
| Dialog | Title, body, primary + secondary buttons; destructive primary in red | — |
| Toast | Bottom (mobile) / top-end (desktop), 4 s | success / error |

## 5. Screen states
Every data screen defines: **Loading** (skeletons), **Empty** (illustration + message + primary action for admin), **Error** (message + retry), **Forbidden** (403 page with link home).

## 6. Validation messages (bilingual)
| Rule | Arabic | English |
|---|---|---|
| Required | هذا الحقل مطلوب | This field is required |
| Name length | الحد الأقصى 100 حرف | Maximum 100 characters |
| Notes length | الحد الأقصى 1,000 حرف | Maximum 1,000 characters |
| Photo type | الصورة يجب أن تكون JPG أو PNG | Photo must be JPG or PNG |
| Photo size | حجم الصورة يجب ألا يتجاوز 5 ميجابايت | Photo must not exceed 5 MB |
| Location missing | حدد موقع الأصل على الخريطة | Select the asset location on the map |
| Outside KSA | يجب أن يكون الموقع داخل المملكة العربية السعودية | Location must be inside Saudi Arabia |
| Category name taken | هذا الاسم مستخدم لتصنيف آخر | This name is already used by another category |
| Category in use | لا يمكن حذف التصنيف لارتباطه بـ {n} أصل | Cannot delete: used by {n} assets |
| Username taken | اسم المستخدم مستخدم مسبقًا | Username already in use |
| Login failed | اسم المستخدم أو كلمة المرور غير صحيحة | Invalid username or password |
| Self-change | لا يمكنك تعديل دورك أو إيقاف حسابك | You cannot change your own role or deactivate yourself |
| Last admin | يجب وجود مدير نشط واحد على الأقل | At least one active admin is required |

## 7. Formatting
Dates `DD/MM/YYYY` in Riyadh time (Q62). **Digits follow the UI language (D-11):** the Arabic UI shows Arabic-Indic digits (١٢٣) in counts, dates, pagination, distances, counters and messages; the English UI shows Western digits (123). Asset numbers (`AST-000123`) and coordinates stay in Latin digits in both languages because they are identifiers that people copy, search and share. Text that users type (asset names, notes) is shown exactly as entered. Distances in metres, 1 decimal.

## 8. Accessibility
WCAG 2.1 AA contrast; all controls keyboard reachable with visible focus ring; form errors linked with `aria-describedby`; map has list alternative (list view) for screen-reader users; `lang` and `dir` set on `<html>`.

## 9. Design decisions log
| ID | Decision | Alternatives considered | Why |
|---|---|---|---|
| DD-01 | Dashboard is the landing page for both roles | Map as landing | Q32 gives both roles the dashboard; counts give immediate orientation, map is one click away |
| DD-02 | Map + list side-by-side on desktop, toggle on mobile | Separate pages | Q40 one result set; screen space differs |
| DD-03 | Shapes + colours per status | Colour only; category icons | Accessibility; Q14 says icons per category are not required, so status (the BO's key visual need, Q23) gets the shape |
| DD-04 | Proximity panel inline, not a modal | Blocking modal on save | Q30 "warning without blocking"; inline keeps the map visible to compare |
| DD-05 | Clusters coloured by worst status | Neutral clusters | Users spot maintenance hot-spots without zooming |
| DD-06 | Filters stored in URL | Local state only | Shareable views; back button works |
| DD-07 | One font family for AR/EN | Separate fonts | Visual consistency; fewer downloads |

## 10. Prototype polish pass (v1.1, 2026-12-11)
Done with the `impeccable` design skill (polish mode, Operate surface: precision over decoration). The look and every screen and flow stay the same; only quality improved.

| Area | Change | Why |
|---|---|---|
| Icons | Emoji and Unicode glyphs replaced by one SVG icon set (24 px grid, 1.8 stroke); directional icons mirror in RTL | Consistent, crisp at any size, correct in both directions |
| Sign in | Split layout with a brand panel (desktop) and a clean form; error shown as an inline alert | Client-facing first impression; error is visible without shifting the layout |
| Header | Icons in navigation, underline for the active page, user avatar with name and role, sign-out icon | Faster scanning; users always see who they are signed in as |
| Dashboard | Total with a stacked status bar plus status rows; category bars sorted by count; every row is clickable | One glance answers "how many, and how healthy"; drill-down stays one click (FR-31) |
| Filters | One toolbar: search with icon, category, status chips (pressed state), date range behind a toggle; mobile gets a "Filters" bottom sheet with an active-count badge | Less clutter; the date range is used least, so it is one click away; thumb-friendly on phones |
| Map/list | Results list beside the map with a selected state; map fits the results; legend placed to match reading direction | The list and the map stay in sync (Q40) |
| Asset form | Status as three large choice tiles; character counters; photo drop area with preview, remove and "Take photo" on mobile (FR-16); map hint overlay; errors focus the first invalid field | Fewer mistakes in the field; meets the validation rules in §6 |
| Proximity | Warning and success notes with icons, localised distance, "Open" link with an external-link icon | The warning is clear but does not block saving (Q30) |
| States | 403 page, empty state that suggests how to recover, toasts with icons, native `<dialog>` for confirmations | Complete states as required in §5 |
| Browser details | Brand-coloured text selection, focus rings and scrollbars; tabular numbers for IDs, counts and dates; reduced-motion support | Small details that make the app feel finished, and better accessibility |

## 11. Prototype v1.2 (2026-12-11): usability pass + proposals
Requested by the participant: make the prototype more user friendly, add insights and a "multi-dimensional" view. Approved scope is unchanged; anything above it is a change request in [change-requests.md](../decisions/change-requests.md) and is tagged **Proposal · CR-nn** in the UI. The prototype bar switch **Show proposals** hides all CRs to show the approved baseline only.

| Area | Change | Type | Why |
|---|---|---|---|
| Assets | Active filters as removable chips; `/` shortcut to search | In scope | Q40, Q38: understand and adjust the result set quickly |
| Dashboard | "Updated hh:mm" + refresh | In scope | Q37 made visible |
| Details | Copy asset number | In scope | Q1/Q2: numbers are shared verbatim |
| Theme | Light / dark mode, follows the device, remembered | CR-01 | Low-light comfort; tokens in §2 get dark values; contrast kept ≥ 4.5:1 |
| Dashboard | Explorer (region · category · period), KPI tiles, category × status matrix, monthly trend by status, regions, 4 rule-based insights; every element drills down to the filtered list + map | CR-02 | Answers *where* and *what first*, not only *how many* |
| Maps | Streets / satellite on all maps; markers / density on the assets map | CR-03 | Precise placement; spot problem hot-spots |
| Mock data | 160 assets in 5 cities / 4 regions | Prototype | Gives the multi-dimensional views realistic variety |

### New design decisions
| ID | Decision | Alternatives considered | Why |
|---|---|---|---|
| DD-08 | Proposals visually separated (purple dashed tag + dashed panel border) and switchable | Separate prototype file | BO compares baseline vs proposals in one place; nothing unapproved looks "final" |
| DD-09 | Dark street map by CSS filter on the same tiles | Second dark tile provider | No new provider, key or licence (Q71) |
| DD-10 | Heat layer written in-house (canvas) | leaflet.heat plugin | One less dependency (CLAUDE.md simplicity rule) |
| DD-11 | Region derived from location, not a form field | New "region" field | No extra data entry; consistent with Q3 required fields |
| DD-12 | Insights are fixed, explainable rules | AI-generated text | Predictable, testable, no external service |

## 12. Visual redesign v1.3 (2026-12-11): from "AI-looking" to a designed world
**Why:** the participant felt v1.2 looked machine-made (white cards, soft shadows, one green accent on grey, big-number tiles). Redesigned with the **impeccable** skill (pbakaus/impeccable v4.13.8, Operate mode, redesign = replacement world) and the copy-tells list from **taste-skill** (Leonxlnx/taste-skill 2.5.1). taste-skill's page rules target marketing sites, so only its copy checks were used.

**Process followed (impeccable):** product questions → `PRODUCT.md` → seven candidate worlds from the audience's own world → three directions (road signs, municipal plan sheet, standard gov platform as the comparison) → participant chose **road signs** → direction contract (`.impeccable/surfaces/prototype.md`) → build → review against the craft floor → `DESIGN.md`. The skill's helper scripts were not run (blocked by a safety check in the AI session), so the direction roll was done by hand and recorded as `seed: none (unavailable)`.

| Area | v1.2 | v1.3 | Why |
|---|---|---|---|
| Shell | white header, green accents | sign-green band with white inner keyline | Committed shell colour; recognisable product, Saudi public-sector register |
| Type | IBM Plex Sans Arabic | Readex Pro | Plex is on impeccable's over-used list; Readex is built for legibility (sunlight, signage) |
| Asset number | plain text | green plate with keyline (outlined in lists) | The one signature move; numbers are what staff read out and copy |
| Status | flat CSS dot/triangle/square in pills | sign shapes with outlines/inner rings, square badges | Reads in sunlight; matches road-sign vocabulary |
| Dashboard | big-number tile + KPI strip of 4 tiles | guide-sign panel: total and statuses as destination lines; CR lines continue below a rule | Removes the "hero metric" and "stat strip" templates |
| Insights | tinted icon tiles | ruled list with inline icons | Icon tiles are a template tell |
| Clusters | coloured circles | sign plates with worst-status corner glyph | Same signature move on the map (DD-05 meaning kept) |
| Sign-in | decorative curves and a marketing tagline | guide-sign panel: Arabic name above English, three statuses explained | No decoration; the panel teaches the status shapes |
| Depth | soft shadows on panels | flat, 1px rules; small shadows only on floating layers | Operate mode; less SaaS |
| Proposals | purple dashed tags and dashed panels | information-sign blue tag only | Quieter; stays clearly separate from the baseline |
| Copy | ▲▼ glyphs, em dashes, a tagline | plain words, authored icons | taste-skill copy tells |

**Design decisions added:** DD-13 road-sign world (alternatives: municipal plan sheet, standard gov platform). DD-14 Readex Pro replaces IBM Plex Sans Arabic (DD-07 one-family rule kept). DD-15 asset plate as signature, outlined in dense lists. DD-08 updated: proposals marked by a blue tag only. Section 2 tokens are superseded by `DESIGN.md` at the repo root.
