# Mesh 24/7 Backend — Implementation Progress

**Last Updated:** 2026-12-09  
**Workspace Root:** `c:\Users\ELTOP\source\repos\Mesh 24 Ala 7`  
**Backend Root:** `c:\Users\ELTOP\source\repos\Mesh 24 Ala 7\Backend`  
**Solution File:** `Backend/Mesh247.sln`

---

## 1. Project Overview

- **Project Name:** Mesh 24/7 Backend
- **Target Framework:** `.NET 8` (`net8.0`)
- **Architecture:** 4-Layer Clean Architecture (`Mesh247.Domain`, `Mesh247.Application`, `Mesh247.Infrastructure`, `Mesh247.WebApi`) using Repository Pattern, Unit of Work Pattern, CQRS with MediatR, FluentValidation, Entity Framework Core, SQL Server, ASP.NET Core Identity, and JWT Authentication.

---

## 2. Current Status

- **Current Phase:** Phase 5.1 (Password Recovery) Completed — Ready for Work Profile APIs
- **Last Completed Task:** Implemented and verified `POST /api/auth/forgot-password` and `POST /api/auth/reset-password` using ASP.NET Core Identity's built-in password reset tokens (no extra DB tables or migrations), `IEmailService` / `SmtpEmailService` with Development-only pickup file fallback (disabled in Production), clean build (`0` warnings, `0` errors), and full end-to-end HTTP verification.
- **Next Task:** Confirm open Work Profile decisions (`WorkHoursPerDay` allowed range/precision, `Designation` 0–5 labels, `GET /work-profile` before initial setup) and implement Work Profile APIs.

---

## 3. Implementation Phases

### Phase 1: Backend Initialization
- **Status:** Completed
- **Actual Workspace & Solution Locations:**
  - Repository root: `c:\Users\ELTOP\source\repos\Mesh 24 Ala 7`
  - Backend root: `c:\Users\ELTOP\source\repos\Mesh 24 Ala 7\Backend`
  - Solution: `Backend/Mesh247.sln` (alongside `Backend/docs/` and `Backend/src/`)
  - Startup project (first code project in `Mesh247.sln`): `Backend/src/Mesh247.WebApi/Mesh247.WebApi.csproj`
- **Implemented Components (Created Projects & Responsibilities):**
  - `Backend/src/Mesh247.Domain` (`net8.0` classlib): Core domain entities and enums (`Common/`, `Entities/`, `Enums/`). No external package dependencies.
  - `Backend/src/Mesh247.Application` (`net8.0` classlib): CQRS use cases, MediatR handlers, FluentValidation validators, DTOs, `Result<T>`, and repository/service interfaces (`Common/Behaviors/`, `Common/Models/`, `Common/Options/`, `Dtos/`, `Features/`, `Interfaces/Repositories/`, `Interfaces/Services/`, `DependencyInjection.cs`).
  - `Backend/src/Mesh247.Infrastructure` (`net8.0` classlib): EF Core persistence, SQL Server, repositories, Unit of Work, Identity/JWT, and external services (`Identity/`, `Persistence/Configurations/`, `Persistence/Data/`, `Persistence/Migrations/`, `Persistence/Repositories/`, `Services/`, `DependencyInjection.cs`).
  - `Backend/src/Mesh247.WebApi` (`net8.0` webapi): HTTP host, thin controllers, middleware, and DI composition root (`Controllers/`, `Extensions/`, `Middleware/`, `Program.cs`, `appsettings.json`, `appsettings.Development.json`).
- **Project References & Dependency Directions (Clean Architecture — strictly inward):**
  - `Mesh247.Domain` → *(none)*
  - `Mesh247.Application` → `Mesh247.Domain`
  - `Mesh247.Infrastructure` → `Mesh247.Application`, `Mesh247.Domain`
  - `Mesh247.WebApi` → `Mesh247.Application`, `Mesh247.Infrastructure`
- **Installed NuGet Packages & Purposes:**
  - `Mesh247.Domain`: *(none)* — keeps core domain dependency-free at initialization.
  - `Mesh247.Application`:
    - `MediatR` (`12.4.1`) — registers CQRS MediatR services from the Application assembly.
    - `FluentValidation.DependencyInjectionExtensions` (`11.11.0`) — registers FluentValidation validators from the Application assembly.
  - `Mesh247.Infrastructure`:
    - `Microsoft.Extensions.Configuration.Abstractions` (`8.0.0`) — provides `IConfiguration` for `AddInfrastructureServices`.
    - `Microsoft.Extensions.DependencyInjection.Abstractions` (`8.0.2`) — provides `IServiceCollection` for `AddInfrastructureServices`.
  - `Mesh247.WebApi`:
    - `Swashbuckle.AspNetCore` (`6.6.2`) — OpenAPI/Swagger generation (enabled in Development only).
- **Dependency Injection Setup:**
  - `Mesh247.Application/DependencyInjection.cs`: `AddApplicationServices(this IServiceCollection services)` registers `AddMediatR(...)` and `AddValidatorsFromAssembly(...)` for the executing assembly.
  - `Mesh247.Infrastructure/DependencyInjection.cs`: `AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)` validates `configuration` is non-null and serves as the Infrastructure DI extension point.
  - `Mesh247.WebApi/Program.cs`: Registers `AddControllers()`, `AddProblemDetails()`, `AddEndpointsApiExplorer()`, `AddSwaggerGen()`, `AddApplicationServices()`, and `AddInfrastructureServices(builder.Configuration)`; configures Development-only `UseSwagger()` / `UseSwaggerUI()`, `UseHttpsRedirection()`, and `MapControllers()`.
- **Files Created or Modified:**
  - Created: `Backend/Mesh247.sln`, `Backend/src/Mesh247.Domain/Mesh247.Domain.csproj`, `Backend/src/Mesh247.Application/Mesh247.Application.csproj`, `Backend/src/Mesh247.Application/DependencyInjection.cs`, `Backend/src/Mesh247.Infrastructure/Mesh247.Infrastructure.csproj`, `Backend/src/Mesh247.Infrastructure/DependencyInjection.cs`, `Backend/src/Mesh247.WebApi/Mesh247.WebApi.csproj`, `Backend/src/Mesh247.WebApi/Program.cs`, `Backend/src/Mesh247.WebApi/appsettings.json`, `Backend/src/Mesh247.WebApi/appsettings.Development.json`, `Backend/src/Mesh247.WebApi/Properties/launchSettings.json`, `Backend/docs/PRE_IMPLEMENTATION_REVIEW.md`, `Backend/docs/IMPLEMENTATION_PROGRESS.md`.
  - Documentation files updated (aligned with the 12 approved implementation decisions): `Backend/docs/PROJECT_REQUIREMENTS_v0.1.md`, `Backend/docs/BUSINESS_RULES_v0.1.md`, `Backend/docs/DATABASE_DESIGN_DRAFT_v0.1.md`, `Backend/docs/API_CONTRACTS_DRAFT_v0.1.md`, `Backend/docs/ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md`, `Backend/docs/BACKEND_IMPLEMENTATION_GUIDE.md`.
- **Tests and Build Status:**
  - Build command: `dotnet build Backend\Mesh247.sln --no-incremental`
  - Build result: Succeeded (`EXIT_CODE=0`, all 4 `net8.0` assemblies compiled).
  - Warnings: `0` | Errors: `0`
  - Tests: No test projects created yet (planned for Phase 9).
- **Remaining Tasks:** None for Phase 1.
- **Known Issues:** None.

---

### Phase 2: Database Foundation
- **Status:** Completed
- **Implemented Components:**
  - `ApplicationDbContext` (`Mesh247.Infrastructure/Persistence/Data/ApplicationDbContext.cs`): Inherits `DbContext` (structured to switch cleanly to `IdentityDbContext<ApplicationUser>` in the Authentication phase) and applies `IEntityTypeConfiguration<T>` configurations automatically from the Infrastructure assembly via `ApplyConfigurationsFromAssembly`.
  - SQL Server Configuration (`Mesh247.Infrastructure/DependencyInjection.cs`, `Mesh247.WebApi/Mesh247.WebApi.csproj`, `appsettings.json`, `appsettings.Development.json`): Reads `ConnectionStrings:DefaultConnection` (failing fast if missing/empty), registers `ApplicationDbContext` with `UseSqlServer`, `EnableRetryOnFailure()`, and `MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)`. Configured `.NET User Secrets` (`UserSecretsId`) on `Mesh247.WebApi` for Development and environment variable / hosting configuration (`ConnectionStrings__DefaultConnection`) for Production. Both `appsettings.json` and `appsettings.Development.json` contain empty placeholders with zero hardcoded credentials.
  - Safe Connectivity Verification (`Mesh247.WebApi/Program.cs`): Added CLI-only `--verify-db` mode that resolves `ApplicationDbContext`, calls `Database.CanConnectAsync()`, prints a sanitized status message (never exposing credentials or creating tables/migrations), and exits without exposing any public HTTP diagnostic endpoint.
  - Generic Repository Pattern (`IRepository<T>` in `Mesh247.Application/Interfaces/Repositories/IRepository.cs`, `Repository<T>` in `Mesh247.Infrastructure/Persistence/Repositories/Repository.cs`): Encapsulates all EF Core operations (`GetByIdAsync`, `GetAllAsync`, `FindAsync`, `AnyAsync`, `CountAsync`, `AddAsync`, `Update`, `Delete`) inside Infrastructure without exposing `IQueryable<T>` outside Infrastructure. No speculative specialized repositories added yet.
  - Unit of Work (`IUnitOfWork` in `Mesh247.Application/Interfaces/IUnitOfWork.cs`, `UnitOfWork` in `Mesh247.Infrastructure/Persistence/Repositories/UnitOfWork.cs`): Provides generic `Repository<TEntity>()` access backed by a `ConcurrentDictionary<Type, object>`, async `SaveChangesAsync`, and `ExecuteInTransactionAsync` using EF Core's `CreateExecutionStrategy()` for compatibility with `EnableRetryOnFailure()`.
  - Infrastructure DI Registration: Registers `ApplicationDbContext`, `IRepository<>` → `Repository<>`, and `IUnitOfWork` → `UnitOfWork` as scoped services in `AddInfrastructureServices`.
- **NuGet Packages Added:**
  - `Mesh247.Infrastructure`: `Microsoft.EntityFrameworkCore.SqlServer` (`8.0.11`) — EF Core 8 runtime and SQL Server database provider.
  - *(No packages added to `Mesh247.Domain`, `Mesh247.Application`, or `Mesh247.WebApi`; `Microsoft.EntityFrameworkCore.Design` and Identity packages are deferred until the Authentication phase when the first migration is created.)*
- **Files Created or Modified:**
  - Created: `Backend/src/Mesh247.Application/Interfaces/Repositories/IRepository.cs`, `Backend/src/Mesh247.Application/Interfaces/IUnitOfWork.cs`, `Backend/src/Mesh247.Infrastructure/Persistence/Data/ApplicationDbContext.cs`, `Backend/src/Mesh247.Infrastructure/Persistence/Repositories/Repository.cs`, `Backend/src/Mesh247.Infrastructure/Persistence/Repositories/UnitOfWork.cs`.
  - Modified: `Backend/src/Mesh247.Infrastructure/Mesh247.Infrastructure.csproj`, `Backend/src/Mesh247.Infrastructure/DependencyInjection.cs`, `Backend/src/Mesh247.WebApi/Mesh247.WebApi.csproj`, `Backend/src/Mesh247.WebApi/Program.cs`, `Backend/src/Mesh247.WebApi/appsettings.json`, `Backend/src/Mesh247.WebApi/appsettings.Development.json`, `Backend/docs/IMPLEMENTATION_PROGRESS.md`.
- **Tests and Build Status:**
  - Build command: `dotnet build Backend\Mesh247.sln --no-incremental`
  - Build result: Succeeded (`0` warnings, `0` errors; all 4 `net8.0` projects compiled).
  - Live DB check: Ready for local execution via `dotnet run --project Backend\src\Mesh247.WebApi -- --verify-db` after storing MonsterASP.NET (`db86500`) connection string in User Secrets.
  - Tests: No test projects created yet (planned for Phase 9).
- **Remaining Tasks:** Local execution of `dotnet user-secrets set` and `--verify-db` against MonsterASP.NET (`db86500`). (Identity integration, `ApplicationUser`, domain entities, and the first meaningful EF Core migration are intentionally deferred to Phase 3+.)
- **Known Issues:** None.

---

### Phase 3, Phase 5 & Phase 5.1: Authentication (Foundation + Core Endpoints + Password Recovery)
- **Status:** Completed *(Register, Login, Refresh, Logout, Forgot Password, and Reset Password implemented & verified)*
- **Implemented Components:**
  - **Foundation:** `ApplicationUser` (`IdentityUser` + `FullName`, `CreatedAtUtc`, `UpdatedAtUtc`), `IdentityDbContext<ApplicationUser>`, `ApplicationUserConfiguration`, ASP.NET Core Identity (`AddIdentityCore` + roles + EF stores + `SignInManager` + default token providers), `JwtSettings` (with `RefreshTokenDurationInDays` + `ValidateDataAnnotations().ValidateOnStart()`), JWT Bearer authentication (`ClockSkew = TimeSpan.Zero`), `ClaimsPrincipalExtensions.GetRequiredUserId`, and Swagger Bearer security config.
  - **Refresh Token Storage Design:** Added `RefreshToken` entity (`Mesh247.Domain/Entities/RefreshToken.cs`) and `RefreshTokenConfiguration` (`RefreshTokens` table, FK → `AspNetUsers.Id` with `DeleteBehavior.Restrict`). Tokens are generated with 64 CSPRNG bytes (`RandomNumberGenerator.GetBytes(64)` Base64Url) and stored exclusively as 64-char SHA-256 hex hashes (`TokenHash`, unique index `IX_RefreshTokens_TokenHash`) with `ExpiresAtUtc`, `RevokedAtUtc`, and `ReplacedByTokenHash`. Integrated via `IRefreshTokenRepository` / `RefreshTokenRepository` exposed on `IUnitOfWork` / `UnitOfWork`. Reusing an already-revoked/rotated refresh token triggers revocation of all remaining active refresh tokens for that user.
  - **Application CQRS & Error Handling:** `Result` / `Result<T>` internal models, MediatR `ValidationBehavior<,>`, `IIdentityAuthService` / `IdentityAuthService` (keeping Identity/EF out of `Mesh247.Application`), `ITokenService` / `TokenService`, Auth DTOs, and six vertical slices (`Register`, `Login`, `RefreshToken`, `Logout`, `ForgotPassword`, `ResetPassword`).
  - **Email Service (Phase 5.1):** `EmailSettings` (`Mesh247.Application/Common/Options/EmailSettings.cs`), `IEmailService` (`Mesh247.Application/Interfaces/Services/IEmailService.cs`), and `SmtpEmailService` (`Mesh247.Infrastructure/Services/Email/SmtpEmailService.cs`) using `System.Net.Mail.SmtpClient` (zero extra NuGet packages). Supports `Host`, `Port`, `EnableSsl`, `SenderEmail`, `SenderDisplayName`, `Username`, `Password`, `FrontendBaseUrl`, and `ResetPasswordRoute`. When SMTP `Host` is unconfigured in `Development`, writes a local pickup file to `%TEMP%\mesh247-dev-emails\` without logging the reset token or exposing it in API responses; strictly disabled in Production.
  - **WebApi Endpoints (`AuthController` + `ApiControllerBase` + `GlobalExceptionHandler`):**
    - `POST /api/auth/register` (`[AllowAnonymous]`): `201`, `400`, `409`.
    - `POST /api/auth/login` (`[AllowAnonymous]`): `200`, `400`, `401`, `423`.
    - `POST /api/auth/refresh` (`[AllowAnonymous]`): `200`, `400`, `401` (atomic rotation + reuse detection).
    - `POST /api/auth/logout` (`[Authorize]`): `204`, `400`, `401`.
    - `POST /api/auth/forgot-password` (`[AllowAnonymous]`): `200` (always identical generic response whether email exists or not; never returns or logs reset token), `400`.
    - `POST /api/auth/reset-password` (`[AllowAnonymous]`): `200` (decodes Base64Url token, calls `UserManager.ResetPasswordAsync`, revokes active refresh tokens), `400` (`ValidationProblemDetails` / `ProblemDetails`).
- **Migration Details:**
  - `20261209185613_AddRefreshTokensTable` (additive only; creates `RefreshTokens` table). No new tables or migrations were needed for Phase 5.1 (uses ASP.NET Core Identity's built-in password reset token provider).
- **Files Created or Modified (Phase 5 & 5.1 Additions):**
  - Phase 5 Created: `RefreshToken.cs`, `Result.cs`, `ValidationBehavior.cs`, `AuthDtos.cs`, `IRefreshTokenRepository.cs`, `IIdentityAuthService.cs`, `Features/Authentication/Commands/{Register,Login,RefreshToken,Logout}/*.cs`, `IdentityAuthService.cs`, `RefreshTokenConfiguration.cs`, `RefreshTokenRepository.cs`, `20261209185613_AddRefreshTokensTable.cs` & Designer, `GlobalExceptionHandler.cs`, `ApiControllerBase.cs`, `AuthController.cs`.
  - Phase 5.1 Created: `Backend/src/Mesh247.Application/Common/Options/EmailSettings.cs`, `Backend/src/Mesh247.Application/Interfaces/Services/IEmailService.cs`, `Backend/src/Mesh247.Application/Features/Authentication/Commands/ForgotPassword/{ForgotPasswordCommand,ForgotPasswordCommandValidator,ForgotPasswordCommandHandler}.cs`, `Backend/src/Mesh247.Application/Features/Authentication/Commands/ResetPassword/{ResetPasswordCommand,ResetPasswordCommandValidator,ResetPasswordCommandHandler}.cs`, `Backend/src/Mesh247.Infrastructure/Services/Email/SmtpEmailService.cs`.
  - Phase 5.1 Modified: `Backend/src/Mesh247.Application/Dtos/Auth/AuthDtos.cs`, `Backend/src/Mesh247.Application/Interfaces/Services/IIdentityAuthService.cs`, `Backend/src/Mesh247.Infrastructure/Identity/IdentityAuthService.cs`, `Backend/src/Mesh247.Infrastructure/DependencyInjection.cs`, `Backend/src/Mesh247.WebApi/Controllers/AuthController.cs`, `Backend/src/Mesh247.WebApi/appsettings.json`, `Backend/src/Mesh247.WebApi/appsettings.Development.json`, `Backend/docs/IMPLEMENTATION_PROGRESS.md`.
- **Tests and Build Status:**
  - Build command: `dotnet build Backend\Mesh247.sln --no-incremental` — Succeeded (`0` warnings, `0` errors).
  - Phase 5 Live HTTP Verification: All Register, Login, Refresh rotation/reuse, Logout, and invalid/expired refresh token tests passed.
  - Phase 5.1 Live HTTP Verification (against LocalDB `Mesh247Db`, ephemeral test user & temp pickup files cleaned up afterward):
    - Swagger JSON exposes all 6 auth endpoints (`/api/auth/register`, `/api/auth/login`, `/api/auth/refresh`, `/api/auth/logout`, `/api/auth/forgot-password`, `/api/auth/reset-password`).
    - Forgot Password unknown email → `200` (`0` pickup files); existing email → `200` (identical generic response, `EXPOSES_TOKEN=False`, `1` Dev pickup file written).
    - Reset Password mismatched passwords → `400`; invalid token → `400`; valid token → `200`; reused/invalidated token → `400`.
    - Login with old password → `401`; login with new password → `200`.
    - *(Note: Wall-clock expiration of Identity's default 1-day `DataProtectorTokenProvider` token was not waited out in real time; token invalidation after reset via SecurityStamp was verified directly.)*
- **Remaining Setup Steps / Known Issues:**
  - Configure real SMTP credentials (`EmailSettings:Host`, `EmailSettings:SenderEmail`, `EmailSettings:Username`, `EmailSettings:Password`, `EmailSettings:FrontendBaseUrl`) via User Secrets locally and environment variables in Production when ready to send real emails.
  - Open decisions still pending for future Auth enhancements: email verification requirement, custom password complexity/lockout thresholds, and terms/privacy consent timestamp/version columns.

---

### Phase 4: Complete Core Database Schema
- **Status:** Completed
- **Implemented Components:**
  - `BaseEntity` (`Mesh247.Domain/Common/BaseEntity.cs`) and 6 domain enums (`Gender`, `CompanyType`, `ProcessingStatus`, `RiskLevel`, `ExplanationDirection`, `PredictionAttemptOutcome`).
  - 6 core domain entities (`WorkProfile`, `CheckIn`, `CheckInProfileSnapshot`, `Prediction`, `PredictionExplanation`, `PredictionAttempt`) + navigation properties (`WorkProfile`, `CheckIns`) on `ApplicationUser`.
  - Immutable `init`-only answer fields on `CheckIn` and all snapshot fields on `CheckInProfileSnapshot`; `double.IsFinite` guards on `Prediction.BurnRateScore` and `PredictionExplanation.ShapValue`.
  - 6 `IEntityTypeConfiguration<T>` classes (`WorkProfileConfiguration`, `CheckInConfiguration`, `CheckInProfileSnapshotConfiguration`, `PredictionConfiguration`, `PredictionExplanationConfiguration` with explicit ML contract direction mapping `increases_prediction`/`decreases_prediction`/`no_effect`, `PredictionAttemptConfiguration`), auto-discovered via `ApplyConfigurationsFromAssembly`.
  - Updated `ApplicationDbContext` (`IdentityDbContext<ApplicationUser>`) exposing all 6 `DbSet<T>` properties.
  - Generic Repository (`IRepository<T>` / `Repository<T>`) and Unit of Work (`IUnitOfWork` / `UnitOfWork`) preserved intact and compatible with all entities.
- **Relationships Implemented (all with `DeleteBehavior.Restrict` / SQL `NO_ACTION`):**
  1. `ApplicationUser 1 — 0..1 WorkProfile` (`IX_WorkProfiles_UserId` unique)
  2. `ApplicationUser 1 — * CheckIn` (`IX_CheckIns_UserId_SubmittedAtUtc` DESC, `IX_CheckIns_ProcessingStatus_SubmittedAtUtc`, no per-week uniqueness)
  3. `CheckIn 1 — 1 CheckInProfileSnapshot` (`IX_CheckInProfileSnapshots_CheckInId` unique)
  4. `CheckIn 1 — 0..1 Prediction` (`IX_Predictions_CheckInId` unique)
  5. `Prediction 1 — * PredictionExplanation` (`IX_PredictionExplanations_PredictionId_DisplayOrder`)
  6. `CheckIn 1 — * PredictionAttempt` (`IX_PredictionAttempts_CheckInId_AttemptNumber` unique)
- **Migration & Database Update:**
  - Migration Name: `20261209184817_AddCoreApplicationTables` (additive only; zero modifications to existing Identity tables/data).
  - Applied to LocalDB `Mesh247Db`: Succeeded (`20261209184102_InitialIdentitySchema` and `20261209184817_AddCoreApplicationTables` both recorded in `__EFMigrationsHistory`).
  - Verified directly in `Mesh247Db`: 14 tables (7 intact `AspNet*` Identity tables + 6 new core tables + `__EFMigrationsHistory`), 6 FKs (`NO_ACTION`), 7 indexes (4 unique, 3 query), and 6 check constraints (`Designation` 0–5 on `WorkProfiles` & `CheckInProfileSnapshots`, `MentalFatigueScore` 0–10, `ResourceAllocation` 1–10, `AttemptCount` >= 0, `AttemptNumber` >= 1).
- **Files Created or Modified:**
  - Created: `Backend/src/Mesh247.Domain/Common/BaseEntity.cs`, `Backend/src/Mesh247.Domain/Enums/{Gender,CompanyType,ProcessingStatus,RiskLevel,ExplanationDirection,PredictionAttemptOutcome}.cs`, `Backend/src/Mesh247.Domain/Entities/{WorkProfile,CheckIn,CheckInProfileSnapshot,Prediction,PredictionExplanation,PredictionAttempt}.cs`, `Backend/src/Mesh247.Infrastructure/Persistence/Configurations/{WorkProfileConfiguration,CheckInConfiguration,CheckInProfileSnapshotConfiguration,PredictionConfiguration,PredictionExplanationConfiguration,PredictionAttemptConfiguration}.cs`, `Backend/src/Mesh247.Infrastructure/Persistence/Migrations/20261209184817_AddCoreApplicationTables.cs`, `Backend/src/Mesh247.Infrastructure/Persistence/Migrations/20261209184817_AddCoreApplicationTables.Designer.cs`.
  - Modified: `Backend/src/Mesh247.Domain/Entities/ApplicationUser.cs`, `Backend/src/Mesh247.Infrastructure/Persistence/Data/ApplicationDbContext.cs`, `Backend/src/Mesh247.Infrastructure/Persistence/Migrations/ApplicationDbContextModelSnapshot.cs`, `Backend/docs/IMPLEMENTATION_PROGRESS.md`.
- **Tests and Build Status:**
  - Build command: `dotnet build Backend\Mesh247.sln --no-incremental` — Succeeded (`0` warnings, `0` errors).
  - Schema verification: Passed via `sqlcmd` against LocalDB `Mesh247Db`.
- **Remaining Tasks:** None for Phase 4.
- **Known Issues:** Unresolved design decisions deferred to feature phases: `WorkHoursPerDay` allowed business min/max range (stored with `decimal(5,2)`, no unapproved SQL range constraint), `Gender` nullability if ever made optional, `BurnRateScore` out-of-range `[0, 1]` policy, and account/data deletion retention policy (`DeleteBehavior.Restrict` retained safely until approved).

---

### Phase 5: Work Profile APIs
- **Status:** Not Started
- **Implemented Components:** Domain entity (`WorkProfile`), enums (`Gender`, `CompanyType`), and EF Core configuration completed in Phase 4.
- **Files Created or Modified:** None for Application/WebApi yet.
- **Tests and Build Status:** Not run.
- **Remaining Tasks:**
  - Implement `GetWorkProfileQuery`, `UpsertWorkProfileCommand`, validators, DTOs, and `WorkProfileController` (plus specialized repository only if needed).
- **Known Issues:**
  - Open decisions pending: `WorkHoursPerDay` allowed range and decimal precision, `Designation` 0–5 labels, `Gender` nullability, and `GET /work-profile` behavior before initial profile creation (`404` vs. `200` with `isComplete: false`).

---

### Phase 6: Check-in Management APIs
- **Status:** Not Started
- **Implemented Components:** Domain entities (`CheckIn`, `CheckInProfileSnapshot`, `Prediction`, `PredictionExplanation`, `PredictionAttempt`), enums, and EF Core configurations completed in Phase 4.
- **Files Created or Modified:** None for Application/WebApi yet.
- **Tests and Build Status:** Not run.
- **Remaining Tasks:**
  - Implement specialized repositories (`ICheckInRepository`, `IPredictionRepository`) with atomic `Processing` transition where required.
  - Implement `SubmitCheckInCommand`, `RetryCheckInPredictionCommand`, `GetCheckInHistoryQuery`, `GetCheckInDetailsQuery`, validators, DTOs, and `CheckInsController`.
- **Known Issues:**
  - Open decisions pending: retry limits/backoff, stale `Processing` lock recovery, `Idempotency-Key` support, pagination defaults/limits, and exact `CheckInDetails` / `Retry` response DTOs.

---

### Phase 7: ML Integration
- **Status:** Not Started
- **Implemented Components:** None yet.
- **Files Created or Modified:** None yet.
- **Tests and Build Status:** Not run.
- **Remaining Tasks:**
  - Verify live FastAPI codebase and `/openapi.json` against `ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §10.
  - Implement `FastApiMlPredictionService` Typed `HttpClient` (`X-API-Key`, strict snake_case serialization, `bool` → `"Yes"`/`"No"` mapping, `WorkHoursPerDay` excluded, non-omitted numeric keys, `double.IsFinite` validation, sanitized error mapping).
  - Implement `IRiskClassifier` / `RiskClassifier` with configurable thresholds.
- **Known Issues:**
  - Live FastAPI `/openapi.json` not yet verified; `TimeoutSeconds`, out-of-range `[0, 1]` score handling, exact `Low`/`Moderate`/`High` thresholds, and exact 6 SHAP feature strings/labels remain open.

---

### Phase 7: Dashboard and History
- **Status:** Not Started
- **Implemented Components:** None yet.
- **Files Created or Modified:** None yet.
- **Tests and Build Status:** Not run.
- **Remaining Tasks:**
  - Implement `GetDashboardQuery` (`latestCheckIn` vs. `latestPrediction` isolation per BR-11) and `DashboardController`.
  - Finalize History `topFactor` projection and trend chart query/endpoint.
- **Known Issues:**
  - Open decisions pending: `Next Check-in` cadence/timezone calculation, `previousPrediction` delta calculation, `topFactor` formula, all-6 vs. top-3 explanation display, waterfall chart (`base_value` absent), and trend chart endpoint contract.

---

### Phase 8: Privacy Features
- **Status:** Not Started
- **Implemented Components:** None yet.
- **Files Created or Modified:** None yet.
- **Tests and Build Status:** Not run.
- **Remaining Tasks:**
  - Implement `ExportMyDataQuery`, `DeleteMyDataCommand`, and `PrivacyController` once privacy rules are approved.
- **Known Issues:**
  - Blocked on unresolved privacy decisions: export format (`JSON`/`CSV`) & scope, delete-data-only vs. account deletion, soft vs. hard delete (reconciling `DeleteBehavior.Restrict`), confirmation/re-authentication, and retention policy.

---

### Phase 9: Testing and Finalization
- **Status:** Not Started
- **Implemented Components:** None yet.
- **Files Created or Modified:** None yet.
- **Tests and Build Status:** Not run.
- **Remaining Tasks:**
  - Create `tests/Mesh247.UnitTests` and `tests/Mesh247.IntegrationTests`.
  - Add unit tests (validators, `RiskClassifier`, ML JSON serialization invariants, handlers).
  - Add integration tests (per-user `404` ownership isolation, Check-in & snapshot immutability, ML failure retention + snapshot-preserving retry, concurrent retry `409` conflict, Dashboard `latestPrediction` integrity).
  - Finalize cross-cutting middleware (`CorrelationIdMiddleware`, `GlobalExceptionMiddleware`, CORS, `/health`) and end-to-end verification.
- **Known Issues:** None yet.

---

## 4. Technical Decisions

Only decisions explicitly approved in the project documentation or by the project owner:

1. **Architecture & Stack (Fixed):** `.NET 8` 4-Layer Clean Architecture (`Domain`, `Application`, `Infrastructure`, `WebApi`), Repository Pattern, Unit of Work Pattern, CQRS with MediatR, FluentValidation, EF Core, SQL Server, ASP.NET Core Identity, and JWT Authentication. Independent solution (Watad is architectural reference only).
2. **ML Processing Mode (MVP):** Synchronous ML processing.
3. **Profile Snapshot:** Separate `CheckInProfileSnapshot` entity with a one-to-one relationship to `CheckIn`.
4. **Work Hours in Snapshot:** Include `WorkHoursPerDay` in `CheckInProfileSnapshot` for historical reference, but never send it to the ML model or display it as an ML explanation.
5. **Attempt Tracking (Updated in Phase 4):** `PredictionAttempt` table is included in the core schema (`AttemptNumber` unique per `CheckIn`, no secrets/headers stored) to preserve individual retry history, alongside operational summary fields (`AttemptCount`, `LastErrorCode`) on `CheckIn`.
6. **Prediction Cardinality:** One `CheckIn` has at most one successful `Prediction` (unique `CheckInId`).
7. **Imputed Features Storage:** Store `ImputedFeatures` as JSON inside `Prediction`.
8. **Internal vs. API Response Contract:** Use `Result<T>` internally in Application handlers and return unwrapped DTOs for successful API responses.
9. **API Error Format:** Use standard ASP.NET Core `ProblemDetails` / `ValidationProblemDetails` for API errors.
10. **Check-in Persistence on ML Failure:** Return HTTP `201 Created` whenever `CheckIn` is successfully persisted—even if ML processing fails—including its `processingStatus` so the client can retry.
11. **Work Profile Prerequisite:** Require the ML-related `WorkProfile` fields before allowing `CheckIn` creation.
12. **WFH Setup Type & Mapping:** Store `WfhSetupAvailable` as `bool` and explicitly map it to `"Yes"` / `"No"` in ML requests.
13. **ML Numeric Type & Validation:** Use `double` for ML-related numeric values (`MentalFatigueScore`, `BurnRateScore`, `ShapValue`) and validate ML numeric results using `double.IsFinite`.
14. **Core Confirmed Domain Rules:** Strict per-user data isolation via server-derived JWT claims (`404` on cross-user access), multiple Check-ins per week allowed (no per-week uniqueness constraint), Check-ins and snapshots immutable after submission, persist Check-in + snapshot before calling FastAPI (no open DB transaction during HTTP calls), retry targets same Check-in + original snapshot, and newer `Pending`/`Failed` Check-ins never replace `latestPrediction` on the Dashboard.
