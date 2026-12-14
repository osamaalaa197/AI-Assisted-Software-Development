# ADR-005 — Front-end: React + TypeScript + Vite (not Angular)
**Status:** Proposed for G3 (v1.1 — comparison expanded at participant's request) · **Decision owner:** Osama Alaa (AI Lead) — AI proposal, confirmed by the AI Lead when the G3 pack is sent (RV-GT-21) · **Drivers:** FR-21–FR-26, FR-32, NFR-01, NFR-11, G2 prototype (v1.4.4), AI-assisted delivery · **Date:** 2026-12-11

## Context
11 screens; the hardest parts are interactive map components (map with clusters and layers, location picker, live proximity panel). The G2 prototype (v1.4.4, submitted for G2) is plain JavaScript where each screen is a function that renders from state. One developer, working with AI, under a deadline.

## Options (comparison)
| Criterion | React | Angular | Weight here |
|---|---|---|---|
| Fit to the G2 prototype (v1.4.4) | Each prototype screen function → a React function component almost line by line | Each screen must be re-structured into component + HTML template + service + module/standalone setup | **High**: G2 approved this exact design |
| Map work (Leaflet) | `react-leaflet` binding and many maintained map plugins/examples | Leaflet used directly or through a smaller wrapper community (ngx-leaflet) | **High**: map is the core |
| Size of framework vs app | Small core; we add only router, data fetching, i18n, forms (ADR-005 list) | Full framework: DI, RxJS, forms, HTTP, router — strong for large apps, overhead for 11 screens | Medium |
| AI-assisted development | Largest body of public examples → AI suggestions need fewer corrections; matters because AI use is part of the assessment | Good, but fewer examples, and Angular's APIs changed a lot between versions (modules → standalone, zone → signals), which increases outdated AI suggestions | Medium |
| Strength for large teams | Conventions must be chosen by the team | **Enforced structure** helps many developers stay consistent | Low: team of one |
| Scalability of the UI | Route-level code splitting (`React.lazy`), feature folders | Lazy-loaded routes, feature modules | Equal |
| Typing | TypeScript | TypeScript (built in) | Equal |

## Decision
**React 19 + TypeScript + Vite.** The reasons are specific to this product: the G2 prototype (v1.4.4) ports almost 1:1, the map components have the strongest ecosystem, and the framework size matches 11 screens. Angular's main advantage — enforced structure for big teams — does not apply to one developer; we get structure from feature folders and lint rules instead.
**When Angular would be the right call:** if the authority's team that will maintain the system works in Angular, or the product grows to many teams. The API is framework-neutral (ADR-001, OpenAPI), so the front-end could be replaced without touching the back-end.

Libraries (each for one job): React Router, TanStack Query, react-i18next, react-leaflet + leaflet.markercluster, react-hook-form. No UI kit — the prototype's CSS is ported.

## Consequences
+ Fastest faithful path from the G2 design to working UI. − Team must keep its own conventions (documented in the repo).

## Verification
How this decision is proven in practice: TC-063, TC-064 and the E2E suite (TC-070); review-05 compares the built screens with the G2 prototype (v1.4.4).

## Changes after independent review (v1.1 · 2026-12-12)
**XSS rules (RV-SEC-10):** `dangerouslySetInnerHTML` is forbidden (ESLint `react/no-danger` = error in CI). Map popups, the proximity panel and cluster labels are rendered as React components (react-leaflet `Popup`/portals) or DOM nodes set with `textContent` — never Leaflet HTML strings built from user data. A baseline CSP is active from S0 (T-02), not only at hardening. The prototype's HTML-string helpers are **not** ported.
