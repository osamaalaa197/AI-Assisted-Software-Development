# ADR-007 — Authentication: secure cookie session (not JWT)
**Status:** Proposed for G3 · **v1.2 (2026-12-13)**: session table, HTTPS only with certificates from `scripts/dev/setup`, throttling per username+IP without lockout (D-33) · v1.1: JWT comparison expanded at participant's request · **Decision owner:** Osama Alaa (AI Lead) — AI proposal, confirmed by the AI Lead when the G3 pack is sent (RV-GT-21) · **Drivers:** FR-01–FR-08 (esp. FR-08 / C-04), NFR-05, NFR-06, A-04, Q44, Q46–Q48, ADR-012 · **Date:** 2026-12-11

## Context — is a cookie session the same as JWT?
No. They answer two different questions:
- **JWT** is a *token format*: a signed JSON token holding the user's claims, usually kept by JavaScript and sent in the `Authorization: Bearer` header. The server trusts it until it **expires** without looking anything up.
- **Cookie session** is a *transport + storage choice*: after sign-in the server sets an encrypted, signed ticket in a cookie marked `HttpOnly`; the **browser** stores and sends it automatically; JavaScript cannot read it.
(You could even put a JWT inside a cookie; the important differences are *where the token lives* and *how revocation works*.)

## Options (comparison for this product)
| Criterion | Cookie session (chosen) | JWT in Authorization header |
|---|---|---|
| FR-08 / C-04: deactivation or role change must apply **on the next request** | We re-check the user row + security stamp on each request → immediate | A JWT stays valid until expiry. Immediate effect needs a deny-list checked on every request (a DB/cache lookup — the same cost) or very short tokens + refresh-token rotation (more code, more risk) |
| Token theft by XSS | `HttpOnly` → script cannot read it | Token in JS memory/localStorage → readable by any injected script |
| CSRF | Must be handled: `SameSite=Strict` + antiforgery token on writes (built in) | Not affected (header is not sent automatically) |
| Who uses the API | Our own SPA, same origin (ADR-001) | Best for mobile apps, third-party clients, many services/domains — **none in scope** (Q46 web only, Q67 no integrations) |
| Sign-out | Server **revokes the session row** and clears the cookie; a copied cookie is refused afterwards (v1.1) | Client deletes token; server cannot "un-issue" it |
| Scaling to several app instances | Ticket is self-contained and encrypted; all instances share the Data Protection key ring (stored in the DB) → any instance validates it; per-request user check is one primary-key read (**never cached** — a cache would break FR-08) | Stateless validation — the classic JWT advantage — but FR-08 removes it because we must look up the user anyway |
| Effort | Built into ASP.NET Core | Built in too, plus refresh/deny-list logic |

## Decision
**Cookie session backed by a server-side session table** (v1.1): the encrypted cookie carries the user id and a session id; every request reads the session and the user (never cached); sign-out revokes the session; role change, deactivation and password set revoke all of the user's sessions. `HttpOnly`, `Secure`, `SameSite=Strict`, 8-hour sliding + 12-hour absolute expiry (A-04, Q74), double-submit antiforgery on POST/PUT/DELETE, sign-in throttled per username **and client** with one generic error, PBKDF2 password hashing, HTTPS only. First admin from environment variables (FR-03). Roles enforced by policies on every endpoint (FR-02); R-05 enforced in the server.

**When we would add JWT:** if a mobile app or an external system needs the API later, ASP.NET Core can accept a JWT bearer scheme **alongside** the cookie for those clients — no rewrite.

## Consequences
+ FR-08 met simply and exactly. + Tokens are never exposed to JavaScript. − CSRF protection is mandatory (built in, tested in Phase 05).

## Verification
How this decision is proven in practice: TC-001–TC-010, TC-018, TC-019 (next-request effect), TC-067 (cookie flags and headers); review-04 SEC-04…SEC-07.

## Changes after independent review (v1.1 · 2026-12-12)
Findings from `docs/reviews/phase-03/04-security-2026-12-12.md` and how they are closed:
| Finding | Control added | Test |
|---|---|---|
| RV-SEC-01 (Blocker) sign-out did not invalidate on the server | **Server-side session table** `user_sessions(id, user_id, created_at, last_seen_at, expires_at, revoked_at)`. The cookie carries the session id (in the encrypted ticket). Every request checks: session exists, not revoked, not expired, user active, security stamp unchanged. Sign-out sets `revoked_at` for that session. | TC-005 (replay the old cookie after sign-out → 401) |
| RV-SEC-05 next-request effect | Role change, deactivation and password reset change the security stamp **and revoke all sessions of that user** → next request 401; after signing in again the new role applies. The per-request check is never cached. | TC-015, TC-018, TC-019 |
| RV-SEC-23 lifetime | Sliding 8 h of inactivity (A-04) **and** an absolute maximum of 12 h per session (engineering default, listed for BO confirmation in the G3 pack). | TC-078 |
| RV-SEC-03 antiforgery | `GET /api/auth/antiforgery` (anonymous) issues the request token in a readable `XSRF-TOKEN` cookie (double-submit, ASP.NET Core `IAntiforgery`); the SPA sends it as `X-XSRF-TOKEN` on every POST/PUT/DELETE, multipart included. Tokens are bound to the identity, so **sign-in returns a fresh token** and the SPA re-reads it. `POST /auth/login` is exempt (no identity yet) but protected by `SameSite=Strict` and an Origin check; `POST /auth/logout` requires the token. | TC-010 (missing token, token from before sign-in, token of another user → rejected) |
| RV-SEC-02 HTTPS | The app runs on **HTTPS** in all environments: Kestrel with a local certificate (`https://localhost:8443`, created by `scripts/dev/setup` — T-36; plain HTTP is **not exposed**). The `Secure` flag and HSTS stay on. Phone testing uses the same certificate trusted on the device (guide in T-36). | TC-067 |
| RV-SEC-04 last active admin race | Admin-changing operations (role change, deactivation) run in one transaction holding an application lock (`pg_advisory_xact_lock`, behind `IAdminChangeLock` so another DB provider implements its own lock — ADR-013 v2.0), then re-count active admins before commit. | TC-017 (two concurrent deactivations → exactly one succeeds) |
| RV-SEC-17 throttling | Sign-in limited to 5 failures per **username + client IP** per 15 min and 20 attempts per client IP per minute → 429 for that client only; the account is never locked, so an attacker cannot lock an admin out (RV-SEC-29); unknown usernames get the same generic error. | TC-002, TC-009 (now High) |
| RV-SEC-18 deny by default | `FallbackPolicy = RequireAuthenticatedUser`. Anonymous endpoints are listed explicitly: `POST /auth/login`, `GET /auth/antiforgery`, `GET /health`. OpenAPI document only in Development. | TC-007, TC-008 |
| RV-SEC-11 first admin | `GEOASSETS_ADMIN_USERNAME` / `GEOASSETS_ADMIN_PASSWORD` come from `.env` (copied from `.env.example`, never committed). If no admin exists and they are missing or the password is < 8 characters, the app **refuses to start** with a clear message (fail closed). They are used only when no admin exists. | TC-004 |
| RV-SEC-20 logging | Request logging uses an allow-list of fields; `Cookie`, `Set-Cookie`, `X-XSRF-TOKEN` and request bodies of auth endpoints are never logged. | TC-068 |
| RV-SEC-21 open redirect | The "return URL" after sign-in accepts only same-origin relative paths. | TC-005 |
| RV-SEC-24 key ring | Data Protection keys are stored in the DB **encrypted with a certificate** (`ProtectKeysWithCertificate`) that `scripts/dev/setup` creates once per environment and mounts as a Docker secret, never committed (RV-SEC-26); backups are also classified as sensitive in the backup guide. | TC-069 |

### Certificates (RV-SEC-26, 2026-12-13)
| Certificate | Created by | Covers | Stored |
|---|---|---|---|
| HTTPS (Kestrel) | `scripts/dev/setup` with **mkcert** (BSD-3, local CA): names `localhost`, `geoassets.test` **and the machine's LAN IP**, so a phone on the same network can open it once the local CA is trusted on the phone (guide in T-36) | Development and demo | `certs/` (git-ignored), mounted read-only |
| Data Protection key protection | `scripts/dev/setup` (self-signed, `openssl`), once per environment | Encrypting the key ring in the DB | Docker secret, git-ignored |
Production certificates come from the hosting environment (outside the current task, Q53). `.gitignore` excludes `*.pfx`, `*.pem`, `*.key`, `certs/`.
