# DonationHub - Humanitarian Crowdfunding Platform (.NET 10)

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![EF Core 10](https://img.shields.io/badge/EF%20Core-10.0-512BD4?logo=nuget&logoColor=white)](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore)
[![Architecture](https://img.shields.io/badge/Architecture-Clean%20%2B%20Vertical%20Slices-green)](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)
[![OpenAPI & Scalar](https://img.shields.io/badge/API%20Docs-Scalar-blue?logo=openapi-initiative)](https://scalar.com)
[![Tawjeh Bootcamp](https://img.shields.io/badge/Tawjeh-Sprint%201%20Foundation-orange)](https://tawjeh.net)

DonationHub is an enterprise-grade crowdfunding platform designed for humanitarian relief campaigns, built with modern **.NET 10**, **C# 13/14**, **Entity Framework Core 10**, and **SQL Server**. The solution strictly adheres to **Clean Architecture** principles and **Vertical Slices**, enforcing a rich domain model with 10 business invariants, robust identity and security mechanisms (JWT + Refresh Token rotation with atomic single-use protection), soft-delete interceptors, fail-fast options validation, and interactive API documentation powered by **Scalar** and **OpenAPI**.

---

## 🏛️ Clean Architecture & Layer Organization

The solution strictly isolates responsibilities across 4 discrete layers with unidirectional dependencies:

```mermaid
graph TD
    classDef domain fill:#f9f,stroke:#333,stroke-width:2px;
    classDef app fill:#bbf,stroke:#333,stroke-width:2px;
    classDef infra fill:#dfd,stroke:#333,stroke-width:2px;
    classDef api fill:#ffd,stroke:#333,stroke-width:2px;

    API[DonationHub.Api]:::api --> Application[DonationHub.Application]:::app
    API --> Infrastructure[DonationHub.Infrastructure]:::infra
    Infrastructure --> Application
    Infrastructure --> Domain[DonationHub.Domain]:::domain
    Application --> Domain
```

### Layer Details:
1. **`DonationHub.Domain` (Core / Zero Dependencies)**
   - Domain entities: `ApplicationUser`, `RefreshToken`, `Category`, `Campaign`, `Donation`.
   - Domain Value Objects (`Money`).
   - Domain Contracts (`ISoftDeletable`).
   - Pure business invariants enforced with private setters and expressive domain methods.
   - Zero external library dependencies (no EF Core, no ASP.NET Core).

2. **`DonationHub.Application` (Business Logic & Vertical Slices)**
   - Slices organized by feature: `Features/Auth`, `Features/Categories`, `Features/Users`, `Features/Campaigns`.
   - Interfaces for abstractions: `IAppDbContext`, `IGenericRepository<T>`, `IUnitOfWork`, `IPasswordHasher`, `ITokenService`, `IAuthService`, `ICategoryService`.
   - DTOs and Request/Response contracts.
   - Strongly-typed Options classes (`JwtOptions`, `SeedAdminOptions`, `DonationOptions`).
   - Domain and Business Exceptions.

3. **`DonationHub.Infrastructure` (Data Persistence & External Services)**
   - EF Core `AppDbContext` and Fluent API Entity Type Configurations.
   - `DeleteBehavior.Restrict` configured on critical relationships to prevent accidental cascades.
   - Concurrency token (`Campaign.RowVersion` / `IsRowVersion()`) for optimistic locking.
   - `SoftDeleteInterceptor` automatically intercepting `EntityState.Deleted` and setting `IsDeleted = true` and `DeletedAtUtc`.
   - Security implementations: PBKDF2 password hashing with salt, cryptographically secure random token generation, SHA-256 refresh token hashing.
   - Unit of Work and Generic Repository implementation with transaction coordination.

4. **`DonationHub.Api` (Presentation & HTTP Runtime)**
   - Thin ASP.NET Core Web API controllers (`AuthController`, `AdminController`, `CategoriesController`).
   - Scalar API Reference integration (`MapScalarApiReference`) with Bearer Security Scheme Transformer (`IOpenApiDocumentTransformer`).
   - Fail-fast Options pattern (`ValidateDataAnnotations()`, `ValidateOnStart()`).
   - Database migration and startup seeding extensions (`SeedAdminUserAsync`, `SeedDefaultCategoriesAsync`, `SeedDevelopmentDataAsync`).

---

## 🚀 Key Technologies & Tooling

| Technology | Purpose |
| :--- | :--- |
| **.NET 10 SDK** | Runtime and base framework (C# 13/14 language features) |
| **EF Core 10** | Object-Relational Mapping (ORM) and Migrations |
| **SQL Server / LocalDB** | Relational Database persistence |
| **Scalar.AspNetCore** | Modern, interactive API reference documentation |
| **Microsoft.AspNetCore.OpenApi** | Native OpenAPI 3.1 document generation (.NET 10) |
| **Central Package Management (CPM)** | Managed package versions via `Directory.Packages.props` |
| **SolutionX (`DonationHub.slnx`)** | Modern, lightweight XML solution format |
| **Secret Manager (`dotnet user-secrets`)** | Zero-secrets-in-git compliance |

---

## ⚙️ Prerequisites & Setup

### 1. Requirements:
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (Version 10.0.100+)
- [SQL Server](https://www.microsoft.com/sql-server) or **SQL Server LocalDB** (included with Visual Studio)

### 2. Clone the Repository:
```bash
git clone https://github.com/AhmedEmadhammmad/-DonationHub.git
cd -DonationHub/Sprint1
```

### 3. Restore & Build:
```bash
dotnet restore DonationHub.slnx
dotnet build --no-restore DonationHub.slnx
```

---

## 🔐 Configuration & Secrets (Zero Secrets in Git)

In compliance with strict security guardrails, **no secrets or production credentials exist in `appsettings.json`**. All sensitive configurations are managed via .NET Secret Manager or Environment Variables:

Navigate to `src/DonationHub.Api` and configure user secrets:

```bash
cd src/DonationHub.Api

# 1. Connection String to SQL Server LocalDB
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\\mssqllocaldb;Database=DonationHubDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"

# 2. JWT Authentication Secrets (section name = "Jwt")
dotnet user-secrets set "Jwt:SecretKey" "DonationHub_Super_Secret_Key_Sprint1_2026_Minimum_32_Characters!"
dotnet user-secrets set "Jwt:Issuer" "DonationHub"
dotnet user-secrets set "Jwt:Audience" "DonationHubApp"
dotnet user-secrets set "Jwt:ExpiryMinutes" "15"
dotnet user-secrets set "Jwt:RefreshTokenExpiryDays" "7"

# 3. Initial Administrator Seed Credentials (section name = "SeedAdmin")
dotnet user-secrets set "SeedAdmin:Email" "admin@donationhub.org"
dotnet user-secrets set "SeedAdmin:Password" "Admin@StrongPassword2026!"
dotnet user-secrets set "SeedAdmin:FullName" "Platform Administrator"

# 4. Global Donation Business Boundaries (section name = "Donations")
dotnet user-secrets set "Donations:MinAmount" "1.00"
dotnet user-secrets set "Donations:MaxAmount" "10000.00"
```

---

## 🗄️ Database Migrations & Seeding

### 1. Apply Migrations:
To apply the database schema to your local SQL Server instance:
```bash
dotnet ef database update --project src/DonationHub.Infrastructure --startup-project src/DonationHub.Api
```

### 2. Automatic Seeding on Startup:
When the application starts, it automatically executes seeding routines:
- **Default Administrator Account:** Seeds `admin@donationhub.org` with role `Admin` using configured `SeedAdmin` options.
- **Development Seed Accounts (Sprint 1 Deliverable):** In Development environment, seeds:
  - `campaign.manager@donationhub.org` (Role: `CampaignManager`)
  - `donor@donationhub.org` (Role: `Donor`)
- **5 Default Bilingual Categories:** Seeds 5 core humanitarian categories:
  1. Health (صحة)
  2. Education (تعليم)
  3. Relief (إغاثة)
  4. Orphans (أيتام)
  5. Environment (بيئة)

---

## 📖 API Documentation & Testing (Scalar UI)

The project uses **Scalar** for interactive API documentation and testing.

### 1. Launch the API:
```bash
cd src/DonationHub.Api
dotnet run --launch-profile https
```

### 2. Access Scalar:
Open your browser and navigate to:
- **`https://localhost:7259/`** (automatically redirects to `/scalar/v1`)
- Or directly: **`https://localhost:7259/scalar/v1`**
- Raw OpenAPI document: **`https://localhost:7259/openapi/v1.json`**

### 3. How to Authenticate in Scalar UI:
1. In Scalar, navigate to **`POST /api/v1/auth/login`**.
2. Send the login request with the Admin credentials:
   ```json
   {
     "email": "admin@donationhub.org",
     "password": "Admin@StrongPassword2026!"
   }
   ```
3. Copy the returned `accessToken`.
4. Click the **"Authorize"** button in Scalar UI (top bar or next to protected endpoints).
5. Paste your token under **Bearer Authentication**.
6. All subsequent requests to protected endpoints (e.g. `GET /api/v1/auth/me`, `POST /api/v1/categories`, `POST /api/v1/admin/staff`) will automatically include `Authorization: Bearer <token>`.

---

## 🛡️ Core Architectural Decisions & Trade-Offs (Oral Defense Guide)

The following architectural decisions are deliberately designed to ensure high performance, security, and scalability:

### 1. Command-Query Separation (CQS)
- **Writes:** Coordinated through `IGenericRepository<T>` and `IUnitOfWork`. Enforces ACID transaction boundaries, tracks entity state changes, and validates business invariants prior to commit.
- **Reads:** Direct DbContext projection with `.AsNoTracking()` to DTOs. Bypasses entity change tracking overhead and snapshot allocation, achieving maximum read throughput and lower garbage collection (GC) pressure.

### 2. Rich Domain Model vs. Anemic Domain Model
- All domain rules and invariants are encapsulated within domain entities (`Campaign`, `Donation`, `ApplicationUser`, `Category`).
- All entity property setters are `private` or `protected`.
- Entities can only be mutated through explicit, business-meaningful methods (`Activate()`, `ReceiveDonation()`, `Cancel()`, etc.).
- Value Objects (`Money`) encapsulate amount and currency validation, preventing invalid state instantiation anywhere in the system.

### 3. SHA-256 Hashed Refresh Tokens & Atomic Concurrency Protection
- Refresh tokens are never stored in plaintext in the database.
- A raw cryptographic random string is issued to the client, while its **SHA-256 hash** is stored in SQL Server.
- **Atomic Rotation (Replay Attack Defense):** Single-use rotation is enforced atomically at the database level using `ExecuteUpdateAsync` within a transaction (`WHERE Id == @id AND RevokedAt IS NULL`). If concurrent requests attempt to reuse the same refresh token, only one succeeds and the other immediately fails with `401 Unauthorized (Auth.RefreshTokenInvalid)`.

### 4. Soft Delete Interceptor vs. Repository Filtering
- Implemented via `ISoftDeletable` on `Campaign` and `Category`, powered by EF Core `SaveChangesInterceptor` (`SoftDeleteInterceptor`).
- Automatically intercepts `EntityState.Deleted` and converts it into `IsDeleted = true` and `DeletedAtUtc = DateTime.UtcNow`.
- Combined with EF Core **Global Query Filters** (`builder.HasQueryFilter(e => !e.IsDeleted)`), ensuring developers never accidentally leak soft-deleted records across any query in the system.
- Filtered unique indexes (`WHERE [IsDeleted] = 0`) allow categories to reuse names after soft deletion.

### 5. Invariant 10: Referential Integrity on Category Deletion
- A category cannot be deleted if any campaigns are linked to it.
- To protect historical audit trails and referential integrity even with soft-deleted campaigns, the validation query explicitly calls `.IgnoreQueryFilters()`:
  ```csharp
  var hasCampaigns = await _dbContext.Campaigns
      .IgnoreQueryFilters()
      .AnyAsync(c => c.CategoryId == id, cancellationToken);
  ```
  If campaigns exist, it maps directly to `409 Conflict` with error code `Category.HasCampaigns`.

### 6. Fail-Fast Options Validation
- Registered options (`JwtOptions`, `SeedAdminOptions`, `DonationOptions`) use `.ValidateDataAnnotations()` and `.ValidateOnStart()`.
- If an essential secret or misconfigured value is missing, the application fails immediately during container initialization (`IHost.Start()`), preventing broken or insecure containers from accepting traffic in production.

### 7. Asynchronous I/O & Service Lifetimes
- `AppDbContext` is registered as **Scoped**; never Singleton.
- Wrapping EF Core asynchronous calls in `Task.Run` is strictly prohibited. The system relies entirely on native asynchronous I/O completion ports (IOCP) to avoid thread pool starvation and maximize throughput under load.

---

### 8. Sprint 2 Architectural Deliverables & Design Rationale

DonationHub Sprint 2 transitions the platform into a use-case-driven architecture powered by **CQRS with MediatR**, the **Result Pattern**, **RFC 9457 ProblemDetails**, **Optimistic Concurrency**, and comprehensive **Unit Testing**:

#### 1. CQRS Pattern & Vertical Slices (Task 1)
- Every feature is completely encapsulated into its own vertical slice folder containing: Command/Query, Handler, Validator, and DTOs.
- **Read/Write Split Rationale (SRS §3.3 Rule 5):**
  - **Commands (Write-Path):** Route through `IGenericRepository<T>` and `IUnitOfWork` to load tracked aggregates, enforce domain invariants inside entity methods, and commit transactional state changes via `SaveChangesAsync`.
  - **Queries (Read-Path):** Intentionally bypass repositories and query `IAppDbContext` directly with `.AsNoTracking()` and LINQ `.Select()` projections. This eliminates Entity Framework change-tracker memory allocation, avoids loading unneeded columns, and yields maximum query throughput and execution speed.

#### 2. Cooperative Cancellation & TimeProvider (Task 2)
- `CancellationToken` is accepted across all controller actions and forwarded through MediatR pipeline behaviors down to EF Core async queries, gracefully aborting server-side query work if clients disconnect (`HttpContext.RequestAborted`).
- Direct invocation of `DateTime.UtcNow` is strictly forbidden across application handlers and domain entities. The system relies on `TimeProvider.System` (registered in DI) and `FakeTimeProvider` in unit tests, ensuring complete determinism in temporal tests.

#### 3. Optimistic Concurrency Control (Task 3 & CMP-10)
- `Campaign` entity includes a `byte[] RowVersion` concurrency token configured with `.IsRowVersion()` in EF Core.
- During updates (`PUT /api/v1/campaigns/{id}`), incoming client `RowVersion` is bound as the original value. Concurrent updates catch `DbUpdateConcurrencyException` in `UpdateCampaignCommandHandler` and map it cleanly to `CampaignErrors.ConcurrencyConflict` (HTTP 409 Conflict).

#### 4. Result Pattern & Domain Error Catalogue (Task 4)
- Business failures are returned as explicit domain data rather than thrown exceptions using `Result` and `Result<T>`.
- The `ErrorCatalogue` exposes all 20 static error codes and HTTP mappings defined in SRS §6.1 across Authentication, Categories, Campaigns, Donations, and Validation.
- `ResultExtensions.ToActionResult` seamlessly converts `Result` domain outcomes into proper RESTful responses (200, 201, 204, 400, 401, 403, 404, 409, 422).

#### 5. Automatic Validation Pipeline (Task 5)
- `ValidationBehavior<TRequest, TResponse>` intercepts all MediatR requests before reaching handlers.
- When input validation fails, it short-circuits execution, aggregates field-level errors into a dictionary, and returns `ValidationErrors.Failed` (400 Bad Request) without invoking handlers.

#### 6. RFC 9457 ProblemDetails & Global Exception Handling (Task 6)
- `GlobalExceptionHandler` implements ASP.NET Core `IExceptionHandler` to intercept unhandled server errors.
- Formats responses compliant with RFC 9457 `application/problem+json`, including `traceId`, `title`, `status`, and sanitized error details without leaking database internals.

#### 7. Campaigns Module (Task 7)
- Rich domain entity enforcing 10 domain invariants (CMP-01 through CMP-11).
- Bilingual data selection based on `Accept-Language` headers (`ar` / `en`) for public endpoints and full bilingual details for admin endpoints.
- Real-time computation of `ProgressPercent` (capped at 100%) and `DaysLeft` (relative to `TimeProvider`, never negative).

#### 8. Automated Unit Testing (Task 8)
- Test suite implemented in `tests/DonationHub.UnitTests` using **xUnit**, **Moq [4.18.4]**, **FluentAssertions [7.0.0]**, and `Microsoft.Extensions.TimeProvider.Testing`.
- 69 automated unit tests verifying all 16 suggested test cases from the Sprint 2 Task Guide (Domain Invariants, Calculations, Validators, Handlers, Concurrency, and Behaviors) with 100% pass rate.

---

## 📡 API Endpoints Reference

### 🔐 Authentication & Identity (`/api/v1/auth`)
| Method | Endpoint | Authorization | Description |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/v1/auth/register` | Anonymous | Register a new Donor account |
| `POST` | `/api/v1/auth/login` | Anonymous | Authenticate and obtain Access & Refresh tokens |
| `POST` | `/api/v1/auth/refresh` | Anonymous | Rotate Refresh token and obtain new Access token (Atomic single-use) |
| `POST` | `/api/v1/auth/logout` | Authenticated | Revoke an active Refresh token upon logout |
| `GET` | `/api/v1/auth/me` | Authenticated | Retrieve profile details of authenticated user |

### 👑 Administration (`/api/v1/admin`)
| Method | Endpoint | Authorization | Description |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/v1/admin/staff` | `Role: Admin` | Provision a new Staff member account |

### 📂 Categories (`/api/v1/categories`)
| Method | Endpoint | Authorization | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/v1/categories` | Anonymous | Retrieve all active categories (Bilingual) |
| `GET` | `/api/v1/categories/{id}` | Anonymous | Retrieve a specific category by ID |
| `POST` | `/api/v1/categories` | `Role: Admin` | Create a new category (Enforces unique names) |
| `PUT` | `/api/v1/categories/{id}` | `Role: Admin` | Update an existing category |
| `DELETE` | `/api/v1/categories/{id}` | `Role: Admin` | Soft-delete a category (Guarded by Invariant 10, returns 409 if campaigns exist) |

### 🎯 Campaigns (`/api/v1/campaigns`)
| Method | Endpoint | Authorization | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/v1/campaigns` | Anonymous | Retrieve active campaigns (Localized via Accept-Language) |
| `GET` | `/api/v1/campaigns/success-stories` | Anonymous | Retrieve completed campaigns (Success Stories) |
| `GET` | `/api/v1/campaigns/{id}` | Anonymous | Retrieve campaign details with computed progress and days left |
| `POST` | `/api/v1/campaigns` | `Role: Admin` | Create a new campaign (CMP-01) |
| `PUT` | `/api/v1/campaigns/{id}` | `Role: Admin` | Update campaign with RowVersion optimistic concurrency (CMP-02, CMP-10) |
| `DELETE` | `/api/v1/campaigns/{id}` | `Role: Admin` | Soft-delete a campaign (Guarded against campaigns with donations) |

---

## 🧪 Unit & Integration Testing

The unit testing project is executed via:
```bash
dotnet test tests/DonationHub.UnitTests/DonationHub.UnitTests.csproj
```
Results: **69 tests passing (0 failures, 0 skipped)**.

---

## 🏷️ Sprint Submission Note

- **Sprint 1 Submission:** Delivery tag `sprint-1`.
- **Sprint 2 Submission:** Delivery tag `sprint-2`.
- **Commit History:** Follows [Conventional Commits](https://www.conventionalcommits.org/) standards.
