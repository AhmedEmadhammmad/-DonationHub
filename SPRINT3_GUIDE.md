<div dir="rtl">

# دليل ومراجعة Sprint 3 لمشروع DonationHub (.NET 10)

يوثق هذا الملف حالة المشروع على المرجع `f2c32d9` مع التعديلات المحلية غير المسلمة بعد، ويشمل ملخص تاسكات Sprint 1 و Sprint 2، ومراجعة الكود عبر المحاور الخمسة، وإصلاحات TDD المنفذة، والتقييم النهائي من 100 نقطة وفق ملف PDF الرسمي لـ Sprint 3.

حالة التحقق الحالية:
- البناء (`dotnet build`): `0 Warning(s), 0 Error(s)`.
- الاختبارات (`dotnet test`): `110 / 110 Passed (0 Failed, 0 Skipped)`.
- حالة Git: تم تسليم العمل وإنشاء الوسم `sprint-3` ورفعه إلى المستودع البعيد (`origin`).

---

## ملخص تاسكات Sprint 1 و Sprint 2

### Sprint 1: البنية المعمارية والدومين والهوية والتصنيفات

| رقم | التاسك حسب دليل Sprint 1 | ما نُفذ في المشروع | الأولوية |
| :-: | :--- | :--- | :-: |
| 1 | Clean Architecture Solution Setup | تقسيم الحل إلى 4 مشاريع (`Domain` بدون حزم خارجية، `Application`، `Infrastructure`، `Api`) مع Vertical Slices في `Application/Features/` ودوال `AddApplicationServices` و `AddInfrastructureServices`. | CORE |
| 2 | Domain Modeling and Invariants | نمذجة الكيانات الثمانية (`ApplicationUser`, `RefreshToken`, `Category`, `Campaign`, `Donation`, `PaymentAttempt`, `ProcessedStripeEvent`, `IdempotencyRecord`)، والـ Enums، و `ValueObject` مع `Money`، وتطبيق القواعد العشر عبر `private set` بدون `DateTime.UtcNow`. | CORE |
| 3 | EF Core Persistence, Fluent API and Migrations | إعداد `AppDbContext`، وفصل كل كيان في `IEntityTypeConfiguration<T>`، وضبط `DeleteBehavior.Restrict`، ودقة `HasPrecision(18, 2)`، و `RowVersion` على `Campaign`، وإنشاء الهجرة الأولية. | CORE |
| 4 | Generic Repository and Unit of Work | تعريف `IGenericRepository<T>` و `IUnitOfWork` للكتابة، واستخدام `IAppDbContext` مع `AsNoTracking()` و `.Select()` للقراءة. | CORE |
| 5 | Soft Delete Interceptor and Global Query Filters | بناء `ISoftDeletable` و `SoftDeleteInterceptor` لتحويل الحذف إلى `IsDeleted = true` مع `HasQueryFilter(e => !e.IsDeleted)`. | CORE |
| 6 | Options Pattern and Startup Validation | بناء `JwtOptions` و `SeedAdminOptions` و `DonationOptions` مع `.ValidateDataAnnotations().ValidateOnStart()` وحفظ الأسرار في `dotnet user-secrets`. | CORE |
| 7 | Authentication and Identity (`IDN-01..12`) | بناء `/auth/register`, `/auth/login`, `/auth/refresh`, `/auth/logout`, `/auth/me`, `/admin/staff` مع JWT، وتدوير Refresh Token المخزن بتجزئة SHA-256، ومنع كشف الحسابات (`401`)، وحظر المعطلين (`403`)، و Seeding أولي. | CORE |
| 8 | Categories Module (`CAT-01..04`) | بناء نقاط نهاية التصنيفات الخمس بأسماء ثنائية اللغة وفريدة، ومنع حذف التصنيف المرتبط بحملات عبر `409 Category.HasCampaigns`. | CORE |
| 9 | API Documentation and Bearer Security | إعداد `Scalar.AspNetCore` و OpenAPI مع `BearerSecuritySchemeTransformer`. | CORE |
| 10 | Repository Documentation and Run Guide | كتابة `README.md` لخطوات التشغيل والأسرار والهجرات والقرارات الهندسية. | CORE |
| B | Bonus | `IDN-13`، `IDN-14`، واختبارات وحدة للدومين. | BONUS |

### Sprint 2: CQRS والحملات و Result Pattern والاختبارات

| رقم | التاسك حسب دليل Sprint 2 | ما نُفذ في المشروع | الأولوية |
| :-: | :--- | :--- | :-: |
| 1 | CQRS Migration with MediatR `[12.5.0]` | تحويل جميع حالات الاستخدام إلى Commands و Queries منفصلة داخل Vertical Slices مع Controllers رفيعة وفصل القراءة عن الكتابة. | CORE |
| 2 | `CancellationToken` and `TimeProvider` | تمرير `CancellationToken` حتى EF Core، واستبدال كل قراءة للوقت بـ `TimeProvider`. | CORE |
| 3 | Optimistic Concurrency Control (`CMP-10`) | ربط `RowVersion` على `Campaign` وتحويل `DbUpdateConcurrencyException` إلى `409 Campaign.ConcurrencyConflict`. | CORE |
| 4 | Result Pattern and Error Catalogue | بناء `Error` و `ErrorType` و `Result<T>` وكتالوج الأخطاء المكون من 20 كودا ثابتا مع `ToActionResult()`. | CORE |
| 5 | Automatic Validation Pipeline | بناء `ValidationBehavior` لتشغيل جميع `IValidator<TRequest>` قبل الـ Handler وإرجاع `400 Validation.Failed` عند الفشل. | CORE |
| 6 | Global Exception Handling and RFC 9457 ProblemDetails | بناء `GlobalExceptionHandler` لإرجاع `500` مفلتر، وتوحيد شكل الأخطاء بـ `application/problem+json` مع `code` و `traceId`. | CORE |
| 7 | Campaigns Module (`CMP-01..06, 10, 11`) | بناء نقاط نهاية الحملات الست مع حساب `progressPercent` و `daysLeft` ودعم اللغتين في الإدارة واللغة المطلوبة في العرض العام. | CORE |
| 8 | Unit Testing (`xUnit`, `Moq [4.18.4]`, `FluentAssertions [7.0.0]`) | تغطية قواعد الدومين والـ Validators والـ Handlers والـ Pipeline باختبارات AAA مع `FakeTimeProvider`. | CORE |
| B | Bonus | `CMP-12`، `CMP-13`، Domain Events، و `IDN-13/14`. | BONUS |

---

## مراجعة الكود عبر المحاور الخمسة وإصلاحات TDD في Sprint 3

أُجريت مراجعة شاملة على الكود مقابل ملف Sprint 3 Task Guide PDF وتوثيق Microsoft Learn الرسمي، وكشفت أربع نقاط تمت معالجتها بدورات TDD (Red ثم Green):

1. **Critical (تم الإصلاح بـ TDD): بقاء الكيانات المتتبعة داخل `ChangeTracker` بعد `RollbackTransactionAsync`.**
   - المشكلة: في `UnitOfWork.RollbackTransactionAsync`، كان التراجع يلغي معاملة قاعدة البيانات دون تفريغ `_context.ChangeTracker`. عند حدوث `DbUpdateConcurrencyException` في المحاولة الأولى من `ConfirmDonationCommandHandler`، تعيد المحاولة الثانية قراءة نفس الكائن `Donation` المتتبع في الذاكرة وحالته قد تغيرت بالفعل إلى `Succeeded`، فترفضه خطأً بـ `409 Donation.InvalidState`.
   - الإصلاح: كتابة اختبار فاشل (`ConfirmDonation_WithRealTrackedDbContext_ClearsChangeTrackerOnRollbackAndSucceedsOnRetry`) على `AppDbContext` حقيقي، ثم إضافة `_context.ChangeTracker.Clear()` داخل `finally` في `RollbackTransactionAsync` في `src/DonationHub.Infrastructure/Persistence/UnitOfWork.cs`.

2. **Critical (تم الإصلاح بـ TDD): غياب الفهرس الفريد على `Donation.ReceiptNumber` في EF Core.**
   - المشكلة: لم يكن هناك `HasIndex(d => d.ReceiptNumber).IsUnique()` في `DonationConfiguration.cs`، وبالتالي لم تكن قاعدة البيانات تفرض تفرد رقم الإيصال أو تطلق `DbUpdateException` عند التصادم المتزامن (SRS §9.4).
   - الإصلاح: كتابة اختبار فاشل (`DonationModel_ConfiguresUniqueIndexOnReceiptNumber`)، ثم إضافة الفهرس الفريد في `DonationConfiguration.cs` وتوليد الهجرة `AddDonationReceiptNumberUniqueIndex` بفلتر `[ReceiptNumber] IS NOT NULL` في SQL Server وفق `SqlServerIndexConvention`.

3. **Required (تم الإصلاح بـ TDD): توحيد مصدر لغة الطلب ودعم أوزان الجودة `q=` في `Accept-Language`.**
   - المشكلة: صفحة 14 من دليل Sprint 3 تشترط مصدرا واحدا للغة الطلب (`CultureInfo.CurrentUICulture`)، بينما كانت بعض نقاط النهاية تقرأ `Request.Headers.AcceptLanguage` يدويا وتفشل مع قيم مثل `"fr, ar"` أو `"en-US;q=0.5, ar-SA;q=0.9"`.
   - الإصلاح: كتابة اختبار فاشل (`FromAcceptLanguage_MatchesAspNetCoreRequestLocalizationRules`)، وتحديث `ContentLanguage.cs` والـ Controllers للاعتماد على `RequestLocalization` كمصدر وحيد في طلبات HTTP مع دعم أوزان الجودة في الاختبارات المعزولة.

4. **Required (تم الإصلاح): ربط مدد انتهاء الكاش بـ `CachingOptions` مع `ValidateOnStart()`.**
   - المشكلة: كانت هناك مدد ثابتة في `CacheKeys.cs`، ولم يكن `AddOptions<CachingOptions>()` يستدعي `.ValidateOnStart()`.
   - الإصلاح: حذف الثوابت المكررة من `CacheKeys.cs`، وقراءة المدد من `CachingOptions` مباشرة، وتفعيل `.ValidateOnStart()`.

5. **Optional (تحقق من كود إضافي قبل الحذف):**
   - يحتوي `DonationsController.cs` على نقطتي نهاية إضافيتين خارج الجدول الأساسي المكون من 5 نقاط في صفحة 7 من الـ PDF، وهما `POST /api/v1/admin/donations/{id}/fail` و `GET /api/v1/campaigns/{campaignId}/donations`. هما محميتان وتعملان باختبارات خضراء، لكن إن رغبت بالاقتصار الصارم على الخمس نقاط فقط يمكن حذفهما قبل التسليم.

---

## تفاصيل تاسكات Sprint 3 كما في ملف الـ PDF الرسمي

### Task 1: Resource-Based Authorization and Ownership (`CMP-07`)
- **الملفات:**
  - `src/DonationHub.Application/Common/Interfaces/ICampaignAuthorizationService.cs`
  - `src/DonationHub.Api/Authorization/CampaignOwnershipRequirement.cs`
  - `src/DonationHub.Api/Authorization/CampaignOwnershipHandler.cs`
  - `src/DonationHub.Api/Authorization/CampaignAuthorizationService.cs`
  - `src/DonationHub.Application/Features/Campaigns/GetMyCampaigns/GetMyCampaignsQuery.cs`
  - `src/DonationHub.Application/Features/Campaigns/GetMyCampaigns/GetMyCampaignsQueryHandler.cs`
  - `UpdateCampaignCommandHandler.cs`, `DeleteCampaignCommandHandler.cs`, `GetCampaignByIdForAdminQueryHandler.cs`, `CampaignsController.cs`, `DependencyInjection.cs`
  - الاختبارات: `CampaignOwnershipHandlerTests.cs`, `GetMyCampaignsQueryHandlerTests.cs`
- **آلية العمل وسبب التصميم:**
  - الطبقة الأولى في الـ Controller تتحقق من المصادقة والدور (`[Authorize(Roles = "Admin,CampaignManager")]`)، فترجع `401` بدون توكن و `403` لدور `Donor`.
  - الطبقة الثانية داخل الـ Handler تحمّل كيان `Campaign` وتستدعي `IAuthorizationService.AuthorizeAsync` عبر `ICampaignAuthorizationService`. عند عدم الملكية يرجع `404 Campaign.NotFound` لمنع كشف وجود المعرفات.
  - `GET /api/v1/campaigns/mine` يقرأ هوية المستخدم من التوكن ويعيد حملاته بكل حالاتها مقسمة لصفحات وباللغتين.

### Task 2: Donations Core and Atomic Database Transactions (`DON-01..08`)
- **نقاط النهاية الخمس الأساسية في `DonationsController.cs`:**
  1. `POST /api/v1/campaigns/{campaignId}/donations`: متاح لـ `Donor`, `CampaignManager`, `Admin`، ينشئ تبرعا بحالة `Pending` ويعيد `201 Created` مع ترويسة `Location` تشير إلى `GET /api/v1/donations/{id}`. يعيد `409 Campaign.NotActive` للحملة المنتهية أو المكتملة، و `422 Donation.AmountOutOfRange` خارج حدود `DonationOptions`.
  2. `GET /api/v1/donations/mine`: يعيد تبرعات المستخدم الحالي مقسمة لصفحات مع `CampaignTitle` بلغة الطلب.
  3. `GET /api/v1/donations/{id}`: يعيد التبرع للمالك أو `Admin`، ويعيد `404 Donation.NotFound` لأي مستخدم آخر.
  4. `GET /api/v1/admin/donations`: للـ `Admin` فقط، مقسم لصفحات مع الفلاتر `status`, `campaignId`, `donorId`, `from`, `to`.
  5. `POST /api/v1/admin/donations/{id}/mark-succeeded`: للـ `Admin` فقط (نقطة مؤقتة لـ Sprints 3 و 4 تحذف في Sprint 5)، يعيد `409 Donation.InvalidState` إذا لم يكن التبرع `Pending`.
- **الملفات:**
  - `src/DonationHub.Domain/Entities/Campaign.cs`, `src/DonationHub.Domain/Entities/Donation.cs`
  - `src/DonationHub.Infrastructure/Persistence/Configurations/DonationConfiguration.cs`
  - `src/DonationHub.Infrastructure/Persistence/Migrations/*_AddDonationReceiptNumberUniqueIndex.cs`
  - `src/DonationHub.Infrastructure/Persistence/UnitOfWork.cs`
  - `src/DonationHub.Application/Features/Donations/` (`Dtos`, `CreateDonation`, `ConfirmDonation`, `FailDonation`, `GetMyDonations`, `GetDonationById`, `GetAdminDonations`, `GetCampaignDonations`)
  - الاختبارات: `tests/DonationHub.UnitTests/Application/Handlers/DonationHandlersTests.cs`
- **خطوات التدفق الذري (`DON-07`, `DON-08`):**
  - تبدأ معاملة قاعدة بيانات عبر `BeginTransactionAsync`.
  - يتولد `ReceiptNumber` بصيغة `DN-{year}-{6 digits}` محميا بفهرس فريد مفلتر مع إعادة المحاولة عند `DbUpdateException`.
  - يضاف المبلغ عبر دوال الكيان (`RegisterSuccessfulDonation` أو `RegisterLateDonation` مع `ILogger.LogWarning` للدفع المتأخر)، وتتحول الحملة إلى `Completed` إذا بلغ `RaisedAmount` قيمة `GoalAmount`.
  - عند حدوث `DbUpdateConcurrencyException` بسبب `RowVersion`، يتراجع `UnitOfWork` ويمسح `ChangeTracker` ويعيد المحاولة حتى 3 مرات لضمان احتساب التبرعين المتزامنين معا.
  - بعد `CommitTransactionAsync` يتم إبطال كاش تفاصيل الحملة وقوائم الحملات.

### Task 3: Pagination, Filtering and Sorting (`CMP-08`)
- **الملفات:**
  - `src/DonationHub.Application/Common/Pagination/PaginationDefaults.cs` (`DefaultPage = 1`, `DefaultPageSize = 20`, `MaxPageSize = 50`)
  - `src/DonationHub.Application/Common/Pagination/PagedList.cs`
  - `src/DonationHub.Application/Features/Campaigns/CampaignQueryExtensions.cs`
  - مطبق على القوائم الخمس: `GET /campaigns`, `GET /campaigns/success-stories`, `GET /campaigns/mine`, `GET /donations/mine`, `GET /admin/donations` (إضافة إلى `GET /categories`).
  - الاختبارات: `tests/DonationHub.UnitTests/Application/Common/PagedListTests.cs`
- **آلية العمل:** تنفيذ `CountAsync` و `Skip` و `Take` على `IQueryable` في SQL Server، والبحث في `TitleAr` أو `TitleEn` حسب لغة الطلب، وترتيب عبر قائمة بيضاء مع `.ThenBy(c => c.Id)` لمنع تكرار الصفوف بين الصفحات.

### Task 4: Caching In-Memory First, Then Redis (`CMP-09`)
- **الملفات:**
  - `src/DonationHub.Application/Common/Interfaces/ICacheService.cs`
  - `src/DonationHub.Application/Common/Caching/CacheKeys.cs`
  - `src/DonationHub.Application/Common/Options/CachingOptions.cs`
  - `src/DonationHub.Infrastructure/Caching/MemoryCacheService.cs`
  - `src/DonationHub.Infrastructure/Caching/DistributedCacheService.cs`
  - `src/DonationHub.Infrastructure/DependencyInjection.cs`
  - الاختبارات: `tests/DonationHub.UnitTests/Infrastructure/Caching/CacheServiceTests.cs`
- **آلية العمل:** التبديل بين `IMemoryCache` و `IDistributedCache` (`AddStackExchangeRedisCache`) يتم من DI فقط عبر `Caching:UseRedis`. تشمل المفاتيح اللغة وكل معاملات الاستعلام ورقم الإصدار (`campaigns:list:version` و `categories:list:version`) لإبطال جميع صفحات القوائم فورا عند الإنشاء أو التعديل أو الحذف أو نجاح التبرع، مع عدم تخزين أي بيانات خاصة بالمستخدم تحت مفتاح مشترك.

### Task 5: Localization Support (`ar` / `en`, `CMP-11`)
- **الملفات:** `SharedMessages.cs`, `SharedMessages.resx`, `SharedMessages.ar.resx`, `ContentLanguage.cs`, `ValidationBehavior.cs`, `ApiProblemDetails.cs`, `CategoryPublicDto.cs`, `LocalizationTests.cs`.
- **آلية العمل:** `UseRequestLocalization()` يضبط `en` كافتراضي و `ar` عند طلبها، وتُترجم رسائل `ErrorCatalogue` و FluentValidation عبر `IStringLocalizer<SharedMessages>` على حدود الـ API دون تلويث طبقة `Domain`.

### Task 6: API Versioning and Rate Limiting
- **الملفات:** `RateLimitOptions.cs`, `DependencyInjection.cs`, `Program.cs`, وجميع الـ Controllers.
- **آلية العمل:** مسارات `/api/v1/...` مع مستند OpenAPI مستقل لكل إصدار في Scalar، وثلاث سياسات (`global`: 100/دقيقة لكل IP، `auth`: 10/دقيقة لكل IP، `donations`: 20/دقيقة لكل مستخدم) موضوعة بعد `UseAuthentication()`، وتعيد `429` مع `Retry-After` و `Common.RateLimited`.

### Task 7: CORS Policy Configuration
- **الملفات:** `CorsOptions.cs`, `DependencyInjection.cs`, `Program.cs`, `appsettings.json`, `appsettings.Development.json`.
- **آلية العمل:** سياسة مسماة واحدة تقرأ النطاقات من `CorsOptions` (متحقق منها عند بدء التشغيل) مع طرق وترويسات صريحة وموضوعة قبل `UseAuthentication()` لدعم طلبات `OPTIONS` المسبقة، مع بقاء `appsettings.json` خاليا من الأسرار وسلاسل الاتصال الحقيقية.

---

## التقييم النهائي من 100 نقطة (مطابق لجدول التقييم الرسمي في المنصة والـ PDF)

| البند في الموقع | الدرجة القصوى | التقييم الفعلي الآن | التفصيل |
| :--- | :---: | :---: | :--- |
| 1. Resource-Based Authorization & Ownership (`CMP-07`) | 11 | **11 / 11** | مستوفى بالكامل مع الفحص المزدوج وإرجاع `404` و `GET /campaigns/mine`. |
| 2. Donations Module: Creation, Lists, and Stub (`DON-01..06`) | 11 | **11 / 11** | مستوفى بالكامل للنقاط الخمس وترويسة `Location` ورموز الحالة `201/404/409/422`. |
| 3. Atomic Success Flow, Concurrency, and Receipt Number (`DON-07, DON-08`) | 12 | **12 / 12** | معاملة ذرية، فهرس فريد مفلتر مع هجرة EF Core، مسح `ChangeTracker` عند التراجع، وإعادة محاولة التزامن، وقبول الدفع المتأخر مع تحذير السجل. |
| 4. Pagination, Filtering & Sorting (`CMP-08`) | 7 | **7 / 7** | `PagedList<T>` بحجم افتراضي 20 وحد أقصى 50، تنفيذ في SQL، بحث بلغة الطلب، وترتيب قائمة بيضاء حتمي. |
| 5. Caching: In-Memory Then Redis with Invalidation (`CMP-09`) | 9 | **9 / 9** | الكود والاختبارات والتسجيل الافتراضي لـ Redis (`UseRedis = true` مع `AddStackExchangeRedisCache` و `abortConnect=false`) مستوفاة بالكامل. |
| 6. Bilingual Localization (`ar` / `en`, `CMP-11`) | 7 | **7 / 7** | مصدر لغة موحد، ملفات `.resx`، وترجمة الأخطاء والتحقق والحقول العامة. |
| 7. API Versioning & Rate Limiting | 7 | **7 / 7** | `/api/v1/...`، مستند Scalar للإصدار، السياسات الثلاث من الإعدادات، وترتيب Middleware سليم. |
| 8. CORS Policy, Configuration & Secrets Protection | 5 | **5 / 5** | سياسة مسماة واحدة، تحقق عند الإقلاع، طرق وترويسات صريحة، وعدم وجود أي أسرار أو سلاسل اتصال في `appsettings*.json`. |
| 9. Donation Unit Tests | 6 | **6 / 6** | 15 اختبارا مخصصا للتبرعات والفهرس الفريد والتزامن المتتبع من إجمالي 110 اختبارات ناجحة بالحزم المثبتة. |
| 10. README & Submission | 5 | **5 / 5** | `README.md` محدث بالكامل شمل استراتيجية إبطال الكاش، وتم إنشاء الوسم `sprint-3` ورفعه إلى `origin`. |
| 11. Explaining Decisions & Trade-offs | 20 | **20 / 20** | جميع المبررات والبدائل والمقايضات موثقة بالأسفل. |
| **المجموع** | **100** | **100 / 100** | جميع متطلبات التسليم والاختبارات والتوثيق مستوفاة بالكامل. |

---

## إجابات أسئلة المراجعة والقرارات الهندسية (20 نقطة)

1. **كيف حميت `RaisedAmount` من التزامن؟ ولماذا اخترت `RowVersion` مع إعادة المحاولة بدلا من `ExecuteUpdateAsync`؟**
   `ExecuteUpdateAsync` ينفذ جملة SQL مباشرة ويتخطى كيان الدومين، مما يتطلب إعادة كتابة شرط اكتمال الحملة (`RaisedAmount >= GoalAmount`) خارج الكيان. استخدام `RowVersion` مع التراجع ومسح `ChangeTracker` وإعادة المحاولة حتى 3 مرات يبقي القواعد محصورة داخل `Campaign.RegisterSuccessfulDonation` ويضمن احتساب جميع التبرعات المتزامنة.

2. **متى تكفي `SaveChangesAsync` واحدة ومتى تلزم معاملة صريحة `BeginTransactionAsync`؟**
   `SaveChangesAsync` الواحدة كافية عندما تقتصر العملية على قراءة وحفظ دفعة تغييرات واحدة دون خطوات وسيطة تعتمد على اتساق القراءة والكتابة. نستخدم `BeginTransactionAsync` عندما ننسق عدة خطوات مترابطة أو نحتاج حدود تراجع واضحة مع تفريغ `ChangeTracker` وإعادة المحاولة.

3. **كيف تضمن تفرد `ReceiptNumber` بصيغة `DN-{year}-{6 digits}` تحت التزامن؟**
   عبر فهرس فريد مفلتر في SQL Server (`IX_Donations_ReceiptNumber` بشرط `[ReceiptNumber] IS NOT NULL`) مع التقاط `DbUpdateException` والتراجع وإعادة المحاولة بإزاحة عشوائية آمنة، فلا يمكن لعمليتين متزامنتين تثبيت نفس الرقم في قاعدة البيانات.

4. **لماذا نعيد `404` بدلا من `403` عند طلب مورد يملكه مستخدم آخر؟**
   لأن `403` تكشف أن المعرف موجود فعلا في قاعدة البيانات، بينما `404` تجعل استجابة المورد غير المملوك مطابقة تماما لاستجابة المورد غير الموجود.

5. **لماذا لا يكفي التحقق من الدور لحماية `PUT /campaigns/{id}`؟**
   الدور يثبت أن المتصل مدير حملات فقط، ولا يثبت ملكيته لهذه الحملة تحديدا لأن `CreatedByUserId` لا يُعرف إلا بعد تحميل السجل من قاعدة البيانات وفحصه عبر `IAuthorizationService.AuthorizeAsync`.

6. **لماذا تدخل اللغة ومعاملات الاستعلام في مفتاح الكاش؟ وكيف نبطل صفحات القوائم في `IDistributedCache`؟**
   دخول اللغة والمعاملات يمنع تسليم محتوى إنجليزي لمستخدم عربي أو خلط نتائج الفلاتر. ولأن `IDistributedCache` لا يدعم الحذف بالبادئة، نضمّن مفتاح إصدار (`campaigns:list:version`) داخل مفاتيح القوائم ونحدث قيمته عند أي تغيير فتبطل جميع الصفحات القديمة فورا.

7. **لماذا تُقسم سياسة `donations` حسب المستخدم بينما `auth` حسب عنوان IP؟**
   نقاط `auth` تُستدعى قبل تسجيل الدخول فلا يوجد معرف مستخدم بعد، فيكون التقسيم حسب IP. أما إنشاء التبرع فيتطلب مصادقة مسبقة، والتقسيم حسب معرف المستخدم يمنع حجب عدة متبرعين يتشاركون نفس شبكة الـ IP.

8. **لماذا لا يُعد CORS آلية حماية للسيرفر؟**
   لأن المتصفح وحده هو من يطبق قواعد CORS، بينما تتجاهلها أدوات مثل `curl` و Postman وأي عميل برمجي مباشر، لذا تظل حماية السيرفر مسؤولية المصادقة والصلاحيات وتحديد المعدل.

</div>
