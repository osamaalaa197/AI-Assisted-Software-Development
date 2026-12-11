# Decision Log

| ID | Date | Phase | Decision | Rationale | Decided by |
|---|---|---|---|---|---|
| D-01 | 2026-12-11 | 00 | Six-phase gated lifecycle with one AI skill per phase | Matches assignment; gives review points to the BO | AI, pending BO ack |
| D-02 | 2026-12-11 | 00 | BO approval required at G1, G2, G3 and G6 | Business decisions belong to the BO | AI, pending BO ack |
| D-03 | 2026-12-11 | 01 | BO answered Q1–Q72 and gave clarifications C-01–C-11; they replace the AI's earlier proposed defaults | BO authority on business rules | BO |
| D-04 | 2026-12-11 | 01 | SRS rewritten as v1.0 (33 FR, 12 NFR) and submitted for Gate G1 | Align spec with BO answers | AI, pending G1 |
| D-05 | 2026-12-11 | 01 | Adopt explicit traceability chain BR→FR→FEAT→SCR/ADR→T→TC→BUG→release, with GitHub issues/milestones/labels | Manager guidance: process and the "why" of every decision are assessed, not only the product | Manager / AI |
| D-06 | 2026-12-11 | 01 | **Gate G1 passed:** SRS v1.0 approved by the BO, assumptions A-01–A-05 accepted | All requirements traced to BRD or BO answers | BO |
| D-07 | 2026-12-11 | 00 | Work continues in the BO's local clone; .gitattributes enforces LF line endings | Avoid Windows CRLF noise in diffs | AI |
| D-08 | 2026-12-11 | 02 | Design: Dashboard landing for both roles, map+list one result set, status shape+colour, inline proximity warning (DD-01…DD-07) | See ui-spec.md §9 for options and reasons | AI, pending G2 |
| D-09 | 2026-12-11 | 02 | Sign-up page, Gmail sign-in and Auth0 **not added** | Conflicts with approved BO answers Q44 (no self sign-up), Q48 (SSO out of scope), Q71 (no paid/third-party services without approval); BO confirmed to skip | BO |
| D-10 | 2026-12-11 | 02 | Prototype polish pass v1.1 with the impeccable design skill (ui-spec §10) | BO asked for a more attractive, user-friendly UI before client review | BO / AI |
| D-11 | 2026-12-11 | 02 | Digits follow UI language: Arabic UI uses Arabic-Indic digits (١٢٣), English UI uses Western digits (123); asset numbers and coordinates stay Latin | BO decision refining Q62; IDs stay Latin so they can be copied and searched consistently | BO |
| BUG-P01 | 2026-12-11 | 02 | Prototype map showed "Access blocked" tiles: OSM tile servers refuse requests without a website Referer (file opened from disk). First fix (CARTO basemap) also blocked (API key required). Final fix: start-prototype.cmd serves the prototype on http://localhost so OSM tiles load; file:// shows an in-map notice; production tile source to be chosen in a Phase 03 ADR | Found by BO during review | AI |
| D-12 | 2026-12-11 | 02 | Prototype v1.2: in-scope usability pass (filter chips, `/` search, dashboard last-updated + refresh, copy asset number) | Participant asked for a friendlier prototype; each item refines an approved answer (ui-spec §11) | Participant / AI |
| CR-01 | 2026-12-11 | 02 | **Proposed:** light / dark mode | Low-light comfort; no new provider (change-requests.md) | Pending BO |
| CR-02 | 2026-12-11 | 02 | **Proposed:** multi-dimensional dashboard explorer, KPI tiles, matrix, trend, regions, rule-based insights with drill-down | Goes beyond Q33/Q35; shown for BO decision (change-requests.md) | Pending BO |
| CR-03 | 2026-12-11 | 02 | **Proposed:** satellite basemap and density layer | Precise placement and hot-spots; imagery licence subject to Q71 (change-requests.md) | Pending BO |
| D-13 | 2026-12-11 | 02 | Phase 02 package submitted for Gate G2 with CR-01…03 for decision | Self-review checklist passed (G2-review.md §5) | Pending BO |
| D-15 | 2026-12-11 | 02 | Road-sign visual redesign (v1.3) reverted; v1.2 design kept | Participant preferred the previous design; revert commit keeps the trial in history | Participant |
| CR-04 | 2026-12-11 | 02 | **Proposed:** advanced dashboard analysis (hot-spots, possible duplicates, region × category, data completeness) | Finds duplicates already saved and where to send crews (change-requests.md) | Pending BO |
| CR-05 | 2026-12-11 | 02 | **Proposed:** map information layers + live "in view" summary | More information at first look at the map (change-requests.md) | Pending BO |
| D-16 | 2026-12-11 | 02 | **Gate G2 passed:** product design (prototype v1.4) approved by the BO. Decisions on CR-01…05 not yet received; Phase 03 plans the approved baseline and estimates each CR as an optional work package | Reported by the participant | BO |
| D-17 | 2026-12-11 | 03 | Engineering plan v1.0 submitted for Gate G3: one ASP.NET Core 10 app serving a React SPA, PostgreSQL+PostGIS, cookie auth, Leaflet; 11 ADRs, 30 tasks (≈ 97 h) | Participant asked the AI to recommend and justify the stack; all choices in ADR-001…011 with options. Front-end choice is an AI assumption (ADR-005) to confirm at G3 | AI, pending G3 |
| D-18 | 2026-12-11 | 03 | Scalability made explicit (ADR-012: stateless instances, swappable photo store, growth stages); ADR-004/005/007 expanded with full PostgreSQL-vs-SQL Server, React-vs-Angular and cookie-vs-JWT comparisons | Participant asked for scalability and convincing reasons for each choice | Participant / AI |
