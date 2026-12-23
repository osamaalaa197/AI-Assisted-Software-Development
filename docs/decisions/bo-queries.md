# Business Owner Queries & Answers

Questions prepared by the analyst (with AI-assisted recommendations, see [source/BA-questions-recommendations.xlsx](../01-business-analysis/source/BA-questions-recommendations.xlsx)) and answered by the Business Owner on 2026-12-11. The answers are binding inputs to the SRS. **Status: SRS v1.0, built on these answers, was approved by the BO at Gate G1 on 2026-12-11 (decision D-06; approval record: [approvals.md](approvals.md#g1)).**

| ID | Area | Question | BO answer |
|---|---|---|---|
| Q1 | إدارة الأصول | من ينشئ رقم الأصل؟ | رقم الأصل يتم توليده تلقائيًا ولا يمكن تعديله. |
| Q2 | إدارة الأصول | هل رقم الأصل فريد؟ | رقم الأصل فريد على مستوى النظام، بما يشمل الأصول المؤرشفة. |
| Q3 | إدارة الأصول | ما الحقول الإلزامية؟ | الاسم والتصنيف والحالة والموقع إلزامية. الصورة والملاحظات اختيارية. الرقم والتاريخ تلقائيان. |
| Q4 | إدارة الأصول | هل يمكن التسجيل دون صورة؟ | يمكن تسجيل الأصل دون صورة. |
| Q5 | إدارة الأصول | صورة واحدة أم أكثر؟ | صورة واحدة حاليًا، بصيغة JPG أو PNG، وبحد أقصى 5 MB. |
| Q6 | إدارة الأصول | ما البيانات القابلة للتعديل؟ | يمكن تعديل جميع البيانات باستثناء رقم الأصل وتاريخ التسجيل. |
| Q7 | إدارة الأصول | هل يمكن تغيير التصنيف؟ | يمكن للمدير تغيير التصنيف دون اشتراط الاحتفاظ بتاريخ التغييرات. |
| Q8 | إدارة الأصول | حذف نهائي أم منطقي؟ | حذف منطقي Soft Delete، دون الحاجة إلى واجهة لاسترجاع الأصول المحذوفة حاليًا. |
| Q9 | إدارة الأصول | هل نحتفظ بتاريخ التعديلات؟ | سجل تعديلات بيانات الأصل غير مطلوب حاليًا، دون استبعاد السجلات التقنية والأمنية عند الحاجة. |
| Q10 | التصنيفات | التصنيفات ثابتة أم قابلة للإدارة؟ | التصنيفات قابلة للإدارة بواسطة المدير. |
| Q11 | التصنيفات | هل الاسم بالعربي والإنجليزي؟ | الاسم العربي والإنجليزي إلزاميان، ولا يسمح بتكرار الاسم باللغة نفسها. |
| Q12 | التصنيفات | هل يمكن تعديل الاسم؟ | يمكن تعديل اسم التصنيف مع الاحتفاظ بارتباطاته. |
| Q13 | التصنيفات | حذف تصنيف مرتبط بأصول؟ | يمنع حذف التصنيف المرتبط بأي أصل، بما يشمل الأصول المؤرشفة. |
| Q14 | التصنيفات | هل لكل تصنيف أيقونة؟ | لا يشترط تخصيص أيقونة لكل تصنيف، وطريقة التمثيل البصري قرار تصميمي. |
| Q15 | الحالات | هل الحالات ثابتة؟ | الحالات الثلاث المذكورة في المتطلبات ثابتة. |
| Q16 | الحالات | من يغير الحالة؟ | المدير فقط يستطيع تغيير الحالة. |
| Q17 | الحالات | هل نسجل تاريخ ومستخدم التغيير؟ | لا يشترط الاحتفاظ بتاريخ تغييرات الحالة أو المستخدم الذي قام بالتغيير ضمن النطاق الحالي. |
| Q18 | الحالات | هل يلزم سبب تغيير الحالة؟ | لا يشترط تسجيل سبب مستقل لتغيير الحالة. |
| Q19 | الخريطة | هل توجد بنية GIS حالية؟ | لا يشترط التكامل مع بنية GIS موجودة في المهمة الحالية. |
| Q20 | الخريطة | ما مزود الخرائط؟ | اختيار مزود الخرائط قرار تقني، مع مراعاة التراخيص والتكلفة وتغطية المملكة. |
| Q21 | الخريطة | كيف يحدد المدير الموقع؟ | تحديد الموقع من الخريطة إلزامي، واستخدام GPS اختياري، ولا يشترط إدخال الإحداثيات يدويًا. |
| Q22 | الخريطة | هل تعرض كل الأصول عند الفتح؟ | تعرض الخريطة الأصول النشطة، وآلية تحميل البيانات قرار تقني. |
| Q23 | الخريطة | هل لكل حالة لون؟ | يجب التمييز بصريًا بين الحالات الثلاث، وطريقة التمييز قرار تصميمي. |
| Q24 | الخريطة | ماذا يظهر عند اختيار Marker؟ | تظهر بيانات الأصل عند اختياره على الخريطة. |
| Q25 | الخريطة | هل نحتاج Clustering؟ | استخدام Clustering قرار تقني حسب الحاجة. |
| Q26 | الخريطة | هل نبحث داخل منطقة مرسومة؟ | البحث داخل منطقة مرسومة خارج النطاق الحالي. |
| Q27 | الخريطة | هل نحتاج قياس المسافة؟ | أدوات قياس المسافات للمستخدم خارج النطاق الحالي. |
| Q28 | التكرار المكاني | ما مسافة اعتبار الأصل قريباً؟ | مسافة التقارب 10 أمتار أو أقل، ولا يشترط توفير إعداد لتعديلها. |
| Q29 | التكرار المكاني | هل المقارنة لكل الأنواع أم نفس التصنيف؟ | المقارنة مع الأصول النشطة من نفس التصنيف فقط. |
| Q30 | التكرار المكاني | ماذا يحدث عند اكتشاف أصل قريب؟ | إظهار تحذير دون منع التسجيل. |
| Q31 | التكرار المكاني | هل يمكن تجاوز التحذير؟ | يمكن تجاوز التحذير دون اشتراط تسجيل سبب. |
| Q32 | لوحة المؤشرات | من يرى Dashboard؟ | متاحة للمدير ومستخدم الاستعراض. |
| Q33 | لوحة المؤشرات | ما المؤشرات المطلوبة؟ | إجمالي الأصول النشطة، والأعداد حسب التصنيف والحالة. |
| Q34 | لوحة المؤشرات | هل نحتاج Charts؟ | طريقة عرض المؤشرات والرسوم البيانية قرار تصميمي. |
| Q35 | لوحة المؤشرات | هل نحتاج فلاتر؟ | لا يشترط توفير فلاتر إضافية خاصة بلوحة المؤشرات. |
| Q36 | لوحة المؤشرات | تصدير Excel/PDF؟ | تصدير Excel وPDF خارج النطاق الحالي. |
| Q37 | لوحة المؤشرات | كيف تتحدث Dashboard؟ | تعرض البيانات المحدثة عند فتح اللوحة، ولا يشترط التحديث اللحظي. |
| Q38 | البحث | ما حقول البحث؟ | البحث بالاسم ورقم الأصل، والفلترة بالتصنيف والحالة ونطاق تاريخ التسجيل. |
| Q39 | البحث | هل يدعم جزءاً من الاسم؟ | البحث الجزئي مطلوب، مع تجاهل اختلافات الحروف العربية والتشكيل أثناء البحث دون تغيير البيانات الأصلية. |
| Q40 | البحث | هل يمكن دمج عدة فلاتر؟ | يمكن الجمع بين الفلاتر، وتنعكس النتائج على القائمة والخريطة. |
| Q41 | البحث | Pagination أم Infinite Scroll؟ | طريقة تقسيم النتائج قرار تصميمي وتقني. |
| Q42 | البحث | هل نرتب النتائج؟ | توفير ترتيب افتراضي واضح، ولا يشترط توفير خيارات ترتيب متعددة. |
| Q43 | المستخدمون | كيف ينشأ أول Administrator؟ | يتم توفير أول حساب مدير عند تهيئة النظام، وطريقة التنفيذ قرار تقني. |
| Q44 | المستخدمون | هل المدير ينشئ Viewer؟ | المدير ينشئ ويدير حسابات المستخدمين، ولا يوجد تسجيل ذاتي. |
| Q45 | المستخدمون | هل يوجد أكثر من Administrator؟ | يسمح بأكثر من مدير، مع ضمان وجود مدير نشط واحد على الأقل دائمًا. |
| Q46 | المستخدمون | هل لكل مستخدم حساب؟ | حساب مستقل لكل مستخدم. |
| Q47 | المستخدمون | هل نحتاج استعادة كلمة المرور؟ | المدير يستطيع تغيير كلمات مرور المستخدمين، ولا يشترط توفير استعادة ذاتية لكلمة المرور. |
| Q48 | المستخدمون | هل نستخدم SSO/Entra ID؟ | SSO وEntra ID خارج النطاق الحالي. |
| Q49 | المستخدمون | هل نحتاج Audit Log؟ | Business Audit Log غير مطلوب، مع مراعاة السجلات التقنية والأمنية عند الحاجة. |
| Q50 | الأداء | 50 مستخدماً: إجمالي أم متزامن؟ | المطلوب دعم 50 حساب مستخدم، وليس اشتراط وجود 50 مستخدمًا متزامنًا. |
| Q51 | الأداء | 10,000 أصل: بداية أم حد أقصى؟ | 10,000 أصل نشط تمثل حجم الاستخدام الأولي وليست الحد الأقصى الدائم للنظام. |
| Q52 | الاستضافة | داخل الشبكة أم الإنترنت؟ | الاستضافة الإنتاجية خارج نطاق المهمة الحالية. |
| Q53 | الاستضافة | هل البيانات يجب أن تستضاف داخل السعودية؟ | لا يشترط تحديد موقع الاستضافة الإنتاجية في المهمة الحالية. |
| Q54 | الاتصال | هل يجب العمل دون إنترنت؟ | العمل دون اتصال بالإنترنت خارج النطاق. |
| Q55 | الاعتمادية | ما متطلبات النسخ الاحتياطي؟ | آلية النسخ الاحتياطي قرار هندسي، ولا توجد مستهدفات RPO/RTO محددة. |
| Q56 | التوافق | ما المتصفحات؟ | آخر الإصدارات المستقرة من Chrome وEdge وSafari وFirefox. |
| Q57 | الأجهزة | هل الموبايل Responsive؟ | Responsive Web يدعم الكمبيوتر والموبايل. |
| Q58 | الأداء | هل توجد أهداف زمنية؟ | مستهدف فتح الصفحات خلال 3 ثوانٍ والبحث والفلترة خلال ثانيتين، في ظروف اختبار مناسبة وموثقة. |
| Q59 | اللغة | هل البيانات ثنائية اللغة؟ | واجهة عربية وإنجليزية، وأسماء التصنيفات باللغتين، أما اسم الأصل والملاحظات فحقل واحد يقبل أي لغة. |
| Q60 | اللغة | ما اللغة الافتراضية؟ | العربية هي اللغة الافتراضية، مع إمكانية التبديل والاحتفاظ بالاختيار على الجهاز. |
| Q61 | اللغة | هل نحتاج RTL؟ | دعم RTL وLTR. |
| Q62 | اللغة | تنسيق التواريخ والأرقام؟ | التاريخ ميلادي بصيغة DD/MM/YYYY وبتوقيت الرياض، وتنسيق الأرقام بما يتناسب مع لغة الواجهة. |
| Q63 | النطاق | هل النظام يدير الصيانة؟ | إدارة أوامر الصيانة خارج النطاق الحالي. |
| Q64 | النطاق | هل نحتاج Notifications؟ | الإشعارات خارج النطاق الحالي. |
| Q65 | النطاق | هل نحتاج Excel Import؟ | استيراد Excel خارج النطاق الحالي. |
| Q66 | النطاق | هل نحتاج Bulk Operations؟ | Bulk Operations خارج النطاق الحالي. |
| Q67 | النطاق | هل توجد تكاملات؟ | التكاملات الخارجية خارج النطاق الحالي. |
| Q68 | النطاق | هل توجد وظائف أخرى؟ | الالتزام بالمتطلبات والقرارات المعتمدة، مع إمكانية تقديم مقترحات إضافية للتطوير مستقبلًا. |
| Q69 | القيود | هل يوجد موعد تسليم؟ | الالتزام بالمدة المحددة للمهمة. |
| Q70 | القيود | MVP أم Production-ready؟ | المطلوب نسخة متكاملة قابلة للتشغيل والاختبار والتسليم، دون اشتراط تجهيز بيئة إنتاج مؤسسية. |
| Q71 | القيود | هل توجد ميزانية أو قيود على الخدمات؟ | يفضل عدم الاعتماد على خدمات مدفوعة، وأي تكلفة أو ترخيص خاص يحتاج إلى موافقة مسبقة. |
| Q72 | القيود | هل يوجد تفضيل تقني؟ | اختيار التقنيات والأدوات المناسبة مسؤوليتك، مع توضيح المبررات والبدائل في المرحلة الهندسية. |

## Additional clarifications from the BO

| ID | Clarification |
|---|---|
| C-01 | يطبق التحقق من التقارب أيضًا عند تعديل موقع الأصل أو تصنيفه، مع استبعاد الأصل الجاري تعديله من المقارنة. |
| C-02 | أسماء المستخدمين فريدة وغير حساسة لحالة الأحرف، وكلمات المرور حساسة لحالة الأحرف. |
| C-03 | يمكن للمدير تعديل بيانات المستخدمين وأدوارهم وإيقاف الحسابات وإعادة تفعيلها دون حذفها نهائيًا. ولا يستطيع المدير إيقاف حسابه أو تغيير دوره بنفسه. |
| C-04 | عند إيقاف مستخدم أو تغيير صلاحياته، يجب أن ينعكس ذلك على الطلبات المحمية التالية. |
| C-05 | الحد الأقصى لاسم الأصل 100 حرف، والملاحظات 1,000 حرف. |
| C-06 | يسمح بتكرار أسماء الأصول. |
| C-07 | تاريخ التسجيل يولده النظام تلقائيًا ولا يمكن تعديله. |
| C-08 | يجب أن يكون موقع الأصل داخل الحدود الجغرافية للمملكة العربية السعودية. |
| C-09 | الأصول المؤرشفة لا تظهر في القوائم أو الخريطة أو البحث أو المؤشرات. |
| C-10 | التقاط الصور مباشرة من كاميرا الهاتف تحسين اختياري وليس متطلبًا إلزاميًا. |
| C-11 | اعتماد الإجابات والقرارات لا يعني اعتماد مرحلة Business Analysis بالكامل قبل مراجعة مخرجاتها. |

## Open questions raised during Phase 03 (pending BO)
| # | Question | Why it matters | Proposed default → answer |
|---|---|---|---|
| Q73 | Which KSA boundary should decide "inside the Kingdom"? An official boundary file from a government source, or an open OpenStreetMap-derived boundary (licence ODbL, attribution required)? And how far into the sea should coastal assets (piers, lighthouses, sea signs) be accepted? | C-08 needs a concrete polygon; the source decides accuracy, licence and coastal edge cases (ADR-008 v1.1) | **Answered 2026-12-13 (BO feedback 3 §5):** choosing the source is an engineering decision; no added tolerance without BO approval. → ADR-008 v3.0. **BO decision 2026-12-14:** check against the approved geographic extent of the Kingdom; no tolerance and no exclusion of water or coastal/marine structures; A-02 revised accordingly |
| Q74 | A signed-in session ends after **8 h without activity** and in any case **12 h after sign-in**. Is that acceptable for field staff? | Security vs convenience (ADR-007 v1.1, TC-078) | **Answered 2026-12-13 (BO feedback 3 §5):** engineering decision → ADR-007 v2.0 "Session lifetime": 8 h idle / 12 h absolute with reasons, risks and TC-078 |
| Q75 | Which map tile source should production use? (a) Esri basemaps — free up to 2 M tiles/month, then paid; (b) a commercial OSM-based provider; (c) self-hosted map of Saudi Arabia. The public OpenStreetMap server has no service guarantee and may block heavy use. | Production reliability and cost (ADR-006 v2.0, Q71) | **Answered 2026-12-13:** the trial map source is the AI Lead's responsibility, nothing paid without approval, enterprise production out of scope → ADR-006 v2.1: OSM standard tiles with attribution |
| Q76 | Will the company's DBAs support PostgreSQL in production, or must production use SQL Server / Oracle? | The team has no PostgreSQL experience; ADR-004 v2.0 chose PostgreSQL; a move costs ≈ 3.5 days (ADR-013 v2.0) | **Answered 2026-12-13:** no database is imposed; choose after studying requirements, team, operations, maintenance, cost, growth → ADR-004 v3.0: PostgreSQL + PostGIS |
| Q77 | **For acceptance in the v0.1 report (T-02, D-44):** (1) the boundary source check's land-border measurement was corrected so it compares only the stretch of border both sources describe (1 km limit unchanged); (2) the Saudi–Jordan and Saudi–Iraq borders are checked with control points (Haql, Al Haditha, Tabuk for Jordan; Arar, Rafha for Iraq) instead of the 1 km comparison, because the second source's files for them are coarse (Jordan: a Wikipedia-based file, up to 3.2 km off; Iraq: a generalised world map, up to 5.9 km off) — cases the approved ADR-008 did not list; (3) two near-border control points are settlement and border-guard-post records (Markaz al Mahafir for Iraq, Al Kharkhayr for Yemen), used because the gazetteer has no record for the Jadidat Arar or Al Wadiah crossings; the western Saudi–Yemen mountain sector, where the sources disagree, has no near-border point (D-45). Do you accept all three? | The approved boundary check (ADR-008 v3.1, TC-085) is applied in a corrected form; the Jordan and Iraq cases and the substitutions are new | **Pending** — to be presented in the v0.1 report |
| Q78 | Asset delete (SCR-07, FR-14, UF-04) | **Which delete confirmation text do you approve?** The app shows: the title «Delete this asset?» (AR «حذف هذا الأصل؟», `ar.json` line 50), the buttons «Delete» / «حذف», the asset name, and the body «<number> will be removed from lists, the map and the dashboard.» (EN `en.json` line 44; AR «سيُحذف <number> من القوائم والخريطة ولوحة المؤشرات.», `ar.json` line 48). Code: `web/src/features/assets/details/ArchiveAssetDialog.tsx` lines 33–36. The approved UI spec (§6) has no delete-confirmation row, and SCR-07 (`screen-specs.md`) only says the wording uses "delete" and that archiving is internal (UF-04). **Needed:** the approved title, body and button text in English and Arabic, or confirmation that the current text stands. No text was changed. | **Pending** — the AI will not change the text until the BO answers. Source: ui-spec §6 has no row for it; screen-specs SCR-07 |
| Q79 | Asset form, proximity panel (SCR-08, FR-26) | **Should the proximity panel show the note «Make sure it is not the same asset. You can save anyway, move the marker, or open the existing asset.» under the list when assets are found?** The prototype shows it (`docs/02-product-design/prototype/index.html`, the match state, line 1057, key `proxNote` in the EN and AR text at lines 584 and 544). The app does not render it (`web/src/shared/lib/i18n/en.json` line 138 has the text; the ProximityPanel does not use it). Neither SCR-08 in `docs/02-product-design/screen-specs.md` nor the proximity rows of ui-spec §6 (lines 89–93) mention it. **Needed:** yes or no, and if yes, the approved EN and AR text. No change has been made. | **Pending** — the AI will not change the panel until the BO answers. Source: screen-specs SCR-08 and ui-spec §6 do not specify it; the prototype does |
| Q80 | Touch targets below 44 px outside buttons and fields (NFR-10, TC-071, ui-spec §6 and RV-AR-10; found in the T-17 round-4 DOM measurement) | **Which of these must be at least 44 × 44 px on a 390 px screen, and which accessibility standard applies to them?** Measured in the app at 390 px: (1) map cluster markers, `.cl.s1` 34 × 34 px and `.cl.s2` 40 × 40 px (`web/src/features/assets/components/asset-map.css` line 28), `role=button`, on the map; (2) the back link on the asset form, `.back` (`features/assets/components/asset-form.css` line 6, 14 px text), 21 px tall, a standalone text link; (3) the brand link in the header, `a.brand` (`shared/ui/brand.css`), 32 px tall, logo and app name; (4) the OpenStreetMap attribution link in the map, 14 px, `.leaflet-control-attribution a`, inside the attribution text line. The written rules: ui-spec §182 «≥ 44 × 44 px on mobile for every button, chip, toggle and icon button (RV-AR-10)» (links are not named); TC-071 «touch targets ≥ 44 px on 390 px» (all targets, no exception written); NFR-10 names «WCAG 2.1 AA» for contrast only; NFR-02 («Latest stable Chrome, Edge, Safari, Firefox.») names browsers and no size. WCAG 2.1 has no 44 px size criterion at AA (2.5.5 Target Size is Level AAA, 44 × 44 CSS px, with inline and spacing exceptions); WCAG 2.2 has 2.5.8 Target Size (Minimum) at Level AA, 24 × 24 CSS px. At 21 px the back link fails TC-071 as written and fails WCAG 2.2 2.5.8 (24 px). **Needed:** for each item, yes (must be 44 px) or no; and which standard the project applies: WCAG 2.1 AA (no size rule), WCAG 2.2 AA (24 px), or the project's own 44 px rule for all targets. No change has been made. | **Pending** — the AI will not change these elements until the BO answers. Source: ui-spec §182 and TC-071 are the only written rules; they do not settle links |
| Q81 | **G2 — prototype v1.4.5** (gate approval; raised in T-17 round 5, PR #110) | **Do you give the G2 approval for prototype v1.4.5 (`docs/02-product-design/prototype/index.html`, SHA-256 `fd8e1e338dd3c378ccaebcfdecc5aaa5e943cf8591481eecd7092421005e00ef`, changelog v1.4.5, D-41), in full or point by point?** It is the item that resolves most of the TC-081 differences that no written rule settles: the prototype is the only reference for them. **Depends on G2:** (1) #115 D — asset details layout (label column, row spacing, label above value on mobile); (2) #113 B — dashboard heading and status-row spacing; (3) #121 — list column widths, password help line (margin and weight), user dialog width, proximity panel icon; (4) Q78 — delete dialog wording (the prototype's text against the app's); (5) Q79 — the proximity note under the list; (6) the items recorded as accepted by the BO, pending his acceptance (evidence §15.7): the labelled refresh button (T-14 Q3) against the prototype's icon, count placement beside the buttons, the category control (the app follows ui-spec §43 "Category multi-select"; the prototype shows a single select), and the prototype's 42 px fields against the 44 px spec; (7) the TC-081 baselines themselves (Q4: under AI Lead review), which are captured from this prototype. **Prototype limits the BO should see before deciding:** at 390 px six screens of the prototype are wider than the screen (402–519 px, evidence §15.4), and the sign-in screen carries a prototype-only frame bar and hint line (cause A). **Does not depend on G2** (written rules): #111, #112, #114, #119, #120. | Without G2, every prototype-only difference stays open: TC-081 cannot pass on those regions, and no difference can be called accepted (`approvals.md` §G2: approval requested; BO note of 2026-12-14: nothing is assumed without an explicit approval) | **Pending** — the AI changes nothing for these items until the BO answers. Source: approvals.md §G2; evidence T-17 §15–§16 |
