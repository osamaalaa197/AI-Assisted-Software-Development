# GeoAssets — الخطة التقنية (ملخص لمالك المنتج)
**الإصدار 6.1 · 14/12/2026 · إعداد: Osama Alaa (AI Lead) · مقدمة مع Gate G3**

> هذا الملف **ملخص يحيل إلى المصادر** ولا يكرر محتواها. كل رقم (مهام، ساعات، اختبارات، تغطية) يُقرأ من المصدر المذكور، لأنه يُولَّد آليًا هناك (قاعدة الجودة QR-04). الإصدار 1.x كان يكرر الخطة بأرقام مكتوبة يدويًا، فاختلفت مع المصدر (D-32).

## 1. سلسلة العمل
Business Analysis ➔ Requirements ➔ Features ➔ Planning ➔ Tasks ➔ Design ➔ Testing ➔ Implementation ➔ Bugs ➔ Releases — النموذج الكامل في [TRACEABILITY.md](../00-methodology/TRACEABILITY.md)، ودورة حياة المهام والـ Features والـ Bugs في [LIFECYCLE.md](../00-methodology/LIFECYCLE.md).

## 2. البنية التقنية
| الموضوع | القرار | المصدر |
|---|---|---|
| الخادم | ASP.NET Core على .NET 10 (LTS) — خبرة الفريق | [ADR-002](adr/ADR-002-backend-aspnet-core-10.md) |
| تنظيم الخادم | مشروع واحد مقسوم بالميزات؛ EF Core هو حد قاعدة البيانات؛ الدخول بـ ASP.NET Core Identity | [ADR-003](adr/ADR-003-clean-architecture.md)، [ADR-007](adr/ADR-007-auth-and-sessions.md) |
| قاعدة البيانات | PostgreSQL + PostGIS (مقارنة مع SQL Server وOracle بمصادر) | [ADR-004](adr/ADR-004-database-postgis.md)، [البحث](research/2026-12-12-technology-research.md) |
| تغيير قاعدة البيانات | ما يتغير فعلًا وتقديره بندًا بندًا | [ADR-013](adr/ADR-013-database-independence.md) |
| الخريطة | Leaflet للعرض، والحسابات الجغرافية في PostGIS؛ ArcGIS مقارَن | [ADR-006](adr/ADR-006-map-and-tiles.md)، [ADR-008](adr/ADR-008-boundary-and-proximity.md) |
| الواجهة | React + TypeScript، الشاشات تُحوَّل من النموذج المقدَّم لاعتماد G2، تنظيم حسب الـ Feature + Design System | [ADR-005](adr/ADR-005-frontend-react.md)، [ADR-014](adr/ADR-014-frontend-architecture.md) |
| المستودع والنشر | Repository واحد، حاوية تطبيق + حاوية قاعدة بيانات | [ADR-015](adr/ADR-015-repository-and-deployment.md) |
| التوسع | ما يُثبت بالاختبار وما هو متوقع، وحدود القياس | [ADR-012](adr/ADR-012-scalability.md) |
الصورة الكاملة: [architecture.md](architecture.md).

## 3. خطة البناء
التصميم التقني لكل مهمة مكتوب **قبل G3** في [task-specs.md](task-specs.md) (القرارات الهندسية محسومة، والمهام الكبيرة مقسمة لأجزاء لكل جزء فحص)، والـ AI agent يبني منه (الاختبارات من حالات الاختبار، الكود، تحويل الشاشة) ويسأل بدل أن يخمّن؛ وأنا أوجّه وأراجع وأجرّب وأدمج — ميزة بميزة (S0 → S10). الوقت محسوب بدقائق من وقتي: الهدف 4–5 ساعات والتقدير الكامل أعلى، وتكلفة الـ agent (وقت تشغيل وtokens وأيام تقويم) مذكورة كتقدير. المهام والاعتماديات والمسار الحرج ونقاط التوقف: [implementation-plan.md](implementation-plan.md) (§0–§0e، §3، §4، §9). بعد الاعتماد يُقاس الإصدار v0.1 ويُرسل الفرق (§7).

## 4. إدارة العمل على GitHub
كل Feature وكل مهمة Issue (تُنشأ وتُحدَّث من الخطة بسكربت، وCI يتحقق من التطابق)، والحالة على GitHub Project board، وملف [issue-map.tsv](../../scripts/github/issue-map.tsv) يربطها بجدول التتبع. التفاصيل: [scripts/github/README.md](../../scripts/github/README.md).

## 5. الأخطاء
كل Bug مربوط بالـ Feature والمهمة والاختبار، ولا يُغلق إلا بعد نجاح إعادة اختبار المشكلة الأصلية واختبارات Regression المتأثرة؛ الـ Feature المقبولة تُعاد فتحها إذا ظهر فيها Bug: [LIFECYCLE.md](../00-methodology/LIFECYCLE.md) §1–§3.

## 6. الإصدارات
v0.1 (S0–S1) · v0.2 (S2–S3) · v0.3 (S4–S6) · v0.4 (S7–S9، كل الوظائف المطلوبة) · v1.0 (S10). كل إصدار صالح للاستخدام وحده؛ الوقت التراكمي (بالدقائق من وقتي) في الخطة §9.

## 7. ضوابط الجودة
فحوصات آلية في CI على كل PR (التغطية، اتساق المستندات، بصمات الملفات المعتمدة، تطابق GitHub مع الخطة، الاختبارات، معمارية الكود، الـ Design System، فحص الوصول الآلي)، ومراجعات مستقلة مرتبطة بالمخاطر فقط (الأمان، GIS، العربية، والبوابة الأخيرة): [WORKFLOW.md](../00-methodology/WORKFLOW.md).

## 8. المخاطر والمطلوب منكم
في طلب الاعتماد: [G3-review.md](G3-review.md).
