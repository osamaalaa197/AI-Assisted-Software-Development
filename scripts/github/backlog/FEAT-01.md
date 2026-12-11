**Feature:** FEAT-01 — Authentication & sessions · **Priority:** M · **Release:** v0.1
**Requirements:** FR-01, FR-02, FR-03, FR-08 ([SRS](https://github.com/osamaalaa197/AI-Assisted-Software-Development/blob/main/docs/01-business-analysis/SRS.md)) · **User stories:** US-01, US-02
**Why it exists:** BR-06: each user has their own account and permissions are enforced (Q44, Q46, C-04)
**Screens:** SCR-01, (global) ([screen specs](https://github.com/osamaalaa197/AI-Assisted-Software-Development/blob/main/docs/02-product-design/screen-specs.md))
**Test cases:** TC-001, TC-002, TC-003, TC-004, TC-005, TC-006, TC-007, TC-008, TC-009, TC-010 ([test cases](https://github.com/osamaalaa197/AI-Assisted-Software-Development/blob/main/docs/05-qa/test-cases.md))

## Tasks
- [ ] T-05: Domain + Application: User, Role, security stamp; SignIn/SignOut/Me use cases; ports `IUserRepository`, `IPasswordHasher` (search: `T-05:` in issues)
- [ ] T-06: Adapters + API: user repository, PBKDF2 hasher, cookie auth, per-request re-validation, antiforgery, rate limit, first-admin provisioning, auth logs (search: `T-06:` in issues)
- [ ] T-07: UI: sign-in page, session guard, sign-out, 401 → sign-in, 403/404 pages, role-based navigation (search: `T-07:` in issues)
- [ ] T-08: Role matrix tests for all endpoints (grows with each slice) + E2E sign-in (search: `T-08:` in issues)

_Generated from the approved plan v2.0 (implementation-plan.md)._
