---
name: GeoAssets
description: Field-asset inventory for a Saudi public-utilities authority, in the visual language of Saudi bilingual guide signs.
colors:
  sign-green: "#00623B"
  sign-green-deep: "#004B2D"
  keyline-white: "#FFFFFF"
  ground: "#EEF1EF"
  surface: "#FFFFFF"
  surface-2: "#E9EDEA"
  ink: "#16201B"
  ink-muted: "#4F5B55"
  rule: "#D3DAD6"
  rule-strong: "#AEB9B3"
  status-good: "#1F7A3A"
  status-maint: "#E3A008"
  status-maint-ink: "#6B4A00"
  status-out: "#C0261C"
  info-blue: "#0058A3"
typography:
  heading:
    fontFamily: "Readex Pro, system-ui, sans-serif"
    fontSize: "1.5rem"
    fontWeight: 700
    lineHeight: 1.3
  body:
    fontFamily: "Readex Pro, system-ui, sans-serif"
    fontSize: "1rem"
    fontWeight: 400
    lineHeight: 1.5
  table:
    fontFamily: "Readex Pro, system-ui, sans-serif"
    fontSize: "0.875rem"
    fontWeight: 400
  plate:
    fontFamily: "Readex Pro, system-ui, sans-serif"
    fontSize: "0.75rem"
    fontWeight: 600
    letterSpacing: "0.03em"
    fontFeature: "tnum"
rounded:
  control: "4px"
  panel: "6px"
  sign: "8px"
spacing:
  xs: "4px"
  sm: "8px"
  md: "16px"
  lg: "24px"
components:
  header-band:
    backgroundColor: "{colors.sign-green}"
    textColor: "{colors.keyline-white}"
    height: "64px"
  button-primary:
    backgroundColor: "{colors.sign-green}"
    textColor: "{colors.keyline-white}"
    rounded: "{rounded.control}"
    height: "40px"
  button-primary-on-band:
    backgroundColor: "{colors.keyline-white}"
    textColor: "{colors.sign-green}"
    rounded: "{rounded.control}"
  asset-plate:
    backgroundColor: "{colors.sign-green}"
    textColor: "{colors.keyline-white}"
    typography: "{typography.plate}"
    rounded: "{rounded.control}"
    padding: "5px 8px"
  asset-plate-outline:
    textColor: "{colors.sign-green-deep}"
    typography: "{typography.plate}"
    rounded: "{rounded.control}"
  guide-sign-panel:
    backgroundColor: "{colors.sign-green}"
    textColor: "{colors.keyline-white}"
    rounded: "{rounded.sign}"
    padding: "24px 26px 14px"
  proposal-tag:
    backgroundColor: "{colors.info-blue}"
    textColor: "{colors.keyline-white}"
    rounded: "3px"
---

## Overview
GeoAssets speaks the language of the things it inventories: Saudi bilingual road and guide signs. It is an **Operate** surface (field phone in daylight and office desk, equally), so the world lends only type, palette, density and one signature move; layout, navigation and controls stay standard web components. It refuses the SaaS template look (identical cards, big-number heroes, soft gradients and shadows) and anything playful or colour-heavy (PRODUCT.md).

## Colors
Restrained with a committed shell. Sign green owns the header band, the guide-sign summary on the dashboard and the asset plates. Work surfaces are white on a lightly tinted ground, separated by 1px rules. Status colours appear only where they carry meaning and are always drawn as sign shapes with a word. Information-sign blue is reserved for "Proposal · CR-nn" tags. Dark theme (CR-01) keeps the same roles; the band stays sign green.

## Typography
One family, Readex Pro (OFL, Arabic + Latin, built for legibility), fixed rem scale 12/13/14/16/18/20/24 px, tabular numerals for numbers, plates, dates and coordinates. Where both languages appear together (sign-in panel) Arabic sits above English, as on guide signs.

## Layout
Top band + content (desktop), bottom tab bar (mobile). Assets: filters, then list beside map (one result set). Dashboard: guide-sign summary beside a ruled category table; proposal panels below. 4px spacing scale; more space above a heading than below.

## Elevation & Depth
Flat. Panels use 1px rules, no shadows. Only floating layers (map controls, popups, dialogs, toasts) take a small offset shadow.

## Shapes
4px controls, 6px panels, 8px sign panels. The **keyline**: a white 1.5px inner line inset 5–6px inside a green field (header band, guide-sign panel, sign-in panel) or 1px inside a plate.

## Components
- **Asset plate** — the signature: asset numbers always appear as a small green plate with a white keyline (solid on details, popups, form; outlined variant in dense lists and tables). Always LTR.
- **Status sign shapes** — Good: green circle with white inner ring; Needs maintenance: amber warning triangle with dark outline; Out of service: red square with white inner keyline. Used in badges, chips, legend, map markers, and as a corner glyph on cluster plates.
- **Guide-sign panel** — total and the three statuses set as destination lines (shape, label, number in the end column); proposal lines continue below a heavier rule.
- **Map clusters** — green plates with the count and the worst status shape in the corner.

## Do's and Don'ts
- Do keep every control a standard component; the world never supplies navigation or controls.
- Do keep status as shape + colour + word.
- Don't add card grids, icon tiles, KPI strips, gradients, glows, pill-shaped everything, or decorative illustration.
- Don't use em dashes or glyphs (▲ •) as icons in UI copy; use authored SVG icons in one stroke.
- Don't turn signs into costume: no road-sign arrows, reflective textures or highway fonts imitations.
