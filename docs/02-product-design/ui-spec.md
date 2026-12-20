# UI Specification & Design System
| Version | Date | Status |
|---|---|---|
| 1.4.6 | 2026-12-20 | §6: two SCR-02 screen texts (no assets yet; indicators could not load), with their Arabic wording — D-58 Q2 (T-14), approved by the AI Lead. Pending BO acceptance as editorial |
| 1.4.5 | 2026-12-20 | §6: message for a date that does not exist (SCR-04 date range, TC-057) — the prototype's text, added by D-55 (T-12). Clarification pending BO acceptance as editorial |
| 1.4.4 | 2026-12-14 | §6 messages for API codes the prototype has no text for (D-39). **Gate G2: approval requested** from the BO (D-37 — the earlier G2 record in D-16 is not relied on) |
| 1.4.3 | 2026-12-12 | 1.4.2 was recorded as G2 in D-16 (not relied on since D-37). 1.4.3 — corrects tokens, contrast figures and plural rules after the Arabic UX review (D-24) |
Applies to all screens in [screen-fr-matrix.md](screen-fr-matrix.md). Every choice lists **why**. The reusable parts (tokens, components, patterns, rules for the AI) are in the **[design system](design-system/README.md)**; this document explains the screens and the decisions.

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
| Primary | `#0B6E4F` (deep green) | Neutral public-sector feel; white text on it 6.25:1 (AA) |
| Surface / bg | `#FFFFFF` / `#F4F6F5` | Calm background so markers stand out |
| Text | `#1B2530` (15.5:1 / 14.3:1), muted `#56626D` (6.2:1 / 5.8:1) | ≥ 4.5:1 on both surfaces |
| Component borders | `#7D8B85` (3.6:1 on white); dark theme `#5E6C66` | WCAG 1.4.11 needs ≥ 3:1 for input and control outlines (fixed in v1.4.3; was `#BCC7C2` = 1.7:1) |
| Status — Good | `#1E7B34` green on tint `#E5F2E8` (4.6:1) · ● circle | Universal "OK" |
| Status — Needs maintenance | `#A35505` amber on tint `#FBEEDF` (4.8:1) · ▲ triangle | Warning convention (was `#B25E09`, 4.1:1 on its tint — below AA) |
| Status — Out of service | `#B3261E` red on tint `#F8E4E2` (5.4:1) · ■ square | Stop/critical convention |
| Radius / spacing | 8 px radius; 4-px spacing scale (4, 8, 12, 16, 24, 32) | Consistent rhythm |
| Tap target | ≥ 44 × 44 px | Field use with gloves/sun glare |

## 3. Layout
- **Desktop (≥ 1024 px):** top bar (logo, nav, language, user menu). Assets page = filter bar on top, then map (≈ 65%) beside a result list (≈ 35%), with a toggle to a full-width table.
- **Mobile (< 768 px):** compact header; bottom tab bar — viewer: Dashboard, Assets; admin: Dashboard, Assets, + Add, Categories, Users (five items, as approved in the prototype; a "More" menu is not needed at this size); Assets page shows Map **or** List with a segmented toggle; filters in a bottom sheet.
- Direction: `dir="rtl"` for Arabic, `dir="ltr"` for English; logical CSS properties (margin-inline-start) so one stylesheet serves both.

## 4. Components
| Component | Spec | States |
|---|---|---|
| Filter bar | Search input (name/number) · Category multi-select · Status chips (3) · Registered from/to date · Clear | Active filter count badge on mobile |
| Status badge | Shape icon + text in status colour on its tint token (§2; every pair ≥ 4.5:1) | — |
| Map marker | Shape per status, 28 px; selected = enlarged with white ring | default / selected / highlighted (proximity) |
| Cluster | Circle with count; colour = most severe status inside | Why: lets users spot problem areas at low zoom |
| Popup | Thumbnail (or category placeholder), number, name, category, status badge, "View details" | — |
| Asset card (mobile list) | Number · name · category · status badge · date | — |
| Table (desktop list) | Columns: Number, Name, Category, Status, Registered; 20 rows/page; default order newest first | loading skeleton / empty / error |
| Form field | Label above, required marker `*`, help text, inline error below in red with icon | default / focus / error / disabled |
| Map picker | Map 320 px tall (mobile) with centred hint "Tap the asset location"; **keyboard: Enter on the map (or the "Place marker at map centre" button) places the marker** (§13); "Use my location" button (optional OE-01); shows lat/lng read-only under map | no location / valid / outside KSA |
| Proximity panel | Amber panel under the map: "N assets of the same category within 10 m" + list (number, name, distance m, open link); nearby markers pulse on map | hidden / no-match note / match |
| Photo field | Drop zone / "Choose photo" (+ "Take photo" on mobile, FR-16), preview, Remove — **buttons, operable by keyboard (Enter/Space open the file chooser); after Remove focus goes to "Choose photo"; the error text is linked with `aria-describedby` and announced** | empty / uploading / preview / error |
| Dialog | Title, body, primary + secondary buttons; destructive primary in red | — |
| Toast | Bottom (mobile) / top-end (desktop), 4 s | success / error |

## 5. Screen states
Every data screen defines: **Loading** (skeletons), **Empty** (illustration + message + primary action for admin), **Error** (message + retry), **Forbidden** (403 page with link home).

## 6. Validation messages (bilingual)
| Rule | Arabic | English |
|---|---|---|
| Required | هذا الحقل مطلوب | This field is required |
| Name length | الحد الأقصى ١٠٠ حرف | Maximum 100 characters |
| Notes length | الحد الأقصى ١٬٠٠٠ حرف | Maximum 1,000 characters |
| Photo type | الصورة يجب أن تكون JPG أو PNG | Photo must be JPG or PNG |
| Photo size | حجم الصورة يجب ألا يتجاوز ٥ ميجابايت | Photo must not exceed 5 MB |
| Location missing | حدد موقع الأصل على الخريطة | Select the asset location on the map |
| Outside KSA | يجب أن يكون الموقع داخل المملكة العربية السعودية | Location must be inside Saudi Arabia |
| Category name taken | هذا الاسم مستخدم لتصنيف آخر | This name is already used by another category |
| Category in use | لا يمكن حذف التصنيف لارتباطه بـ {n_assets} | Cannot delete: used by {n_assets} |
| Username taken | اسم المستخدم مستخدم مسبقًا | Username already in use |
| Login failed | اسم المستخدم أو كلمة المرور غير صحيحة | Invalid username or password |
| Self-change | لا يمكنك تعديل دورك أو إيقاف حسابك | You cannot change your own role or deactivate yourself |
| Last admin | يجب وجود مدير نشط واحد على الأقل | At least one active admin is required |
| Photo dimensions (`PHOTO_DIMENSIONS`) | أبعاد الصورة كبيرة جدًا (الحد ٨٠٠٠ بكسل لكل ضلع) | Photo is too large (maximum 8,000 pixels per side) |
| Request too large (413) | الملف كبير جدًا ولا يمكن رفعه | The file is too large to upload |
| Changed by someone else (`CONFLICT`) | عدّل مستخدم آخر هذا الأصل بعد فتحه. أعد تحميل الصفحة لرؤية آخر نسخة ثم أعد التعديل | Someone else changed this asset after you opened it. Reload to see the latest version, then edit again |
| Too many attempts (429) | محاولات كثيرة. انتظر بضع دقائق ثم حاول مرة أخرى | Too many attempts. Wait a few minutes and try again |
| Invalid value (`INVALID_VALUE`, general) | القيمة المدخلة غير صحيحة | The value entered is not valid |
| Date does not exist (SCR-04 registration-date fields, client-side, e.g. `31/02/2026`) | اكتب التاريخ بالصيغة يوم/شهر/سنة | Enter the date as DD/MM/YYYY |
| Date range (`INVALID_VALUE` on `from`/`to`) | تاريخ البداية يجب أن يكون قبل تاريخ النهاية أو مساويًا له | The start date must be on or before the end date |
| Username format (`INVALID_VALUE` on username) | اسم المستخدم يقبل الحروف والأرقام و . _ - فقط، بدون مسافات | Username may contain letters, digits and . _ - only, without spaces |
| Invalid location (`INVALID_COORDINATE`) | إحداثيات الموقع غير صحيحة | The location coordinates are not valid |
| Network error (with Retry button) | تعذّر الاتصال بالخادم. تحقق من الاتصال ثم اضغط «إعادة المحاولة» | Could not reach the server. Check your connection, then select Retry |
| Retry button | إعادة المحاولة | Retry |
| Reload button (asset form, on CONFLICT) | إعادة التحميل | Reload |
| Unexpected error (500) | حدث خطأ غير متوقع. حاول مرة أخرى لاحقًا | Something went wrong. Try again later |
| Proximity count (asset form, SCR-08 heading) | {n} من نفس التصنيف على بعد ١٠ أمتار أو أقل | {n} assets of the same category within 10 m |
| Proximity checking (asset form, while the check runs) | جارٍ فحص الأصول المتقاربة… | Checking nearby assets… |
| Proximity check failed (asset form, saving still allowed) | تعذّر فحص الأصول المتقاربة | Couldn't check nearby assets |
| Proximity list capped (asset form, 20 closest shown) | عرض أقرب ٢٠ أصلًا | Showing the 20 closest |
| Proximity link opens a new tab (asset form, Open link) | يُفتح في علامة تبويب جديدة | opens in a new tab |
| Could not delete asset (SCR-07 dialog, other errors) | تعذر حذف الأصل. يرجى المحاولة مرة أخرى لاحقاً. | Could not delete asset. Please try again later. |
| Dashboard: no assets yet (SCR-02 empty state) | لا توجد أصول بعد | No assets yet |
| Dashboard: indicators could not load (SCR-02 error state, with Retry) | تعذّر تحميل المؤشرات | Couldn't load indicators |

Row added 2026-12-20 (T-11 Q3, D-57): the SCR-07 "Couldn't delete" message, texts given by the AI Lead; for BO acceptance as editorial.

Rows added 2026-12-14 (review-08 RV-TS-11, D-39) are a design decision of the AI Lead for codes the prototype has no text for; they get the same Arabic language check as the rest (review-04 scope at v0.4). `web/scripts/extract-strings` reads the prototype table **and** this table; a code without a message fails the build.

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
| Dashboard | Total with a stacked status bar plus status rows; category bars sorted by count; rows clickable = **optional OE-03** (drill-down, not required by Q33–Q35) | One glance answers "how many, and how healthy"; drill-down stays one click (FR-31) |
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

## 12. Prototype v1.4 (2026-12-11): analysis and map information layers (proposals)
The road-sign redesign (v1.3) was tried and **reverted at the participant's request**: the v1.2 visual design stays (D-15). v1.4 adds, on top of v1.2, two proposals requested by the participant: **CR-04** advanced dashboard analysis and **CR-05** map information layers (details, reasons and value in [change-requests.md](../decisions/change-requests.md)). Both are tagged "Proposal" and hidden when *Show proposals* is off.

| ID | Decision | Alternatives considered | Why |
|---|---|---|---|
| DD-13 | Map defaults: region summary + possible duplicates on, other layers off | All layers on; all off | First look answers "how many, how healthy, any duplicates" without clutter; detail layers are one click away |
| DD-14 | Status keeps its shape when markers are coloured by category | Replace status with category colour | Two facts readable at once; status stays never-colour-alone |
| DD-15 | Hot-spot grid in fixed screen-size squares (~52 px) at every zoom | Fixed km grid; hexagons | Readable at any zoom; simplest to compute and explain |
| DD-16 | Layer colours as hex in the map (green/amber/red ramp) | CSS variables | Leaflet writes SVG attributes, which cannot read CSS variables |
| DD-17 | One map panel (view, layers, legend) instead of three stacked controls; legend pinned at the panel bottom; "in view" summary moved above the map; file:// tile notice reduced to one dismissible line | Separate floating controls | Participant review: controls overlapped each other and the map; one panel keeps the map clear and the legend always visible |
| DD-18 | Legend is its own always-visible box with real marker samples (scaled markers, category colours, cluster sample); settings panel starts folded; region summaries are compact pins above their area, and at country zoom duplicates are counted inside them instead of separate badges | Legend inside the settings panel; large region cards | Participant review: legend symbols were missing and region cards covered markers and each other |

## 13. v1.4.3 corrections after the Arabic UX & accessibility review (D-24)
Defect fixes only; screens, flows and scope unchanged. Report: [phase-02/05-arabic-ux](../reviews/phase-02/05-arabic-ux-2026-12-12.md).

| Rule | Implementation |
|---|---|
| **Bidi isolation** | Every user-typed value (asset/category/user names, notes, usernames) is wrapped in `<bdi>`; numbers and coordinates are isolated too, so mixed Arabic/English never reorders the sentence (RV-AR-01, RV-AR-16) |
| **Plurals** | Counts use CLDR plural rules (`Intl.PluralRules`): Arabic zero/one/two/few/many/other, e.g. «نتيجة واحدة», «نتيجتان», «٥ نتائج», «١٦٤ نتيجة»; `{n_assets}` above means the pluralised phrase (RV-AR-06) |
| **Digits in input** | Search and date fields accept Arabic-Indic (٠–٩) and Persian digits and normalise them to Western digits before matching (RV-AR-07) |
| **Dates** | Date filters are text fields in **DD/MM/YYYY** (any digits), validated, not the browser's locale-dependent date picker; displayed dates are computed in **Asia/Riyadh** (RV-AR-09, RV-AR-19) |
| **Distances** | Always one decimal (e.g. «٣٫٢ م») (RV-AR-19) |
| **Focus** | After any re-render focus returns to the same control; when it no longer exists, to the page heading (RV-AR-02). A re-render caused by `change` while focus is moving (Tab/Shift+Tab out of a field) keeps focus on the **next** control; after "Remove photo", focus goes to "Choose photo" (RV-AR-28) |
| **Keyboard map** | Location map: arrows pan, **Enter** (or "Place marker at map centre") puts the marker at the centre; the marker can be moved with the arrows once focused (RV-AR-03) |
| **Sheets & dialogs** | Mobile filter sheet: focus moves in, Tab is trapped, Esc closes, focus returns to the Filters button. Dialogs: **Enter = primary action** (Save/Delete), Cancel is a plain button; errors appear under the field that has them, fields carry `required`, `aria-invalid`, `aria-describedby` (RV-AR-04, RV-AR-08, RV-AR-13) |
| **Touch targets** | ≥ 44 × 44 px on mobile for every button, chip, toggle and icon button (RV-AR-10) |
| **Labels** | Icon-only buttons and navigation landmarks have labels in the UI language; the browser tab title names the screen; 404 explains itself and offers a way back (RV-AR-11, RV-AR-14) |
| **Mobile list** | Assets list on phones uses the asset card (§4), not a cut-down table (RV-AR-18) |
| **GPS** | High accuracy requested; accuracy circle shown; if accuracy is worse than 10 m the user is told to drag the marker (RV-GIS-05) |
