# ADR-002 — Back-end: ASP.NET Core on .NET 10 (LTS)
**Status:** Proposed for G3 · **Decision owner:** Osama Alaa (AI Lead) — AI proposal, confirmed by the AI Lead when the G3 pack is sent (RV-GT-21) · **v1.1 (2026-12-12)**: team and company context added (BO feedback 4.1) · **Drivers:** Q72, NFR-05, NFR-11 · **Date:** 2026-12-11 · **Evidence:** [technology research §3](../research/2026-12-12-technology-research.md)

## Context
The participant works daily with Visual Studio, .NET and SQL tooling; Node.js and Python are also installed. The BO left the stack to us with a justified choice (Q72). Today (Dec 2026) .NET 8 and .NET 9 are **out of support since 10 Nov 2026**; .NET 10 is the current LTS, supported to **Nov 2028**.

## Options
| Option | For | Against |
|---|---|---|
| **A. ASP.NET Core 10 (C#)** | Participant's strongest skill; built-in auth cookies, antiforgery, rate limiting, ProblemDetails, data validation; mature PostGIS support (Npgsql + NetTopologySuite); LTS to 2028 | Two languages (C# + TypeScript) |
| B. Node.js (NestJS/Express, TypeScript) | One language end to end | Participant less fluent; security middleware assembled from several packages; spatial ORM support weaker |
| C. ASP.NET Core 8 | Familiar | **Out of support** since Nov 2026 — not acceptable for a new system |
| D. Java / Spring Boot | Mature, strong spatial libraries (Hibernate Spatial) | Not a platform the company uses; a second platform to hire for and maintain |

## Decision
**A. ASP.NET Core 10** with controllers.

## Team and company context
The company's teams work with **.NET, React, Oracle and SQL Server**. Choosing .NET means the code can be reviewed, maintained and staffed by people the company already has, and it reuses the company's build, hosting and security practices. This is the deciding factor; the technical points in the table make .NET a good fit but would not by themselves rule out Node.js or Java.

## Consequences
+ The person who must explain and maintain the code knows it best. + Security features are built in, not bolted on. − Front-end is a separate language (TypeScript), see ADR-005.

## Verification
How this decision is proven in practice: CI builds `net10.0`; support dates from the official .NET support policy (checked 2026-12-11: .NET 10 LTS supported to Nov 2028; .NET 8/9 ended 10 Nov 2026).
