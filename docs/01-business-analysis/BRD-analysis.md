# Phase 01 — BRD Analysis

> **Historical working document (written for SRS v0.1).** The FR numbers in §3 below are the **v0.1** numbers and do **not** match the approved SRS v1.0. The authoritative mapping is [SRS v1.0 § 11 — BRD → BR → FR/NFR → FEAT](SRS.md#11-requirement-origin-brd--br--frnfr--feat). Kept unchanged as evidence of the analysis process.

## 1. Summary (in 10 lines)
A public-utilities authority in Saudi Arabia needs a **simple web application** to inventory field assets (street lights, trees, signs …), record each asset's data, photo and **geographic location**, and track its **condition**. Two roles exist: a **System Admin** who manages assets and categories and sees indicators, and a **Viewer** who can browse, search and see assets on a map but not change them. Core value: one reliable register of where every asset is and what condition it is in, **without duplicates**. The system must be bilingual (Arabic/English), work on desktop and mobile browsers, serve ~50 users and ~10,000 assets at start, and protect data through role-based permissions.

## 2. Actors
| Actor | BRD source | Capabilities |
|---|---|---|
| System Admin (مدير النظام) | Users §1 | Manage assets & categories, see all data & indicators |
| Viewer (مستخدم الاستعراض) | Users §2 | View, search, browse on map. Read-only |

## 3. Requirement extraction (BRD sentence → requirement)
| BRD statement | Requirement IDs |
|---|---|
| حصر الأصول وتسجيل بياناتها ومواقعها ومتابعة حالتها | BR-01, BR-02, BR-03 |
| نوعان من المستخدمين + صلاحيات | FR-01, FR-02, FR-03 |
| تسجيل الأصول وإدارتها + الحقول الثمانية | FR-04 … FR-11 |
| حالات الأصول الثلاث | FR-04 (status enum), FR-17 |
| إضافة وتعديل وحذف (مدير النظام) | FR-04, FR-06, FR-07 |
| إدارة التصنيفات | FR-12, FR-13 |
| تحديد الموقع عند التسجيل | FR-14, FR-15 |
| عرض جميع الأصول على الخريطة | FR-16 |
| التمييز حسب الحالة | FR-17 |
| عرض بيانات الأصل عند اختياره | FR-18 |
| البحث والتصفية | FR-19 |
| التعرف على الأصول المتقاربة | FR-20 |
| لوحة المؤشرات (3 مؤشرات) | FR-21 |
| Web Application | NFR-01 |
| عربي / إنجليزي | FR-22, NFR-02 |
| كمبيوتر وجوال عبر المتصفح | NFR-03 |
| داخل المملكة | FR-15, NFR-04 |
| 50 مستخدم / 10,000 أصل | NFR-05, NFR-06 |
| تجربة بسيطة وسهلة | NFR-07 |
| حماية البيانات والصلاحيات | FR-02, NFR-08, NFR-09 |

## 4. Gaps & ambiguities → resolved
The BRD was clear on *what* but silent on many *how* details. 72 questions were prepared across 12 areas (assets, categories, statuses, map, proximity, dashboard, search, users, performance, hosting, language, scope, constraints), each with a recommendation and rationale ([spreadsheet](source/BA-questions-recommendations.xlsx)). The BO answered all 72 and added 11 clarifications on 2026-12-11 ([bo-queries.md](../decisions/bo-queries.md)). Key outcomes:

| Topic | BO decision |
|---|---|
| Asset number | Auto-generated, unique incl. archived, read-only |
| Delete | Soft delete (archive); archived assets hidden everywhere |
| Proximity | Same category, active, ≤ 10 m, warning only, also on edit of location/category |
| Dashboard | Visible to Admin and Viewer |
| Users | Admin-managed, username login (case-insensitive), no self sign-up / reset |
| Search | Partial, Arabic-letter and diacritic insensitive; filters incl. date range |
| Scope cuts | No maintenance, notifications, import, bulk, integrations, SSO, audit log, offline |
| Constraints | Free services preferred; runnable deliverable, not production hosting |

## 5. Domain model (draft)
```mermaid
erDiagram
    CATEGORY ||--o{ ASSET : classifies
  USER { id uuid; full_name text; username text; password_hash text; role enum; is_active bool }
  CATEGORY { id uuid; name_ar text; name_en text }
  ASSET { id uuid; asset_number text; name text; category_id fk; status enum; latitude decimal; longitude decimal; photo_path text; notes text; registered_at timestamp; is_archived bool; updated_at timestamp }
```
- Status enum: `GOOD` (بحالة جيدة), `NEEDS_MAINTENANCE` (يحتاج إلى صيانة), `OUT_OF_SERVICE` (خارج الخدمة).
- Coordinates: WGS84 (EPSG:4326), point geometry.

## 6. Risks
| Risk | Mitigation |
|---|---|
| Map with 10k markers is slow on mobile | Marker clustering; load lightweight marker payload |
| Duplicate rule too strict/loose | BO fixed 10 m, same category, warning only |
| Arabic RTL breaks layouts | Design RTL-first, test both directions |
| Scope creep (maintenance tickets, imports) | Explicit out-of-scope list approved at G1 |
