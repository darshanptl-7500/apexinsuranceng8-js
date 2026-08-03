# Directory Structure
_Last updated: 2026-07-31_

## Directory Tree

```
/apexinsurance/
├── ApexInsurance.sln                    # Solution file (9 projects)
├── NuGet.config                         # Package source restricted to nuget.org
├── README.md
├── build/                               # Build scripts
├── config/                              # Environment config templates
│   ├── appSettings.config.template      # App settings template
│   └── connectionStrings.config.template # DB connection string template
├── scripts/                             # Utility and deployment PowerShell scripts
├── tools/                               # Dev tooling
│
├── src/
│   ├── API/                             # Apex.Api — ASP.NET Web API 2 host
│   │   ├── App_Start/
│   │   │   ├── UnityConfig.cs           # IoC container registration (Unity)
│   │   │   └── WebApiConfig.cs          # Route registration, CORS, JSON settings
│   │   ├── Controllers/
│   │   │   ├── BaseApiController.cs     # Base class with FromResult() helpers
│   │   │   ├── PoliciesController.cs    # Policy lifecycle (bind/renew/endorse/cancel)
│   │   │   ├── CustomersController.cs
│   │   │   ├── ClaimsController.cs
│   │   │   ├── BrokersController.cs
│   │   │   ├── QuotesController.cs
│   │   │   ├── SubmissionsController.cs
│   │   │   ├── AuthController.cs
│   │   │   ├── UsersController.cs
│   │   │   ├── RolesController.cs
│   │   │   ├── DocumentsController.cs
│   │   │   ├── InvoicesController.cs
│   │   │   ├── PaymentsController.cs
│   │   │   ├── RefundsController.cs
│   │   │   ├── ReportsController.cs
│   │   │   ├── WorkflowController.cs
│   │   │   ├── NotificationsController.cs
│   │   │   ├── IntegrationsController.cs
│   │   │   ├── SearchController.cs
│   │   │   ├── FeatureFlagsController.cs
│   │   │   ├── AuditController.cs
│   │   │   ├── HealthController.cs
│   │   │   ├── [Workbench controllers]         # BillingWorkbenchController, UnderwritingWorkbenchController, etc.
│   │   │   ├── Generated/                      # ~120 auto-generated CRUD controllers (Scale)
│   │   │   ├── Scale/                          # ~30 specialty line controllers
│   │   │   └── Extra/                          # Additional specialty controllers
│   │   └── Filters/
│   │       ├── JwtAuthenticationAttribute.cs   # JWT Bearer token validation filter
│   │       └── GlobalExceptionFilter.cs        # Maps exceptions to HTTP status codes
│   │
│   ├── Business/                        # Apex.Business — domain logic + DTOs
│   │   ├── Services/
│   │   │   ├── PolicyService.cs
│   │   │   ├── CustomerService.cs
│   │   │   ├── ClaimService.cs
│   │   │   ├── BrokerService.cs
│   │   │   ├── AuthService.cs
│   │   │   ├── SubmissionService.cs
│   │   │   ├── PremiumCalculator.cs     # Base premium calculation
│   │   │   ├── PricingEngine.cs         # Extended rating logic
│   │   │   ├── RatingHelper.cs
│   │   │   ├── LegacyClaimHelper.cs     # Legacy claim processing (tech debt)
│   │   │   ├── OldCustomerManager.cs    # Legacy customer management (tech debt)
│   │   │   ├── Generated/               # ~120 auto-generated services (Scale)
│   │   │   └── Scale/                   # Scale service implementations
│   │   ├── DTOs/
│   │   │   ├── PolicyDto.cs
│   │   │   ├── CustomerDto.cs
│   │   │   ├── ClaimDto.cs
│   │   │   ├── BrokerDto.cs
│   │   │   ├── AuthDtos.cs
│   │   │   ├── BillingDtos.cs
│   │   │   ├── UnderwritingDtos.cs
│   │   │   └── Generated/
│   │   └── Mapping/
│   │       ├── ApexAutoMapperProfile.cs  # Master AutoMapper profile + static MapperConfig
│   │       ├── PolicyAutoMapperProfile.cs
│   │       ├── BrokerAutoMapperProfile.cs
│   │       ├── BillingAutoMapperProfile.cs
│   │       └── ClaimAutoMapperProfile.cs
│   │
│   ├── Repositories/                    # Apex.Repositories — data access
│   │   ├── IRepository.cs               # Generic repository interface
│   │   ├── Repository.cs                # Generic EF6 repository base
│   │   ├── ApexDbContext.cs             # EF6 DbContext (all DbSets, model config)
│   │   ├── CustomerRepository.cs
│   │   ├── PolicyRepository.cs
│   │   ├── ClaimRepository.cs
│   │   └── Entities/
│   │       ├── BaseEntity.cs            # Id (Guid), CreatedAt, ModifiedAt, CreatedBy, ModifiedBy, IsDeleted
│   │       ├── Policy.cs
│   │       ├── Customer.cs
│   │       ├── Claim.cs
│   │       ├── ClaimPayment.cs
│   │       ├── Broker.cs
│   │       ├── Coverage.cs
│   │       ├── Document.cs
│   │       ├── FeatureFlag.cs
│   │       ├── Invoice.cs
│   │       ├── Notification.cs
│   │       ├── Payment.cs
│   │       ├── Permission.cs
│   │       ├── PolicyVersion.cs
│   │       ├── Premium.cs
│   │       ├── Product.cs
│   │       ├── ReferenceData.cs
│   │       ├── Risk.cs
│   │       ├── Role.cs
│   │       ├── User.cs
│   │       ├── WorkflowTask.cs
│   │       ├── AuditLog.cs
│   │       └── Scale/                   # ~120 Scale/generated entity classes
│   │
│   ├── Common/                          # Apex.Common — shared types (no layer dependencies)
│   │   ├── Results/
│   │   │   ├── Result.cs                # Non-generic: Success, Message, Errors
│   │   │   └── ResultOfT.cs             # Generic Result<T> with Data property
│   │   ├── Exceptions/
│   │   │   ├── ApexException.cs
│   │   │   ├── NotFoundException.cs
│   │   │   └── ValidationException.cs
│   │   ├── Enums/
│   │   │   ├── PolicyStatus.cs          # Draft, Quoted, Bound, Active, Cancelled, Expired
│   │   │   ├── ClaimStatus.cs
│   │   │   ├── InvoiceStatus.cs
│   │   │   ├── PaymentStatus.cs
│   │   │   ├── UserRole.cs
│   │   │   ├── NotificationType.cs
│   │   │   └── WorkflowStatus.cs
│   │   ├── Constants/
│   │   │   └── AppConstants.cs          # JwtIssuer, JwtAudience, JwtExpiryMinutes, SystemUserId
│   │   ├── Helpers/
│   │   │   └── DateHelper.cs
│   │   ├── Extensions/
│   │   │   ├── DateTimeExtensions.cs
│   │   │   ├── StringExtensions.cs
│   │   │   └── IEnumerableExtensions.cs
│   │   └── DTOs/
│   │       ├── BaseDto.cs
│   │       └── PagedResultDto.cs
│   │
│   ├── Infrastructure/                  # Apex.Infrastructure — cross-cutting technical services
│   │   ├── Auth/
│   │   │   ├── IJwtTokenService.cs / JwtTokenService.cs
│   │   │   └── IdentityConfig.cs        # OWIN identity config (partially redundant with JWT filter)
│   │   ├── DI/
│   │   │   └── UnityConfig.cs           # Duplicate of API/App_Start/UnityConfig.cs (tech debt)
│   │   ├── Caching/
│   │   │   ├── ICacheService.cs
│   │   │   ├── MemoryCacheService.cs    # Default (in-process)
│   │   │   └── RedisCacheService.cs     # Available but not wired as default
│   │   ├── Logging/
│   │   │   ├── NLogConfig.cs
│   │   │   └── SerilogConfig.cs         # Parallel to NLog — tech debt APEX-882
│   │   ├── Jobs/
│   │   │   ├── EmailDispatchJob.cs
│   │   │   ├── OcrProcessingJob.cs
│   │   │   ├── ReportGenerationJob.cs
│   │   │   └── SlaEscalationJob.cs
│   │   └── Hangfire/
│   │       └── HangfireBootstrap.cs
│   │
│   ├── Reporting/                       # Separate reporting microservice
│   │   ├── Apex.Reporting.Core/         # Shared: RabbitTopology, ReportStore, AcipReportBuilder
│   │   ├── Apex.Reporting.Api/          # HttpListener host + static SPA; publishes to RabbitMQ
│   │   │   └── www/                     # Static reporting SPA files
│   │   └── Apex.Reporting.Worker/       # RabbitMQ consumer; builds reports; POSTs to API
│   │
│   └── Web/                             # Frontend (standalone Node.js project, no .csproj)
│       ├── app/                         # AngularJS 1.x SPA (primary)
│       │   ├── modules/                 # Feature modules
│       │   │   ├── policies/
│       │   │   │   ├── controllers/     # details.controller.js, list.controller.js, etc.
│       │   │   │   ├── services/        # policies.service.js, endorsements.service.js, etc.
│       │   │   │   └── views/           # HTML templates
│       │   │   ├── claims/              # Same pattern
│       │   │   ├── customers/           # Same pattern
│       │   │   ├── billing/
│       │   │   ├── underwriting/
│       │   │   ├── workflow/
│       │   │   └── documents/
│       │   ├── controllers/             # Legacy flat controllers (non-modular)
│       │   ├── services/
│       │   │   ├── api.service.js       # Central HTTP service wrapper
│       │   │   ├── auth.service.js      # Login, MFA, token refresh, role/permission checks
│       │   │   ├── session.service.js   # Token/user session persistence
│       │   │   └── legacy-aliases.service.js
│       │   ├── directives/
│       │   ├── filters/
│       │   ├── providers/
│       │   ├── factories/
│       │   ├── shared/
│       │   ├── workbench/
│       │   ├── hybrid/                  # AngularJS ↔ Angular 8 upgrade bridge
│       │   └── legacy/
│       ├── ng8/                         # Angular 8 tranche (migration in progress)
│       │   └── src/app/
│       ├── test/                        # Jasmine unit tests
│       ├── e2e/                         # Playwright E2E tests
│       │   ├── helpers/
│       │   │   └── forms.ts
│       │   └── specs/features/
│       │       ├── create-claim.functionality.spec.ts
│       │       ├── create-customer.functionality.spec.ts
│       │       ├── create-policy.functionality.spec.ts
│       │       ├── create-task-quote-payment.functionality.spec.ts
│       │       ├── create-underwriting.functionality.spec.ts
│       │       └── create-users.functionality.spec.ts
│       ├── i18n/
│       ├── views/
│       ├── styles/
│       └── bower_components/
│
├── tests/
│   ├── Apex.Api.Tests/
│   │   ├── CoreControllersTests.cs
│   │   ├── HealthControllerTests.cs
│   │   ├── WorkbenchViewsControllerTests.cs
│   │   └── GeneratedControllersCoverageTests.cs
│   └── Apex.Business.Tests/
│       ├── CoreServiceTests.cs
│       ├── PremiumCalculatorTests.cs
│       ├── PricingEngineTests.cs
│       ├── LegacyHelpersTests.cs
│       └── Fakes/
│
└── database/
    ├── schema/                          # DDL scripts (numbered ordering)
    │   ├── 00_create_database.sql
    │   ├── 01_schemas.sql
    │   ├── 10_auth.sql ... 140_reporting_platform.sql
    │   ├── scale/
    │   └── generated/
    ├── procedures/                      # usp_policy.sql, usp_claim.sql, usp_customer.sql, etc.
    ├── views/
    ├── functions/
    ├── indexes/
    ├── triggers/
    └── seed/
```

## Key File Locations

| Concern | File Path |
|---|---|
| DI registration | `src/API/App_Start/UnityConfig.cs` |
| API routing + middleware | `src/API/App_Start/WebApiConfig.cs` |
| JWT auth filter | `src/API/Filters/JwtAuthenticationAttribute.cs` |
| Global error handler | `src/API/Filters/GlobalExceptionFilter.cs` |
| Base controller | `src/API/Controllers/BaseApiController.cs` |
| Generic repo interface | `src/Repositories/IRepository.cs` |
| Generic repo base | `src/Repositories/Repository.cs` |
| EF DbContext | `src/Repositories/ApexDbContext.cs` |
| Domain entities | `src/Repositories/Entities/*.cs` |
| Result pattern | `src/Common/Results/Result.cs`, `ResultOfT.cs` |
| Enums | `src/Common/Enums/*.cs` |
| App constants | `src/Common/Constants/AppConstants.cs` |
| JWT service | `src/Infrastructure/Auth/JwtTokenService.cs` |
| Cache abstraction | `src/Infrastructure/Caching/ICacheService.cs` |
| AutoMapper profiles | `src/Business/Mapping/*.cs` |
| Background jobs | `src/Infrastructure/Jobs/*.cs` |
| DB schema DDL | `database/schema/` (numbered scripts) |
| Stored procedures | `database/procedures/usp_*.sql` |
| AngularJS HTTP service | `src/Web/app/services/api.service.js` |
| AngularJS auth service | `src/Web/app/services/auth.service.js` |
| E2E test specs | `src/Web/e2e/specs/features/*.spec.ts` |
| E2E test helpers | `src/Web/e2e/helpers/forms.ts` |

## Naming Conventions

### Backend (C#)

| Element | Convention | Example |
|---|---|---|
| Projects | `Apex.<Layer>` | `Apex.Api`, `Apex.Business`, `Apex.Repositories` |
| Namespaces | Match project/folder | `Apex.Api.Controllers`, `Apex.Business.Services` |
| Service interface | `I<Domain>Service` | `IPolicyService` |
| Service class | `<Domain>Service` | `PolicyService` |
| Repository interface | `I<Domain>Repository` | `IPolicyRepository` |
| Repository class | `<Domain>Repository` | `PolicyRepository` |
| DTOs | `<Domain>Dto` or `<Domain>Dtos` | `PolicyDto`, `BillingDtos` |
| Entities | Plain noun | `Policy`, `Customer`, `Claim` |
| Controllers | `<Domain>Controller` | `PoliciesController` |
| Base entity | Inherits `BaseEntity` | Provides Id (Guid), audit fields, IsDeleted |

### Frontend (JavaScript)

| Element | Convention | Example |
|---|---|---|
| Module files | `<domain>.module.js` | `policies.module.js` |
| Controllers | `<view>.controller.js` | `details.controller.js`, `list.controller.js` |
| Services | `<domain>.service.js` | `policies.service.js` |
| Angular registration | PascalCase | `'ApiService'`, `'AuthService'`, `'policiesService'` |
| Legacy flat controllers | `<feature><View>.controller.js` | `policyDetail.controller.js` |

## Module/Feature Organization

- **Backend**: organized by technical layer (API → Business → Repositories) rather than by feature domain. Scale and generated code isolated in `Scale/` and `Generated/` subfolders within each layer
- **Frontend**: dual organization — new code in `app/modules/<domain>/controllers|services|views/` (feature-module pattern); legacy code in flat `app/controllers/` and `app/services/`. A `hybrid/` folder bridges AngularJS-to-Angular 8 migration
- **Database**: schema DDL organized by numbered prefix (execution order) + domain; procedures organized by domain file (`usp_policy.sql`, `usp_claim.sql`, etc.)
