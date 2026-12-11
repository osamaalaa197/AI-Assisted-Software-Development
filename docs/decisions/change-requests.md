# Change Requests (proposals beyond the approved scope)

Scope after Gate G1 is the approved SRS v1.0. Anything above it is a **change request (CR)**: designed and shown in the prototype so the BO can judge it, but **not built** unless the BO approves it (WORKFLOW.md → Change control; BO note: rejected ideas stay as future proposals).

In the prototype every CR is marked with a purple dashed **"Proposal · CR-nn"** tag. The prototype bar has a **Show proposals** switch: off = approved baseline only, on = baseline + CRs.

| CR | Title | Status | Requested by | Date |
|---|---|---|---|---|
| CR-01 | Light / dark mode | Proposed — awaiting BO | Participant (Osama) | 2026-12-11 |
| CR-02 | Multi-dimensional dashboard explorer and automatic insights | Proposed — awaiting BO | Participant (Osama) | 2026-12-11 |
| CR-03 | Map view modes: satellite basemap and density (heat) layer | Proposed — awaiting BO | Participant (Osama) | 2026-12-11 |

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
