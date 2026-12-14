# ADR-014 — Front-end architecture
**Status:** Proposed for G3 · **v2.0 (2026-12-13)**: screens are **converted from the G2 prototype (v1.4.4)** instead of redrawn; map library change scoped honestly (BO feedback 3 §1, §3) · v1.0 (2026-12-12) · **Decided by:** Osama Alaa (AI Lead) · **Drivers:** ADR-005 (React), FR-32/33, NFR-10, design system (ui-spec), BO feedback 3.2–3.3 and 4.6

## Context
11 screens, two languages and directions, a map-heavy UI and a design that is already approved. Risks to control: the AI re-designing screens during implementation, components duplicated per screen, data fetched in inconsistent ways, and features that break each other.

## Options
| Option | For | Against |
|---|---|---|
| Folders by file type (`components/`, `pages/`, `hooks/`, `services/`) | Familiar | A feature is spread over 4–5 folders; nothing stops features from reaching into each other |
| **Feature-based folders + one shared design-system folder** | A feature lives in one place; shared look comes from one place; boundaries can be checked automatically | Needs a rule for what is "shared" |
| Micro-frontends | Independent teams | Far beyond one team and 11 screens |

## Decision
**Feature-based structure with a shared design system and a typed API layer.**
```
web/src/
├─ app/                 router, providers (QueryClient, i18n, auth guard), layout shell (header, tab bar)
├─ features/
│   ├─ auth/            pages/SignIn, api/, hooks/useSession
│   ├─ dashboard/       pages/, components/ (only used here), api/
│   ├─ assets/          pages/List, pages/Map, pages/Details, pages/Form, components/ (MapPicker, ProximityPanel), api/
│   ├─ categories/      …
│   └─ users/           …
├─ shared/
│   ├─ ui/              design-system components ONLY: Button, Badge (status), Field, Dialog, Sheet, Table, Pager, Toast, EmptyState, MapLegend …
│   ├─ tokens/          colours, spacing, radius, type scale (generated from ui-spec §2; one source)
│   ├─ api/             HTTP client (cookie + antiforgery header, error → ProblemDetails), types generated from OpenAPI
│   └─ lib/             i18n setup, formatting (digits, DD/MM/YYYY Riyadh, plurals), ArabicText display helpers
└─ test/                Playwright E2E, visual baselines
```

| Concern | Rule |
|---|---|
| **State** | Server data → **TanStack Query** (cache, loading/error states, invalidation after writes). Filters and page → **URL** (shareable, back button, DD-06). Form state → **react-hook-form**. Short UI state (open dialog) → component state. No global store (Redux) — nothing needs it. |
| **API** | Only `features/*/api` call the server, through `shared/api`. Types come from the back-end OpenAPI (`openapi-typescript`, MIT) so a contract change fails the build instead of the user. |
| **Boundaries** | A feature may import from `shared/` but not from another feature's internals (ESLint `no-restricted-imports`, checked in CI). Something needed by two features moves to `shared/`. |
| **Design consistency** | Screens are composed only from `shared/ui` and `shared/tokens`; raw colours/sizes in feature code fail a lint rule (no hex values outside `tokens/`). |
| **Adding a feature** | New folder under `features/`, route in `app/`, reuse `shared/ui`; a new shared component follows the design-system change rule (ui-spec "Design system governance"). |

### Screens converted from the G2 prototype (v1.4.4) (v2.0)
The G2 prototype (v1.4.4, submitted for G2) (`docs/02-product-design/prototype/index.html`) already holds every screen, AR/EN text, tokens, focus and keyboard behaviour and the fixes of three Arabic UX reviews. Each screen task gives the AI that screen's prototype markup and behaviour and asks for the React equivalent built from `shared/ui`; text strings and tokens are **extracted once by script** (T-03) so they cannot drift. The visual baseline (TC-081) compares the result with the prototype screen. **Effect:** ≈ 14 h less hands-on work than drawing the screens again (plan §0a, v4.0 unit — estimate); in plan v5.0 the AI agent does the conversion; the G2 design is copied, not re-interpreted.

### Changing the map library (what is proven, what is expected)
Leaflet is used only for display; the server does all GIS (ADR-006). The map code sits in `features/assets/components/Map*` and `shared/ui/MapLegend`. **Expected, not proven:** moving to another library (e.g. MapLibre, OpenLayers) means rewriting those map components **and the way points are loaded and drawn** (clustering, popups, keyboard placement), not only a component swap. Nothing outside the map module changes. No estimate is claimed until it is needed.

## Consequences
+ A feature is one folder; the look comes from one place; the API contract is type-checked. + The AI's freedom during implementation is limited to composing approved components.
− Two lint rules and a type-generation step to maintain (≈ 1 h in S0).

## Verification
CI: lint (boundaries, no raw colours), `tsc` with generated API types, Playwright E2E with automated accessibility checks (axe), and visual comparison against the G2 prototype (v1.4.4) screens (TC-081, plan v4).
