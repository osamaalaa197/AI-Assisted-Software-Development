# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users
- **System admin (مدير النظام):** registers and edits field assets, often on a phone standing next to the asset (outdoors, daylight), and manages categories and user accounts from a desk. Field and office use are roughly equal (confirmed by Osama Alaa, 2026-12-11).
- **Viewer (مستخدم الاستعراض):** finds assets, reads their condition on the map and the dashboard; mostly desk, sometimes phone.

## Product Purpose
GeoAssets lets a Saudi public-utilities authority keep one inventory of field assets (street lights, trees, signboards, …) with location, photo and condition, see them on one map, and avoid registering the same physical asset twice. Success: an asset can be registered in the field in under a minute, found by name or number in seconds, and the condition picture (good / needs maintenance / out of service) is readable at a glance.

## Positioning
Built for registering assets where they stand: the map pin is required, the location must be inside Saudi Arabia, and a same-category asset within 10 m raises a warning before saving. Arabic first, bilingual everywhere.

## Operating Context
Phones in sunlight on site; desktop browsers in the office. Latest Chrome, Edge, Safari, Firefox. No offline mode. Used by up to 50 accounts, ~10,000 active assets at launch.

## Capabilities and Constraints
Approved scope is the SRS v1.0 (docs/01-business-analysis/SRS.md) and BO answers Q1–Q72 + C-01–C-11. Fixed three statuses; one photo (JPG/PNG ≤ 5 MB); soft delete; Arabic default with English toggle, RTL/LTR; Gregorian DD/MM/YYYY, Riyadh time; digits follow the UI language, asset numbers and coordinates stay Latin (D-11). No paid services or licences without BO approval (Q71). Proposals beyond scope are CR-01…03 (docs/decisions/change-requests.md).

## Brand Commitments
No authority logo or palette supplied. It must read as a **Saudi government work tool** (confirmed 2026-12-11). It must **not** look like a ready-made SaaS template (look-alike cards, big icon numbers, soft gradients and shadows) and must **not** feel playful or colour-heavy like a consumer app.

## Evidence on Hand
Mock data only (160 synthetic assets in the prototype). No real photos, logo, testimonials or figures; do not invent any.

## Product Principles
1. The task first: a field user finishes registration with one hand and no guessing.
2. Condition is never colour alone: shape + colour + word.
3. One result set: filters, list and map always agree.
4. Warn, don't block, except for hard rules (required fields, inside KSA).
5. Arabic is the original, not a translation.

## Accessibility & Inclusion
WCAG 2.1 AA contrast, keyboard reachable, legible in direct sunlight, ≥44 px touch targets.
