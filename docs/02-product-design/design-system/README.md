# GeoAssets Design System
| Version | Date | Status |
|---|---|---|
| 1.0 | 2026-12-12 | Extracted from the prototype and ui-spec (D-30); **accepted together with G2, whose approval is requested from the BO** (no delegation is assumed — D-37) |

The UI spec describes the **screens**; this folder is the **reusable system** those screens are built from. During implementation every screen is composed only from what is listed here (ADR-014). The prototype is the visual reference; `tokens.json` is generated from it so the two cannot drift apart.

## 1. Layers
| Layer | What | Where |
|---|---|---|
| **Tokens** | Colours (light baseline), type, spacing, radius, elevation, motion, tap target | [`tokens.json`](tokens.json) — generated from the prototype's CSS variables |
| **Components** | Reusable building blocks with defined states and rules | §2 below → `web/src/shared/ui/` in code |
| **Patterns** | Agreed ways to combine components for a recurring task | §3 below |
| **Screens** | The 11 screens of the G2 prototype | [screen-specs.md](../screen-specs.md), [ui-spec.md](../ui-spec.md), prototype |

## 2. Component catalogue (baseline only)
| Component | Purpose | States | Rules | Prototype reference |
|---|---|---|---|---|
| Button | Actions | default, hover, focus, disabled, loading; variants primary / secondary / link / danger | One primary per view; destructive = danger; ≥ 44 px on mobile | `.btn` |
| IconButton | Icon-only action | as Button | **Must** have a localised `aria-label` | `.icon-btn` |
| StatusBadge | Asset status | Good / Needs maintenance / Out of service | Shape + colour + text, never colour alone (DD-03) | `.badge` |
| Field | Text, select, textarea with label | default, focus, error (`aria-invalid` + message under field), disabled, read-only | Label above; `*` for required; counter where a limit exists | `.field` |
| DateField | Date filter | default, error | Text input `DD/MM/YYYY`, accepts Arabic-Indic digits (ui-spec §13) | `.more` |
| SegmentedToggle | Map/list, view options | pressed / not | `aria-pressed` | `.seg` |
| Chip / FilterChip | Status filter, active filter | on / off / removable | Removable chips name what they remove | `.chip` `.fchip` |
| Dialog | Confirm, short forms | open; Enter = primary; Esc/Cancel = close | Focus moves in and returns; errors per field | `dialog` |
| Sheet | Mobile filters | open / closed | Focus trap, Esc closes, focus returns to opener | `.sheet` |
| Table / AssetCard | Lists | loading, empty, error, data | Table on desktop, card on mobile (ui-spec §13) | `table` `.rcard` |
| Pager | Pages | first / middle / last | Localised labels and digits | `.pager` |
| Toast | Result of an action | success / error | `role="status"`; bottom on mobile | `.toast` |
| EmptyState / ForbiddenState | No data, 403/404 | — | Explains and offers the next step | `.empty` `.forbid` |
| Note | Inline warning/ok/error message | warn / ok / error | Proximity warning never blocks (DD-04) | `.note` |
| MapView | Leaflet map with attribution | loading, error (tiles), data | Attribution always visible | `#map` |
| StatusMarker / Cluster / MapLegend | Map content | default / selected / highlighted | Shapes per status; cluster colour = worst status (DD-05); legend with text | `.mk` `.cl` `.legend` |
| MapPicker | Choose a location | no location / placed / outside KSA | Tap, drag, keyboard Enter; server decides inside/outside | `#pickmap` |
| ProximityPanel | Nearby same-category assets | none / found | Lists number, name, distance (1 decimal) | `.note.warn` |
| PhotoField | Choose/remove photo | empty / preview / error | JPG/PNG ≤ 5 MB; camera button only as OE-02 | `.drop` |
| AppShell | Header, navigation, tab bar | AR (RTL) / EN (LTR) | Localised landmarks; document title per screen | `header.top` `.tabbar` |

**Not in the design system (proposals, outside the approved scope until the BO approves them):** dark theme (CR-01), dashboard explorer, KPI tiles, trend, insights, region ranking (CR-02/04), satellite and heat views (CR-03), map layers panel and live map stats (CR-05). They exist in the prototype only behind "Show proposals"; their classes (`.kpi`, `.insights`, `.trend`, `.rank`, `.mpanel`, `.heat-lgd`, `.cr-*`, …) must not be used by baseline screens.

## 3. Patterns
| Pattern | Combination | Used by |
|---|---|---|
| List ⇄ map with shared filters | Filter bar + SegmentedToggle + Table/AssetCard + MapView; filters in the URL (DD-06) | SCR-03/04 |
| Form with server validation | Fields → submit → field errors from the API (`ProblemDetails.errors`) placed under each field; first error focused | SCR-06, SCR-11 |
| Destructive confirm | Dialog naming the item, danger primary, Enter = confirm | SCR-07, delete category |
| Location capture | MapPicker → server inside-KSA check → ProximityPanel (warn only) | SCR-06/08 |
| Empty / loading / error / validation / success | The five states in screen-specs.md for every screen | all |
| Bilingual text | `<bdi>` around user text; digits by UI language; plurals by CLDR; IDs and coordinates stay Latin | all |

## 4. How the AI is kept to this system during implementation
1. **Instruction:** the phase-04 skill says: compose screens only from `shared/ui` components and tokens; do not invent colours, sizes or new components; follow the screen spec and prototype.
2. **Automatic checks (CI):** ESLint blocks raw colour values outside `shared/tokens` and imports across features (ADR-014, T-03).
3. **Visual check:** TC-081 compares each implemented screen with the G2 prototype (v1.4.4) screen (AR/EN, 1366/390 px); differences above the threshold must be fixed or accepted with a reason.
4. **Review:** the PR template asks for both; automated accessibility checks (axe) run in every E2E; review-05 (Arabic UX) runs once on the complete UI (WORKFLOW).

## 5. Adding a component or a feature
- A feature that only **combines** existing components: no design change needed; screen spec + prototype screen (if new) are reviewed with the feature.
- A **new component or variant built only from existing tokens and patterns** (no new colour, size, interaction pattern or behaviour): **no separate human approval** (BO feedback 3 §2). It is added to `shared/ui` with its test; CI checks tokens, lint and accessibility, and the PR review checks it against this README.
- A **substantial change** — a new token, a new interaction pattern, or anything that changes a G2 screen's look or behaviour: design-system change request (issue labelled `design-system`) → approved by the design approver → then used.
- A **token** change: only through this folder (regenerate `tokens.json`), contrast re-checked (≥ 4.5:1 text, ≥ 3:1 components).

## 6. How design quality is judged
| Criterion | Standard / method | Evidence so far |
|---|---|---|
| Accessibility | WCAG 2.1 AA: contrast (computed), keyboard operation, labels, focus | ui-spec §2 (computed ratios), §13; review-05 report |
| Arabic & RTL correctness | review-05 checklist: bidi isolation, digits, plurals, mirroring, terminology | [Arabic UX review](../../reviews/phase-02/05-arabic-ux-2026-12-12.md): 4 Blockers / 9 Majors found and fixed |
| Usability | Nielsen's 10 heuristics applied per screen in screen-specs (rationale + alternatives); task walk-through of each user flow | screen-specs.md, user-flows.md |
| Consistency | Tokens and catalogue only; visual conformance TC-081 | this folder |
| Field use | 44 px targets, one-hand mobile layout, map-first location capture | ui-spec §2/§13 |
Visual QA records (desktop and mobile): [visual-qa-2026-12-12.md](../../reviews/phase-02/visual-qa-2026-12-12.md).
