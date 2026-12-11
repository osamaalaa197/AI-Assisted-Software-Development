# ADR-007 — Authentication: secure cookie session (not JWT)
**Status:** Proposed for G3 (v1.1 — JWT comparison expanded at participant's request) · **Drivers:** FR-01–FR-08 (esp. FR-08 / C-04), NFR-05, NFR-06, A-04, Q44, Q46–Q48, ADR-012 · **Date:** 2026-12-11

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
| Sign-out | Server clears cookie; stamp change kills other sessions | Client deletes token; server cannot "un-issue" it |
| Scaling to several app instances | Ticket is self-contained and encrypted; all instances share the Data Protection key ring (stored in the DB) → any instance validates it; per-request user check is one primary-key read (cacheable for a few seconds if ever needed) | Stateless validation — the classic JWT advantage — but FR-08 removes it because we must look up the user anyway |
| Effort | Built into ASP.NET Core | Built in too, plus refresh/deny-list logic |

## Decision
**Cookie session** with ASP.NET Core cookie authentication: `HttpOnly`, `Secure`, `SameSite=Strict`, 8-hour sliding expiry (A-04), antiforgery token on POST/PUT/DELETE, per-request user + security-stamp check, rate-limited sign-in with one generic error, PBKDF2 password hashing. First admin from environment variables (FR-03). Roles enforced by policies on every endpoint (FR-02); R-05 enforced in the server.

**When we would add JWT:** if a mobile app or an external system needs the API later, ASP.NET Core can accept a JWT bearer scheme **alongside** the cookie for those clients — no rewrite.

## Consequences
+ FR-08 met simply and exactly. + Tokens are never exposed to JavaScript. − CSRF protection is mandatory (built in, tested in Phase 05).

## Verification
How this decision is proven in practice: TC-001–TC-010, TC-018, TC-019 (next-request effect), TC-067 (cookie flags and headers); review-04 SEC-04…SEC-07.
