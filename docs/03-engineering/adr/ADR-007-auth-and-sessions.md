# ADR-007 — Authentication and authorisation
**Status:** Proposed for G3 · **Drivers:** FR-01–FR-08, NFR-05, NFR-06, A-04, Q44, Q47, Q48

## Options
| Option | For | Against |
|---|---|---|
| **A. Cookie authentication (ASP.NET Core) + per-request user check** | Same-origin SPA → HttpOnly cookie is the safest token store; built-in sliding expiry (8 h, A-04); deactivation/role change applies on the **next request** (FR-08) by checking the user row + security stamp | One DB lookup per request (negligible at 50 users) |
| B. JWT bearer tokens | Stateless | Token in JS storage (XSS risk) or refresh-token machinery; revocation on deactivation is hard — FR-08 would need extra work |
| C. Full ASP.NET Core Identity with its UI | Complete | Brings self-registration, email flows, many tables we must disable (Q44, Q47) |

## Decision
**A.** Passwords hashed with ASP.NET Core's `PasswordHasher` (PBKDF2). Roles `ADMIN`, `VIEWER` as authorisation policies on every controller action. Cookie: `HttpOnly`, `Secure`, `SameSite=Strict`; antiforgery token required on POST/PUT/DELETE. Sign-in endpoint rate-limited; one generic error for wrong user/password/inactive. First admin created on start-up from environment variables if no admin exists (FR-03). Rules R-05 (last active admin, no self-deactivation/role change) enforced in the server.

## Consequences
+ FR-08 met without extra infrastructure. + No tokens exposed to JavaScript. − SSO later (Q48 out of scope) would be added as an extra scheme, not a rewrite.
