# ADR-003 — Feature folders, controllers, EF Core used directly
**Status:** Proposed for G3 · **Drivers:** CLAUDE.md simplicity rule, NFR-11

## Options
| Option | For | Against |
|---|---|---|
| **A. Feature folders** (`Features/Assets/*`: controller, DTOs, validators, queries) **+ EF Core DbContext used directly** | Everything for a feature is in one place; few files; easy to trace FR → code | Less "textbook layering" |
| B. Clean Architecture (Domain / Application / Infrastructure / API projects, repositories, mediator) | Strong separation | 4 projects and pass-through layers for ~25 endpoints; slower to build and explain |
| C. Minimal APIs | Less ceremony | Validation and filters need extra packages; participant uses controllers |

## Decision
**A.** Business rules that deserve isolation (Arabic normalisation, asset-number format, "last active admin" rule, proximity) live in small pure classes with unit tests.

## Consequences
+ Small, readable codebase. − If the system grows a lot, features can be moved into projects later without a rewrite.
