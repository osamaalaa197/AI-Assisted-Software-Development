# ADR-005 — Front-end: React + TypeScript + Vite, Leaflet
**Status:** Proposed for G3 · **Assumption:** the participant did not choose a front-end framework; this is the AI's recommendation, to confirm at G3 · **Drivers:** FR-23–FR-26, FR-32, NFR-01, approved prototype

## Options
| Option | For | Against |
|---|---|---|
| **A. React 19 + TypeScript + Vite** | Largest ecosystem; the approved prototype's screens split naturally into components; Leaflet bindings (react-leaflet) and markercluster available; fast dev server | Several libraries to pick (kept to a short list below) |
| B. Angular | Batteries included, familiar to many .NET teams | Heavier for 11 screens; Leaflet integration more manual |
| C. Razor Pages / MVC (server-rendered) | One language with the back-end | The map, map picker, proximity panel and filters are highly interactive — they would become scattered JavaScript anyway |

## Decision
**A.** Libraries, each for one job: React Router (routes), TanStack Query (server state + caching), react-i18next (AR/EN, RTL), react-leaflet + leaflet.markercluster (map), react-hook-form (forms). **No UI component kit**: the prototype's CSS tokens and components are ported as plain CSS modules, so the approved design is reproduced exactly.

## Consequences
+ The approved design carries over 1:1. + Type-safe API client generated from the OpenAPI document. − Participant needs basic React/TypeScript; code stays conventional to keep it readable.
