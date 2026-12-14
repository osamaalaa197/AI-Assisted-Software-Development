# Change Requests (proposals beyond the approved scope)

Scope after Gate G1 is the approved SRS v1.0. Anything above it is a **change request (CR)**: designed and shown in the prototype so the BO can judge it, but **not built** unless the BO approves it (WORKFLOW.md → Change control; BO note: rejected ideas stay as future proposals).

In the prototype every CR is marked with a purple dashed **"Proposal · CR-nn"** tag. The prototype bar has a **Show proposals** switch: off = approved baseline only, on = baseline + CRs (CR-01…05).

**Status rule:** the BO decided on 2026-12-14 (D-37) that CR-01…05 are **Future roadmap**: valued, not part of the current mandatory scope. Each CR is not part of the approved scope (G1/G2), not counted in the baseline plan, and not built. Possible final statuses: Approved · Rejected · Deferred (future backlog).

| CR | Title | Status | Requested by | Date |
|---|---|---|---|---|
| CR-01 | Light / dark mode | **Future roadmap** (BO 2026-12-14, D-37) — not in current scope | Participant (Osama) | 2026-12-11 |
| CR-02 | Multi-dimensional dashboard explorer and automatic insights | **Future roadmap** (BO 2026-12-14, D-37) — not in current scope | Participant (Osama) | 2026-12-11 |
| CR-03 | Map view modes: satellite basemap and density (heat) layer | **Future roadmap** (BO 2026-12-14, D-37) — not in current scope | Participant (Osama) | 2026-12-11 |
| CR-04 | Advanced dashboard analysis: hot-spots, possible duplicates, region × category, data completeness | **Future roadmap** (BO 2026-12-14, D-37) — not in current scope | Participant (Osama) | 2026-12-11 |
| CR-05 | Map information layers and live "in view" summary | **Future roadmap** (BO 2026-12-14, D-37) — not in current scope | Participant (Osama) | 2026-12-11 |

---

## CR-01 — Light / dark mode
**What:** a sun/moon button in the header (and on sign-in) switches the whole UI between light and dark. The first visit follows the device setting; the choice is remembered on the device (same pattern as the language choice, Q60).

**Why we recommend it:** field staff work outdoors by day and sometimes in the evening; office users work long sessions in front of the map. A dark theme reduces glare at night and is now an expected feature of modern apps.

**Business value:** more comfortable use in low light; a more modern, finished product for the client demo. No change to data or rules.

**Design notes:** same design tokens with darker values; status colours lifted so text keeps ≥ 4.5:1 contrast (NFR accessibility); status is still shape + colour + label. The street map is darkened by a CSS filter on the same OpenStreetMap tiles, so **no new map provider or licence** is needed.

**Impact if approved:** FR-32/FR-33 area (UI preferences); +1 NFR "theme contrast in both modes". No backend work. Estimate ≈ 0.5 day. Risk: low.

## CR-02 — Multi-dimensional dashboard explorer and automatic insights
**What (all on SCR-02, above and below the approved indicators):**
1. **Explorer filters** — Region · Category · Period (all / last 30 / last 90 days). Every indicator on the page, *including the approved three*, updates together.
2. **KPI tiles** — % needing attention (maintenance + out of service), out-of-service count, registrations in the last 30 days with change vs the previous 30, photo completeness %.
3. **Category × status matrix** — counts in each cell, shaded by share; attention rate per category.
4. **Monthly registrations by status** — stacked columns for the year.
5. **Regions** — size and status mix per region; click to filter the whole dashboard.
6. **Automatic insights** — 4 fixed, explainable rules (no AI/ML): category with the highest attention rate; region with the most out-of-service assets; assets without a photo; registration trend.
7. **Drill-down everywhere** — every number, cell, bar, month and insight opens the Assets list + map already filtered to exactly those assets (keeps the "one result set" rule, Q40). Region and "no photo" appear as removable filter chips.

**Why we recommend it:** the approved dashboard answers *how many*. Managers also need *where* and *what first*: which category fails most, which region needs a maintenance push, whether registration is progressing, and how complete the data is. All of this is computed from fields we already store — no new data entry.

**Business value:** faster prioritisation of maintenance effort; visibility of field progress; a data-quality signal (missing photos) that improves the inventory over time.

**Open points for the BO (needed only if approved):**
- Q35 said extra dashboard filters are *not required*; this CR proposes them as optional.
- "Region" is **derived from the asset location** using official administrative boundaries (no new field). Data source and licence to be confirmed in a Phase 03 ADR.
- Should the Viewer see the extended dashboard too? (Recommendation: yes — read-only, same as Q32.)

**Impact if approved:** new FRs for explorer filters, KPI tiles, matrix, trend, regions, insights; one boundary dataset; aggregate API endpoints; extra test cases. Estimate ≈ 2–2.5 days. Risk: medium (performance at 10,000 assets is fine with server-side aggregation and indexes).

## CR-03 — Map view modes: satellite basemap and density layer
**What:**
1. **Streets / Satellite** switch on every map (assets map, location picker, asset details).
2. **Markers / Density** switch on the assets map. Density is a heat layer of assets that need attention (out of service weighted 1.0, needs maintenance 0.6; good assets are not shown). The legend changes to a low→high colour ramp. Selecting an asset in the list switches back to markers and opens it.

**Why we recommend it:**
- Satellite imagery lets the admin place a tree or a pole on the exact spot (picker), which also makes the 10 m proximity check more reliable (Q28–Q31).
- Clusters show *how many*; density shows *where problems concentrate*, so a maintenance crew can be sent to a hot-spot.

**Business value:** more accurate locations, fewer duplicates, faster identification of problem areas.

**Constraints and open points:**
- Q71: no paid services or special licences without approval. The prototype uses Esri World Imagery for demonstration only. The production imagery source, its terms and any cost must be decided in a Phase 03 ADR and approved by the BO **before** this CR is built. A free alternative must be offered.
- The density layer is ~40 lines of our own canvas code — no extra library.

**Impact if approved:** imagery provider ADR; map component work; test cases. Estimate ≈ 1 day (excluding provider approval). Risk: medium (licence) / low (technical).

## CR-04 — Advanced dashboard analysis
**What (new "Advanced analysis" section on SCR-02, under CR-02):**
1. **Hot-spots needing attention** — the five ~5 km squares with the most assets that need maintenance or are out of service, with region, centre coordinates and share. Each row opens the map zoomed to that square.
2. **Possible duplicates** — pairs of assets of the same category 10 m or less apart (the same rule as the registration warning, Q28–Q29, applied to data already saved). Count + the closest pairs; each opens the map on the pair.
3. **Region × category** — attention rate in every region/category cell, shaded by rate; each cell opens the matching assets.
4. **Data completeness** — share of assets with a photo and with notes, per category; "with photo" opens the assets missing one.

**Why we recommend it:** the proximity warning only protects *new* registrations, and it can be skipped (Q31). Duplicates already in the data are invisible today. Hot-spots tell a manager *where to send a crew*; region × category shows *which asset type fails where*; completeness shows *where the inventory is weak*.

**Business value:** cleaner inventory (fewer double counts in every report), better-targeted maintenance trips, and a measurable data-quality goal (photo coverage).

**Notes:** uses only stored fields; no new data entry. Production computes these on the server (spatial index; duplicate check limited to same-category neighbours) so it stays fast at 10,000+ assets. The 5 km square size is a proposal the BO can change.

**Impact if approved:** 4 new FRs, 3 aggregate API endpoints, test cases. Estimate ≈ 1.5–2 days. Risk: low–medium (duplicate query performance → spatial index).

## CR-05 — Map information layers and live "in view" summary
**What (assets map):**
1. **"In view" summary bar** on top of the map, updated on every pan/zoom: assets in view, how many need attention (and %), out of service, without photo, possible duplicates in view.
2. **Information layers** panel (checkboxes):
   - *Region summary* (on by default, at country zoom): a card per region with asset count, status mix bar, attention % and out-of-service count; click zooms to the region.
   - *Possible duplicates* (on by default): a red "Duplicate?" badge and dashed line between the two assets; 10 m circle when zoomed in; click zooms to the pair.
   - *Hot-spot grid*: squares coloured by attention rate (green → amber → red) and shaded by number of assets, with the count; click zooms in.
   - *Added in the last 30 days*: blue ring around new assets.
   - *No photo*: dark dot on assets missing a photo.
3. **Colour markers by status or by category** — status keeps its shape (circle/triangle/square), so both are readable at once.
4. The legend always explains exactly what is shown.

**Why we recommend it:** today the first look at the map only answers "where are the assets". With the default layers the first look also answers *how many per region, how healthy, where the duplicates are*, before any click. The optional layers answer follow-up questions without leaving the map.

**Business value:** faster situational picture for managers and coordinators; duplicates found visually; less switching between dashboard and map.

**Notes:** all layers come from the same filtered result set as the list (Q40), so filters still drive everything. No new provider, licence or dependency (drawn with Leaflet's built-in shapes). Works with CR-03 (satellite / density).

**Impact if approved:** map component work, viewport aggregation endpoint for large data, test cases. Estimate ≈ 1.5 days. Risk: low.

---

## In-scope usability improvements (no CR needed)
These refine approved behaviour only, so they are part of the Phase 02 design (ui-spec §11):

| Improvement | Where | Why / source |
|---|---|---|
| Active filters shown as removable chips | SCR-03/04 | Users see why the result set looks the way it does and undo one filter in one tap (Q40) |
| Press **/** to jump to search (hint shown in the box) | SCR-03/04 | Faster search for desk users (Q38); no effect on mobile |
| "Updated hh:mm" + refresh button | SCR-02 | Makes Q37 visible: data is current as of opening; refresh without reloading |
| Copy-asset-number button | SCR-05 | Numbers are shared by phone/chat; avoids typing errors (Q1, Q2) |
| Dashboard drill-downs keep the dashboard context | SCR-02 → SCR-03 | One result set across screens (Q40) |
| Language button keeps an accessible name on mobile | Header | Accessibility (NFR-10) |
