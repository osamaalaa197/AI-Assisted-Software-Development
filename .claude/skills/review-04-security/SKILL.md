---
name: review-04-security
description: Use in product design, engineering and QA for an independent security and privacy review of authentication, authorisation, sessions, input validation, file uploads, data exposure, secrets, logging and dependencies.
---
# Review 04 — Security & Privacy Reviewer

> **Before you start:** read `docs/00-methodology/PROJECT-PROFILE.md` (project specifics, approvers, risk areas) and `docs/00-methodology/QUALITY-RULES.md` (rules learned; apply those marked for this skill).
**Priority:** High · **Runs in:** Phase 02 (design), 03 (engineering), 04 (per security-relevant slice), 05 (before G5) · **Standard:** `docs/reviews/README.md`

## Purpose
An independent check that the system protects accounts, data and photos as NFR-05/06/07 require, before anything is delivered.

## Inputs
SRS FR-01…FR-08, FR-13, NFR-05…NFR-07, R-05, R-07, A-04; BO answers Q43–Q49, C-02…C-04; ADR-007, ADR-010, ADR-011; `api-contract.md` (roles per endpoint); `test-cases.md` TC-001…TC-019, TC-029, TC-030, TC-065…TC-068; from Phase 04 the API, auth configuration, upload code, Dockerfile/compose, `.env.example`; from Phase 05 test results, `dotnet list package --vulnerable`, `npm audit`, response headers.

## Procedure
1. Build the **endpoint × role matrix** from the API contract and compare with the code/tests (every endpoint: anonymous → 401, wrong role → 403).
2. Walk each checklist item with evidence; for Phase 04–05 probe the running app (curl / browser dev tools).
3. Try the abuse cases: tamper with ids, replay without antiforgery token, upload a renamed file, inject `<script>` and SQL-like text, sign in after deactivation, change role mid-session.
4. Report; every Blocker becomes a BUG (Critical) in Phase 04–05.

## Checklist
| ID | Area | Check |
|---|---|---|
| SEC-01 | Authentication | Passwords hashed with a slow salted algorithm (PBKDF2/Argon2/bcrypt); never logged or returned; min length 8 (A-04) |
| SEC-02 | Authentication | Generic sign-in error for wrong user, wrong password, inactive user; rate limiting on sign-in |
| SEC-03 | Authentication | First admin from environment; no default password in the repository or image |
| SEC-04 | Session | Cookie `HttpOnly`, `Secure`, `SameSite=Strict`; 8 h sliding expiry; sign-out invalidates |
| SEC-05 | Session | Deactivation, role change or password reset takes effect on the **next request** (FR-08) |
| SEC-06 | CSRF | Antiforgery token required on every state-changing request |
| SEC-07 | Authorisation | Every endpoint enforces role on the server; matrix complete; Viewer can never write (FR-02) |
| SEC-08 | Authorisation | R-05: no self role change/deactivation; never zero active admins — enforced server-side |
| SEC-09 | Object access | No IDOR: archived/other records not reachable by guessing ids; photos require sign-in |
| SEC-10 | Input | Server-side validation of every field (length, enums, coordinates range, KSA); parameterised queries only |
| SEC-11 | Output | No XSS: user text rendered as text; CSP set; no `dangerouslySetInnerHTML` with user data |
| SEC-12 | Uploads | JPEG/PNG by **file signature**, ≤ 5 MB enforced server-side, random stored names (no path traversal), served with correct `Content-Type` and `nosniff` |
| SEC-13 | Privacy | Photo metadata (EXIF incl. GPS, device) stripped or re-encoded on save; minimum personal data (NFR-07) |
| SEC-14 | Data exposure | API never returns password hash, security stamp or internal paths; error responses hide stack traces in production |
| SEC-15 | Headers | CSP, `X-Content-Type-Options`, `Referrer-Policy`, frame-ancestors/`X-Frame-Options`, HSTS when served over HTTPS |
| SEC-16 | Secrets | No secrets in git (scan history); `.env.example` only placeholders |
| SEC-17 | Logging | Sign-in success/failure, access denied and errors logged; no passwords, tokens or cookies in logs (NFR-06) |
| SEC-18 | Dependencies | No known High/Critical vulnerabilities in NuGet/npm packages or base images |
| SEC-19 | Licences | No dependency with a licence needing approval (Q71) |

## Pass / Fail criteria
- **FAIL** if any of SEC-01, 04, 05, 06, 07, 08, 09, 11, 12, 14, 16 fails, or any High/Critical vulnerability is open (SEC-18).
- **PASS WITH CONDITIONS** if only SEC-02, 03, 10, 13, 15, 17, 19 have Major findings with an owner before G5.
- **PASS** otherwise.

## Output
`docs/reviews/phase-0N/04-security-<date>.md` with the endpoint × role matrix, abuse-case results and tool outputs attached.

## Not in scope
Production infrastructure hardening (out of scope, Q52) — listed as recommendations only.
