# GeoAssets

AI-assisted delivery of the GeoAssets system through a full, gated software lifecycle.

> Status: **Phase 04 — Implementation started. G1 and G3 approved in writing (G3 on 2026-12-16, D-41); G2 visual review continues in parallel (prototype v1.4.5).**

## Run
Needs Docker Desktop, [mkcert](https://github.com/FiloSottile/mkcert#installation) and openssl (comes with Git for Windows). Three commands (NFR-11, ADR-011):
```bash
cp .env.example .env           # set POSTGRES_PASSWORD and the first admin before the first run
bash scripts/dev/setup         # certificates into certs/ (git-ignored); asks once to trust the local CA
docker compose up --build      # → https://localhost:8443   (health: https://localhost:8443/api/health)
```
- **HTTPS only.** No plain-HTTP port is published. The app refuses to start without its certificates or connection string, and prints what is missing.
- **Phone on the same network.** `setup` adds this machine's LAN IP to the certificate (override with `LAN_IP=… bash scripts/dev/setup` after deleting `certs/tls*.pem`). Copy `rootCA.pem` from the folder `mkcert -CAROOT` prints to the phone and trust it. iOS: install the profile, then *Settings → General → About → Certificate Trust Settings*. Android: *Settings → Security → Encryption & credentials → Install a certificate → CA certificate*. Then open `https://<LAN IP>:8443`; allow port 8443 in the computer's firewall if needed. Never share `rootCA-key.pem`.
- **Developer mode.** `docker compose up db`, set `ConnectionStrings__Default=Host=localhost;Port=5432;Database=geoassets;Username=geoassets;Password=<POSTGRES_PASSWORD>`, then `dotnet watch --project src/GeoAssets.Api`. This runs in Development on `https://localhost:8443` with the .NET dev certificate (`dotnet dev-certs https --trust`). Stop the `app` container first, because both use port 8443.
- **Tests.** `dotnet test` (Docker must be running: integration tests start PostGIS with Testcontainers).
- **Web app (`web/`, Node 22).** `cd web && npm ci`, then `npm run dev` (proxies `/api` to the API on `https://localhost:8443`). `npm run gen` regenerates tokens, AR/EN strings and API types (never edit those by hand; `web/openapi.json` is written by the API build). `npm run lint`, `npm test` (Vitest), `npm run build`.
- **E2E.** `docker compose -f compose.yaml -f compose.e2e.yaml up -d --build` (adds a tile stub; no real tile server is called), then `cd web && npx playwright test` against `https://localhost:8443`. The visual baselines (TC-081) are Linux captures, as CI: compare on Linux (CI or the `mcr.microsoft.com/playwright` image); recapture with `BASELINE=prototype npx playwright test --project=visual --update-snapshots=all`.

## How this project is run
- AI instructions: [`CLAUDE.md`](CLAUDE.md)
- Lifecycle & gates: [`docs/00-methodology/WORKFLOW.md`](docs/00-methodology/WORKFLOW.md)
- Phase skills: [`.claude/skills/`](.claude/skills)
- Decisions: [`docs/decisions/DECISION-LOG.md`](docs/decisions/DECISION-LOG.md) · BO questions: [`docs/decisions/bo-queries.md`](docs/decisions/bo-queries.md)
- Traceability model: [`docs/00-methodology/TRACEABILITY.md`](docs/00-methodology/TRACEABILITY.md)
- Time log: [`docs/00-methodology/TIME-LOG.md`](docs/00-methodology/TIME-LOG.md)

## Deliverables by phase
| Phase | Folder | Status |
|---|---|---|
| 01 Business Analysis | `docs/01-business-analysis/` | ✅ Approved (G1) |
| 02 Product Design | `docs/02-product-design/` | ⏳ G2 approval requested (visual review pack 2026-12-14) |
| 03 Engineering Planning | `docs/03-engineering/` | ✅ Approved (G3, written, 2026-12-16) |
| 04 Implementation | `src/` | In progress (T-01 platform) |
| 05 Testing & QA | `docs/05-qa/` | Not started |
| 06 Release & Delivery | `docs/06-release/` | Not started |
