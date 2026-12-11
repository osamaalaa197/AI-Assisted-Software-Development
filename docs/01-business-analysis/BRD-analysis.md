# Phase 01 — BRD Analysis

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

## 4. Gaps & ambiguities found
The BRD is clear on *what* but silent on several *how* details. Each is raised as a question with a proposed default in [`../decisions/bo-queries.md`](../decisions/bo-queries.md):

| Gap | Why it matters |
|---|---|
| Who creates user accounts? | 50 users need a way to get access; BRD lists roles only |
| Is the asset number typed or generated? | Uniqueness and data-entry errors |
| What is "nearby" for duplicate detection? | Defines the core anti-duplicate rule |
| Is the photo mandatory? How many? | Field workers may not always have a photo |
| Point vs line/polygon locations | Pipes/roads would need lines; BRD examples are all points |
| Can Viewers see the dashboard? | BRD ties indicators to the Admin |
| What happens on delete (asset / category in use)? | Data integrity |
| Reject locations outside Saudi Arabia? | Data quality |
| Default language | First-run experience |
| Import of existing asset data | Could be large hidden scope |
| Change history / audit | Data protection expectations |

## 5. Domain model (draft)
```mermaid
erDiagram
  USER ||--o{ ASSET : "creates / updates"
  CATEGORY ||--o{ ASSET : classifies
  USER { id uuid; name text; email text; password_hash text; role enum; is_active bool }
  CATEGORY { id uuid; name_ar text; name_en text }
  ASSET { id uuid; asset_number text; name text; category_id fk; status enum; latitude decimal; longitude decimal; photo_path text; notes text; registered_at timestamp; created_by fk; updated_by fk; updated_at timestamp }
```
- Status enum: `GOOD` (بحالة جيدة), `NEEDS_MAINTENANCE` (يحتاج إلى صيانة), `OUT_OF_SERVICE` (خارج الخدمة).
- Coordinates: WGS84 (EPSG:4326), point geometry.

## 6. Risks
| Risk | Mitigation |
|---|---|
| Map with 10k markers is slow on mobile | Marker clustering; load lightweight marker payload |
| Duplicate rule too strict/loose | Make radius a config value; warn, don't block |
| Arabic RTL breaks layouts | Design RTL-first, test both directions |
| Scope creep (maintenance tickets, imports) | Explicit out-of-scope list approved at G1 |
