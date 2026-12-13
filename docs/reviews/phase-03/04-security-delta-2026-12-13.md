# Security & Privacy Reviewer (review-04) — Phase 03 delta review of D-34 (ADR-007 v2.0)
Date 2026-12-13 · Reviewer context: independent sub-agent, fresh context. I read repository files only and did not see the authoring chat. · Commit reviewed: snapshot `74ca25a` ("fix gate review of plan v5 (D-36)"). It is a read-only copy with no `.git` and is not pushed.
Scope (QR-07 / RV-GT-46, D-36 item 8): the D-34 design change only.
- ADR-007 v2.0: ASP.NET Core Identity, a server-side session store (`ITicketStore` on `user_sessions`), lockout disabled, rate limit per username + IP, 8 h idle / 12 h absolute.
- data-model v1.3: the `users` Identity mapping and `user_sessions`.
- api-contract v1.2: the auth and users rows.
- TC-001…TC-010, TC-068, TC-076, TC-078, and T-04.

Earlier reports: `04-security-2026-12-12.md` and `04-security-rereview-2026-12-13.md` (RV-SEC-01…30). This is a design-level review. No code exists yet, so the procedure's abuse cases are checked against the specification and the TCs. **This review advises; the AI approves nothing.**

## Verdict: PASS WITH CONDITIONS
Moving to Identity is a sound simplification. Hashing, the security stamp and cookie protection now come from maintained framework code, and every control from the v1.1 review table is still specified and still tested. These still hold:
- server-side revocation on sign-out (TC-005);
- revocation of all sessions on role change, deactivation and password set (TC-015/018/019);
- antiforgery (TC-010) and deny-by-default (TC-007/008);
- the fail-closed first admin (TC-004);
- the log allow-list (TC-068) and the never-returned fields (TC-076).

Disabling lockout in favour of throttling is the right call (RV-SEC-29).

**One Major (SEC-02).** The per-username throttle can be bypassed by changing the letter case of the username, because sign-in is case-insensitive (TC-001). SEC-02 is in the skill's "conditions" group, so the verdict is PASS WITH CONDITIONS.

**The Minors** are places where Identity's defaults or its `SessionStore` mechanics differ from what ADR-007 promises, and the ADR does not say so. If they are not written into T-04's design note, the agent may ship framework defaults.

## Endpoint × role (auth and users rows, api-contract v1.2:11–20, :34, :36)
| Endpoint | Anonymous | Viewer | Admin | Test |
|---|---|---|---|---|
| GET /auth/antiforgery, POST /auth/login | allowed (🌐) | allowed | allowed | TC-010, TC-001–003, TC-009 |
| POST /auth/logout, GET /auth/me | 401 | allowed | allowed | TC-005, TC-008 |
| /users (all verbs), password set | 401 | 403 | allowed (R-05 server-side) | TC-007, TC-008, TC-016/017 |

The matrix is unchanged by D-34. Deny-by-default `FallbackPolicy` (ADR-007:61) still holds.

## Checklist results (delta)
| ID | Result | Evidence |
|---|---|---|
| SEC-01 | ✅ | Identity `PasswordHasher` (PBKDF2), ADR-007:29. Minimum 8 (A-04), api-contract:72, TC-011 |
| SEC-02 | ❌ Major | Generic error for all cases (api-contract:13, TC-002/003). The throttle key is not normalised (RV-SEC-31). Identity gaps: RV-SEC-33 |
| SEC-03 | ✅ | Fail-closed first admin, ADR-007:62, TC-004 |
| SEC-04 | ✅ (design) / Minor | `HttpOnly`/`Secure`/`Strict`, revocation, 8 h/12 h: ADR-007:22, :31, :37; TC-005, TC-067, TC-078. Gaps in store mechanics and lifetime tests: RV-SEC-32, RV-SEC-34 |
| SEC-05 | ✅ | Per-request read of session + user + stamp, never cached (ADR-007:31, architecture:56). Rows revoked in the same transaction (ADR-007:32). TC-015/018/019 |
| SEC-06 | ✅ | Unchanged (ADR-007:57, TC-010) |
| SEC-07/08 | ✅ | Unchanged (ADR-007:59, :61) |
| SEC-14 | ✅ | Session ids and security stamp are never returned (api-contract:59–60, TC-076) |
| SEC-17 | ✅ | TC-068 |
| Others | N/A | Outside the D-34 delta |

## Findings
| ID | Severity | Finding | Evidence | Required action | Owner / due |
|---|---|---|---|---|---|
| RV-SEC-31 | **Major** (SEC-02) | **The per-username throttle can be bypassed by changing the letter case of the username.** Usernames are `citext` and sign-in is case-insensitive by design (TC-001 signs in with "another letter case"). The throttle counts "5 failures per username + client IP" but never says the key is the *normalised* username. If the partition key is the raw string, an attacker gets 5 guesses for every case variant: "admin" alone has 32, so 160 guesses per 15 min per IP, and more with Unicode case variants. The only remaining cap is 20 attempts per IP per minute. TC-009 would not catch this | ADR-007:33, :60. data-model:63 (citext). TC-001 test-cases:10. TC-009 test-cases:18 | Key the failure counter on the same normalised form that Identity uses for lookup (`NormalizedUserName`: upper-invariant, trimmed). Add a case to TC-009: 5 failures with mixed-case variants of one username → 429 | AI Lead / T-04 design note, before S1 merges |
| RV-SEC-32 | Minor (SEC-04) | **ADR-007 and the data model do not describe the same session mechanism.** (1) ADR-007:18 still says the "ticket is self-contained and encrypted" in the cookie, and :22 / :54 say the cookie carries "user id and session id". With `ITicketStore` (:31) the cookie carries only the store key, and the ticket lives on the server. (2) `user_sessions` (data-model:96–103, ER :41–47) has no column for the serialised ticket, and nothing says that `RetrieveAsync` instead rebuilds the principal from the `users` row. (3) The `users` "Identity mapping" (data-model:57) lists no mapping: normalised username, how the single `role` column becomes the role claim, the stamp type (Identity uses a string, the column is `uuid`), and which store interfaces are implemented (password, security stamp, role; no lockout or e-mail) | as cited | Pick one: store the ticket (`ticket bytea`, protected) or rebuild it from `users` on each read; the second is simpler and FR-08-exact. Write the choice in ADR-007 and the data model. Fix :18/:22/:54 (QR-09). Add the mapping lines | AI Lead / T-04 design note |
| RV-SEC-33 | Minor (SEC-02/04/05) | **Identity defaults that contradict approved rules are not listed as configuration.** ADR-007 shows "Our code: —" for sign-in (:30), but the defaults are: password complexity (digit, upper case, symbol) vs A-04 "minimum 8" (SRS:149); `AllowedUserNameCharacters` ASCII-only vs A-06 "letters (any language)" (SRS:151, api-contract:70); cookie `ExpireTimeSpan` 14 days and `SameSite=Lax`; `SecurityStampValidator` every 30 min. Identity also does not provide: a *failure* counter (the ASP.NET Core rate limiter counts requests, not failures, and cannot read the username without buffering the body); equal timing for unknown usernames (TC-002 "same timing class"; `PasswordSignInAsync` returns early when the user does not exist); and mapping of inactive users to the generic error (`NotAllowed` is a separate result, TC-003). TC-067/078/018 catch the cookie and stamp defaults. **No TC catches the ASCII-username default**, and only TC-011's choice of password would catch the complexity default | ADR-007:29–33, :60. TC-002, TC-003, TC-011, TC-077 | Add a "configuration over Identity defaults" list to ADR-007 / the T-04 note. Add an Arabic username case to TC-011 or TC-013 | AI Lead / T-04 |
| RV-SEC-34 | Minor (SEC-04) | **The idle limit could sign out active users early, and no test would catch it.** With `SessionStore`, cookie authentication calls `RenewAsync` only when the sliding window is refreshed (after half of `ExpireTimeSpan`, i.e. ≥ 4 h), not on every request. If `last_seen_at` is updated only there, a user active at 3 h 59 m is treated as idle since sign-in and gets a 401 at 8 h. TC-078 has only negative cases (idle 8 h → 401; > 12 h → 401), so this would pass | data-model:101. ADR-007:31, :42. TC-078 test-cases:138 | Update `last_seen_at` in the per-request read (throttled, e.g. once a minute). Add positive cases to TC-078: activity at 7 h 59 m keeps the session; 11 h 59 m of continuous use is still valid | AI Lead / T-04 |
| RV-SEC-35 | Minor (SEC-02) | **"Client" is undefined.** Behind a reverse proxy or a load balancer (ADR-012:20), `RemoteIpAddress` is the proxy. Everyone then shares the 20-per-minute IP partition, and one attacker can make sign-in return 429 for all users. If `X-Forwarded-For` is trusted without `KnownProxies`, the attacker can spoof it to bypass the limit. The limiter is also in memory, so with N instances the limits multiply by N. Field staff behind one carrier NAT share a partition | ADR-007:33, :60. ADR-012:20, :51 | State: `ForwardedHeaders` only from configured known proxies; limits are per instance until a shared store is needed (record this next to the ADR-012 stage-2 enablers) | AI Lead / T-04, ADR-012 |
| RV-SEC-36 | Note | **Residual risk of having no lockout.** A password-spraying attacker with many IPs gets 5 guesses per IP per 15 min on one username, without limit. This is acceptable for an internal 50-user system with a minimum of 8 characters, but the risk is not written down | ADR-007:33 | Record it as an accepted risk. Optionally add a per-username slow-down that cannot lock anyone out (e.g. a delay after 50 failures per hour from any IP) | AI Lead |
| RV-SEC-37 | Note | **Two loose ends.** (a) `user_sessions` rows are never purged. (b) Identity changes the security stamp when the username changes (`SetUserNameAsync`), so an admin who edits his own username is signed out. That is safe, but surprising, and it is not in api-contract:18 | data-model:96–103. api-contract:18 | Purge expired/revoked rows on start-up or sign-in. Document the self-rename sign-out, or keep the stamp on rename | AI Lead / T-04, T-07 |

**Counts:** Blocker 0 · Major 1 · Minor 4 · Note 2.

## Abuse cases (design walk)
| Case | Result |
|---|---|
| Replay the cookie after sign-out | Refused: row revoked, TC-005 ✅ |
| Role change mid-session | All sessions revoked → 401, then the new role applies after sign-in. TC-019 ✅ |
| Sign-in after deactivation | Generic error, TC-003. Needs the mapping in RV-SEC-33 |
| Brute force on the admin from one IP | Bypassable by case variants (RV-SEC-31) |
| Lock the admin out | Impossible: no lockout ✅ |
| CSRF on a write with a token issued before sign-in | Refused, TC-010 ✅ |

## Follow-ups
RV-SEC-31…35 go into T-04's design note and TCs (TC-009, TC-011/013, TC-078). RV-SEC-31 is the condition. They are re-checked by the planned security run after S4 (WORKFLOW:40). For T-04 code this means after the fact: the AI Lead should read T-04's PR against this list.
