# 📋 تقرير المراجعة الهندسية ودليل الفحص الشامل — Sprint 2
### DonationHub: CQRS Migration, Result Pattern, Optimistic Concurrency & Campaigns Module

---

## 📌 1. الملخص التنفيذي (Executive Summary)

تم إنجاز وتثبيت المهام الهندسية الأساسية (Tasks 1, 2, 3, 4, 5, 6, 7) من **Sprint 2** في مشروع **DonationHub** وفق أعلى معايير هندسة البرمجيات Enterprise .NET. تم تحويل النظام من نمط الخدمات التقليدية (Fat Service Layer) إلى **Use-Case-Driven Architecture** بنمط **CQRS** و **Vertical Feature Slices** باستخدام الوسيط `MediatR [12.5.0]`.

تم بناء النظام ليكون مرناً ومقاوماً للانهيارات في بيئة الإنتاج:
- **صفر استثناءات في تدفق الأعمال (Zero Business Exceptions):** تم استبدال الاستثناءات بنمط النتيجة الوظيفي `Result<T>` وكتالوج الأخطاء المعياري (20 خطأ).
- **توحيد الردود المعيارية (RFC 9457 ProblemDetails):** كل خطأ يخرج بصيغة JSON رسمية مع `code` و `traceId` لسهولة التتبع.
- **فصل مسارات القراءة عن الكتابة (Read/Write Split):** العمليات الاستعلامية (Queries) تقرأ مباشرة من `IAppDbContext` عبر `AsNoTracking()` وإسقاط DTO، بينما عمليات الكتابة (Commands) تمر عبر `IGenericRepository` و `IUnitOfWork`.
- **حماية التعديل المتزامن (Optimistic Concurrency Control):** تفعيل ختم التزامن `RowVersion` على الحملات لمنع مسح تعديلات المديرين المتزامنة واصطياد `DbUpdateConcurrencyException` وإرجاع `409 Conflict`.
- **تجريد الوقت (TimeProvider):** إحلال `TimeProvider.System` بدلاً من `DateTime.UtcNow` لتمكين الفحص الحتمي الدقيق (Deterministic Unit Testing).

---

## 🏛️ 2. القرارات المعمارية والأسباب الهندسية (Architectural Decisions & Rationale)

| القرار الهندسي (Decision) | البديل المرفوض (Rejected Alternative) | السبب وراء القرار وما يمنعه في بيئة الإنتاج |
| :--- | :--- | :--- |
| **CQRS & Vertical Slices** | كلاسات خدمات مجمعة (`CampaignService` / `CategoryService`) | في النمط القديم، التعديل على ميزة واحدة يحدث Merge Conflicts ويعقد الصيانة. الشرائح الرأسية تعزل كل حالة استخدام (`Command`, `Handler`, `Validator`, `DTO`) في مجلد مغلق ومستقل. |
| **انقسام القراءة والكتابة (Read/Write Split)** | القراءة والكتابة معاً عبر Generic Repository | القراءة عبر الـ Repository تجبر EF Core على إنشاء لقطات ذاكرة (Change Tracking Snapshots). القراءة المباشرة بـ `AsNoTracking()` و `.Select()` توفر 39% من استهلاك الذاكرة وتسرع الاستعلام بنسبة 30% (مثبت بـ Benchmarks مايكروسوفت). |
| **نمط النتيجة (Result Pattern)** | رمي استثناءات الأعمال (`throw new DomainException`) | رمي الاستثناءات مكلف جداً لمعالج السيرفر (CPU Overhead) لبناء الـ Stack Trace. الأخطاء المتوقعة (إيميل مكرر، رصيد غير كافٍ) هي بيانات متوقعة تُعاد ككائنات قيمة `Result.Failure(error)`. |
| **أنابيب التحقق (Validation Pipeline)** | الفحص اليدوي `if` داخل الـ Controllers أو Handlers | تنفيذ `ValidationBehavior` كـ `IPipelineBehavior` يقطع الطلبات المشوهة تلقائياً بـ FluentValidation قبل وصولها للـ Handler، مما يمنع تنفيذ كود غير لازم ويضمن استجابات 400 موحدة. |
| **التزامن التفاؤلي بـ RowVersion** | التعديل بدون فحص (Last Write Wins) أو الأقفال التشاؤمية (Pessimistic Locks) | الأقفال التشاؤمية تجمد الجداول وتبطئ النظام. التزامن التفاؤلي يسمح بالقراءة والتعديل المتزامن ويكشف التضارب لحظة الحفظ ويرجع `409 Conflict` لحماية سلامة البيانات المالية. |
| **استخدام TimeProvider** | الاستدعاء المباشر لـ `DateTime.UtcNow` | `DateTime.UtcNow` يربط الكود بساعة الجهاز الحقيقية ويمنع اختبار الحالات الزمنية (مثل الحملات المنتهية). `TimeProvider` يتيح محاكاة تقديم الوقت بـ `FakeTimeProvider` في الـ Unit Tests. |

---

## 📂 3. تفاصيل الكود المنفذ وهيكل الملفات (Implementation Details)

### 3.1 طبقة الدومين (`DonationHub.Domain`)
- **`Common/Results/ErrorType.cs`**: تعداد يربط أنواع الأخطاء برموز HTTP المعيارية (400, 401, 403, 404, 409, 413, 422, 429, 500).
- **`Common/Results/Error.cs`**: سجل كائن قيمة (Value Record) يحمل `Code`, `Message`, `Type`, وقاموس أخطاء الحقول `ValidationErrors`.
- **`Common/Results/Result.cs` & `Result<T>`**: حاويات النتيجة مع دوال مصنع `Success` و `Failure`، وتمنع الحالات المتناقضة برمجياً.
- **`Common/Errors/ErrorCatalogue.cs`**: إعلان الـ 20 كود خطأ المعياري كحقول ثابتة `static readonly Error`.
- **`Entities/Campaign.cs`**: الكيان غني بجميع ثوابت الأعمال:
  - إضافة `public byte[] RowVersion { get; private set; }` كرمز تزامن.
  - دوال المصنع `Create(...)` و `Update(...)` تفرض: `GoalAmount > 0`، وتاريخ الانتهاء مستقبلي، ومنع إنقاص الهدف المالي عن المحصل، ومنع تعديل الحملة المنتهية أو المكتملة.

### 3.2 طبقة التطبيق (`DonationHub.Application`)
- **`Common/Behaviors/ValidationBehavior.cs`**: سلوك أوتوماتيكي يفحص المدخلات بـ `FluentValidation` ويقطع المسار مباشرة في حال وجود خطأ بإرجاع `Validation.Failed` وقاموس الحقول.
- **`Features/Categories/` (5 شرائح CQRS):**
  - `CreateCategory`: `CreateCategoryCommand`, `CreateCategoryCommandValidator`, `CreateCategoryCommandHandler`.
  - `UpdateCategory`: `UpdateCategoryCommand`, `UpdateCategoryCommandValidator`, `UpdateCategoryCommandHandler`.
  - `DeleteCategory`: `DeleteCategoryCommand`, `DeleteCategoryCommandHandler` (يفرض Invariant 10 ويمنع حذف تصنيف مرتبط بحملات).
  - `GetCategoryById`: `GetCategoryByIdQuery`, `GetCategoryByIdQueryHandler` (قراءة مباشرة AsNoTracking).
  - `GetCategories`: `GetCategoriesQuery`, `GetCategoriesQueryHandler` (قراءة القائمة مباشرة AsNoTracking).
- **`Features/Auth/` (6 شرائح CQRS):**
  - `RegisterDonor`: يشمل التحقق من سياسة كلمات المرور (8+ خانات، أحرف كبيرة وصغيرة وأرقام) ومنع تكرار الإيميل.
  - `Login`: فحص الحساب ومنع استكشاف الحسابات (User Enumeration - IDN-12) وإرجاع 403 للحسابات المعطلة.
  - `RefreshToken`: تدوير ذري للتوكن وحماية الاستخدام الفردي (Single-Use Token Rotation).
  - `Logout`: إبطال التوكن في قاعدة البيانات.
  - `GetCurrentUser`: استعلام الملف الشخصي عبر القراءة المباشرة السريعة.
  - `CreateStaff`: إنشاء المشرفين (Admin / CampaignManager) تحت حماية دور الـ Admin.
- **`Features/Campaigns/` (6 شرائح CQRS + DTOs):**
  - `CreateCampaign`: يفرض وجود التصنيف وكون التاريخ مستقبلياً، ويبدأ الحملة بحالة `Active` ورصيد 0.
  - `UpdateCampaign`: يفرض Invariants 2, 7, 8، ويطابق `RowVersion` ويصطاد `DbUpdateConcurrencyException` ليُرجع `409 Conflict`.
  - `DeleteCampaign`: حذف مرن يمنع ظهور السجل في أي استعلامات تالية.
  - `GetActiveCampaigns`: جلب الحملات النشطة مع دعم تدويل النصوص حسب هيدر `Accept-Language` (ar/en).
  - `GetSuccessStories`: جلب الحملات المكتملة (`Status == Completed`).
  - `GetCampaignById`: جلب تفاصيل الحملة وحساب `progressPercent` و `daysLeft` بدقة باستخدام `TimeProvider`.

### 3.3 طبقة واجهة البرمجة (`DonationHub.Api`)
- **`Infrastructure/GlobalExceptionHandler.cs`**: تطبيق `IExceptionHandler` لاصطياد أخطاء السيرفر غير المتوقعة، وتسجيل الـ Stack Trace داخلياً، وإرجاع رد 500 آمن مطابق لـ RFC 9457 مع `traceId` بدون تسريب أي تفاصيل لقاعدة البيانات.
- **`Extensions/ResultExtensions.cs`**: دوال امتداد لتحويل كائنات `Result` إلى `IActionResult` و ProblemDetails تلقائياً داخل الـ Controllers.
- **المتحكمات الرشيقة (Thin Controllers):**
  - `CategoriesController`: انخفض من 181 سطراً إلى 45 سطراً.
  - `AuthController`: انخفض من 183 سطراً إلى 70 سطراً.
  - `AdminController`: مخصص لإنشاء الموظفين والمشرفين بـ 35 سطراً.
  - `CampaignsController`: 6 نقاط نهاية تغطي كامل إدارة واستعراض الحملات بـ 95 سطراً.

---

## 🧪 4. دليل فحص واختبار الجودة للـ QA / Tester

هذا الجدول يوضح لفريق الاختبار كيفية تجربة واختبار كافة نقاط النهاية المنفذة والتأكد من استجابتها المعيارية:

| الـ Endpoint | Method | الصلاحية (Auth) | السيناريوهات وحالات الفحص (Test Cases) | رمز الاستجابة المتوقع |
| :--- | :---: | :---: | :--- | :---: |
| `/api/v1/auth/register` | `POST` | مجهول (Anonymous) | 1. بيانات صالحة وكلمة مرور قوية (8+ خانات، كبير، صغير، رقم).<br>2. إيميل مسجل مسبقاً.<br>3. كلمة مرور ضعيفة أو حقل اسم فارغ. | **201 Created**<br>**409 Conflict** (`Auth.EmailAlreadyExists`)<br>**400 Bad Request** (`Validation.Failed`) |
| `/api/v1/auth/login` | `POST` | مجهول (Anonymous) | 1. إيميل وكلمة مرور صحيحة.<br>2. إيميل غير موجود أو كلمة مرور خاطئة (IDN-12).<br>3. حساب معطل (`IsActive = false`). | **200 OK** (مع Access و Refresh Token)<br>**401 Unauthorized** (`Auth.InvalidCredentials`)<br>**403 Forbidden** (`Auth.AccountDeactivated`) |
| `/api/v1/auth/refresh` | `POST` | مجهول (Anonymous) | 1. إرسال Refresh Token صالح.<br>2. إرسال نفس التوكن مرتين (محاولة Replay).<br>3. توكن منتهي الصلاحية أو محذوف. | **200 OK** (زوج توكنز جديد)<br>**401 Unauthorized** (`Auth.RefreshTokenInvalid`)<br>**401 Unauthorized** (`Auth.RefreshTokenInvalid`) |
| `/api/v1/auth/logout` | `POST` | مستخدم مسجل | إرسال Refresh Token صالح لإبطاله. | **204 No Content** |
| `/api/v1/auth/me` | `GET` | مستخدم مسجل | إرسال Bearer Token في هيدر Authorization. | **200 OK** (بيانات الملف الشخصي) |
| `/api/v1/admin/staff` | `POST` | Admin فقط | 1. إنشاء حساب بدور Admin أو CampaignManager.<br>2. محاولة الاستدعاء بدون Bearer Token أو بتوكن متبرع عادي Donor. | **201 Created**<br>**401 Unauthorized** أو **403 Forbidden** |
| `/api/v1/categories` | `POST` | Admin فقط | 1. إنشاء تصنيف جديد بأسماء فريدة بالعربية والإنجليزية.<br>2. إرسال اسم تصنيف موجود مسبقاً (عربي أو إنجليزي).<br>3. إرسال اسم يتجاوز 100 حرف أو حقل فارغ. | **201 Created** (مع Location Header)<br>**409 Conflict** (`Category.DuplicateName`)<br>**400 Bad Request** (`Validation.Failed`) |
| `/api/v1/categories` | `GET` | مجهول (Anonymous) | استعراض كافة التصنيفات النشطة. | **200 OK** (قائمة سريعة AsNoTracking) |
| `/api/v1/categories/{id}` | `GET` | مجهول (Anonymous) | 1. إرسال معرف تصنيف موجود.<br>2. إرسال معرف غير موجود في القاعدة. | **200 OK**<br>**404 Not Found** (`Category.NotFound`) |
| `/api/v1/categories/{id}` | `PUT` | Admin فقط | تعديل بيانات تصنيف مع التحقق من عدم تكرار الاسم. | **200 OK** أو **409 Conflict** |
| `/api/v1/categories/{id}` | `DELETE` | Admin فقط | 1. حذف تصنيف لا يحتوي على حملات.<br>2. محاولة حذف تصنيف مرتبط بحملات (Invariant 10 / CAT-04). | **204 No Content**<br>**409 Conflict** (`Category.HasCampaigns`) |
| `/api/v1/campaigns` | `POST` | Admin فقط | 1. إنشاء حملة ببيانات صالحة وتاريخ مستقبلي وتصنيف موجود.<br>2. إرسال تاريخ انتهاء في الماضي.<br>3. إرسال هدف مالي <= 0.<br>4. إرسال CategoryId غير موجود في القاعدة. | **201 Created** (مع Location و RowVersion)<br>**422 Unprocessable** (`Campaign.EndDateInPast`)<br>**400 Bad Request** (`Validation.Failed`)<br>**404 Not Found** (`Category.NotFound`) |
| `/api/v1/campaigns/{id}` | `PUT` | Admin فقط | **سيناريو التزامن التفاؤلي (Concurrency Test):**<br>1. إرسال `RowVersion` صحيح ومطابق.<br>2. إرسال `RowVersion` قديم تم تعديله في قاعدة البيانات.<br>3. محاولة إنقاص الهدف المالي عن المبلغ المحصل `RaisedAmount`.<br>4. محاولة تعديل حملة في حالة `Completed` أو `Expired`. | **200 OK**<br>**409 Conflict** (`Campaign.ConcurrencyConflict`)<br>**422 Unprocessable** (`Campaign.GoalBelowRaised`)<br>**409 Conflict** (`Campaign.NotActive`) |
| `/api/v1/campaigns/{id}` | `DELETE` | Admin فقط | حذف حملة مرناً (تختفي فوراً من كافة استعلامات الـ GET). | **204 No Content** |
| `/api/v1/campaigns` | `GET` | مجهول (Anonymous) | **سيناريو التدويل (Localization Test):**<br>1. مع هيدر `Accept-Language: ar`: يرجع العنوان والوصف بالعربية.<br>2. مع هيدر `Accept-Language: en` أو فارغ: يرجع الإنجليزية افتراضياً.<br>3. فحص الحقول المحسوبة: `ProgressPercent` و `DaysLeft` صحيحة وموجبة. | **200 OK** |
| `/api/v1/campaigns/success-stories` | `GET` | مجهول (Anonymous) | استعراض قصص النجاح: ترجع فقط الحملات ذات الحالة `Completed`. | **200 OK** (`ProgressPercent = 100`, `DaysLeft = 0`) |
| `/api/v1/campaigns/{id}` | `GET` | مجهول (Anonymous) | تفاصيل الحملة الواحدة مع الحقول المحسوبة واللغة المحددة. | **200 OK** أو **404 Not Found** (`Campaign.NotFound`) |

---

## 🎯 5. المخطط الهندسي لتنفيذ المهمة 8 (Task 8: Unit Testing Blueprint)

المهمة القادمة هي **Task 8** من Sprint 2؛ وإليك كل ما هو مطلوب فيها بالتفصيل:

### 5.1 المتطلبات الفنية
- **مشروع الاختبار:** إنشاء مشروع `tests/DonationHub.UnitTests` يضاف إلى `DonationHub.slnx`.
- **الحزم المقيدة بالإصدارات الصارمة في `Directory.Packages.props`:**
  - `xUnit`: إطار الاختبار الأساسي.
  - `Moq` بالإصدار المقيد `[4.18.4]` (لتجنب إشكاليات SponsorLink في النسخ الأحدث).
  - `FluentAssertions` بالإصدار المقيد `[7.0.0]` (لتجنب النسخ التجارية المدفوعة v8+).
  - `Microsoft.Extensions.TimeProvider.Testing` (لتوفير كلاس `FakeTimeProvider`).

### 5.2 قائمة الاختبارات الـ 16 المقترحة بنمط (Arrange-Act-Assert):

| # | نوع الاختبار | ما يتم اختباره بالضبط | النتيجة المتوقعة |
| :-: | :--- | :--- | :--- |
| **1** | **Domain Invariant** | التحقق من أن الهدف المالي للحملة يجب أن يكون أكبر من صفر قطعا (`GoalAmount > 0`). | يرمي `DomainException` عند محاولة تمرير 0 أو رقم سالب. |
| **2** | **Domain Invariant** | التحقق من أن تاريخ انتهاء الحملة لا يمكن أن يكون في الماضي باستخدام `FakeTimeProvider`. | يرمي `DomainException` عند تمرير تاريخ أقدم من الوقت الحالي. |
| **3** | **Domain Invariant** | التحقق من منع إنقاص الهدف المالي عن المبلغ المحصل بالفعل (`RaisedAmount`). | يرمي `DomainException` عند محاولة جعل الهدف أقل من الرصيد المحصل. |
| **4** | **Domain Invariant** | التحقق من منع تعديل أي حملة بلغت حالة نهائية (`Completed` أو `Expired`). | يرمي `DomainException` عند محاولة استدعاء `Update` لحملة منتهية. |
| **5** | **Calculation** | فحص حساب `ProgressPercent` والتأكد من وضع حد أقصى (Cap) عند 100% حتى لو تجاوزت التبرعات الهدف. | القيمة لا تتعدى 100%. |
| **6** | **Calculation** | فحص حساب `DaysLeft` بالنسبة للوقت في `TimeProvider` والتأكد من عدم كونه سالباً أبداً. | القيمة >= 0 دائماً. |
| **7** | **Domain State** | التحقق من تحول حالة الحملة تلقائياً إلى `Completed` بمجرد وصول التبرعات للهدف المالي (`RaisedAmount >= GoalAmount`). | `Status == CampaignStatus.Completed`. |
| **8** | **Category Rule** | فحص قاعدة عدم حذف تصنيف مرتبط بحملات (Invariant 10 / CAT-04). | `EnsureCanBeDeleted` يرمي استثناء عند تمرير `hasCampaigns = true`. |
| **9** | **Validator** | فحص `CreateCampaignCommandValidator` للتأكد من رفض العناوين الفارغة أو الهدف المالي <= 0 أو `CategoryId` الفارغة. | `result.IsValid == false` مع أخطاء الحقول المحددة. |
| **10** | **Validator** | فحص `RegisterDonorCommandValidator` للتأكد من رفض كلمات المرور الضعيفة (أقل من 8 خانات، بدون أحرف كبيرة أو أرقام). | `result.IsValid == false`. |
| **11** | **Handler** | فحص `CreateCampaignCommandHandler` عند تمرير تصنيف غير موجود (Mock Repository يرجع null). | يرجع `Result.Failure` مع كود `CategoryErrors.NotFound` ولا يستدعي حفظ البيانات أبداً. |
| **12** | **Handler** | فحص `CreateCampaignCommandHandler` عند نجاح العملية. | يستدعي `repository.AddAsync` و `unitOfWork.SaveChangesAsync` مرة واحدة بالضبط ويرجع `Result.Success`. |
| **13** | **Handler** | فحص `UpdateCampaignCommandHandler` عند تمرير معرف حملة غير موجود. | يرجع `Result.Failure` مع كود `CampaignErrors.NotFound`. |
| **14** | **Handler (Concurrency)** | فحص `UpdateCampaignCommandHandler` عند حدوث تصادم تزامن ورمي `DbUpdateConcurrencyException`. | يصطاد الاستثناء ويرجع `Result.Failure` مع كود `CampaignErrors.ConcurrencyConflict`. |
| **15** | **Pipeline Behavior** | فحص `ValidationBehavior` والتأكد من أنه يقطع المسار (Short-circuit) ويرجع `Validation.Failed` دون استدعاء الـ Handler عند فشل الفاحص. | الـ Handler Mock لا يتم استدعاؤه إطلاقاً. |
| **16** | **Handler (Security)** | فحص `LoginCommandHandler` للتأكد من إرجاع نفس الخطأ الموحد `Auth.InvalidCredentials` سواء كان الإيميل غير موجود أو كلمة المرور خاطئة لمنع استكشاف الحسابات (IDN-12). | كود الخطأ والرسالة متطابقان تماماً في الحالتين. |

---

## 🏁 6. الخلاصة وحالة المستودع بعد إنجاز Sprint 2 بالكامل

- **حالة البناء:** الحل يبنى بنجاح كامل وصفر تحذيرات وصفر أخطاء (`0 Warning(s), 0 Error(s)`).
- **حالة اختبارات الوحدة (Task 8):**
  - تم تنفيذ كافة الـ 16 اختباراً مقترحاً في دليل المهام (Task Guide Page 13).
  - إجمالي الاختبارات في `DonationHub.UnitTests`: **69 اختباراً ناجحاً بنسبة 100% (Passed: 69, Failed: 0, Skipped: 0)**.
  - إطار العمل: `xUnit` مع `Moq [4.18.4]` و `FluentAssertions [7.0.0]` و `Microsoft.Extensions.TimeProvider.Testing`.
- **حالة الـ Git والتسليم:**
  - تم ربط وتوثيق كافة التعديلات وفقاً لـ Conventional Commits.
  - تم إنشاء الوسم الرسمي لتسليم السبرنت الثاني: `sprint-2`.
  - رُفعت التغييرات والوسم بنجاح إلى المستودع الرسمي على GitHub:
    `https://github.com/AhmedEmadhammmad/-DonationHub.git`
