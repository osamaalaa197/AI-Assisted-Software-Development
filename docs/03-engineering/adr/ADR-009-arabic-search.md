# ADR-009 — Arabic-aware partial search
**Status:** Proposed for G3 · **Decision owner:** Osama Alaa (AI Lead) — AI proposal, confirmed by the AI Lead when the G3 pack is sent (RV-GT-21) · **Drivers:** FR-27, FR-28, NFR-04 · **Date:** 2026-12-11

## Context
Users search by part of a name or asset number (FR-27). Arabic text must match regardless of diacritics, tatweel and letter variants (FR-28, Q39) without changing stored data, within 2 s at 10,000 assets (NFR-04).

## Options
| Option | For | Against |
|---|---|---|
| **A. Stored `search_text` column = normalised(name) + asset number; `pg_trgm` GIN index; query `ILIKE %normalised(q)%`** | Exact FR-28 rules (diacritics, tatweel, أ/إ/آ→ا, ة→ه, ى→ي, ؤ→و, ئ→ي) applied the same way on write and read; partial matches use the index; original data untouched | Column must be updated on every save (done in one place) |
| B. PostgreSQL full-text search | Ranking | Word-based, not partial; Arabic dictionary does stemming we did not ask for |
| C. Collation / `unaccent` | No extra column | Does not cover all FR-28 letter variants |

## Decision
**A.** The normaliser is one C# class with unit tests for every FR-28 rule; the same rules exist in the front-end only for highlighting.

## Consequences
+ Search under 2 s at 10,000 assets (verified in T-30, TC-060). − Rule changes need a one-off re-computation (migration).

## Verification
How this decision is proven in practice: TC-055 (each FR-28 rule, unit + API), TC-056, TC-060 (≤ 2 s at 10,000 assets).
