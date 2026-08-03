# External Integrations
_Last updated: 2026-07-31_

## Databases

### Primary Database: SQL Server / Azure SQL

| Property | Value |
|---|---|
| Type | Microsoft SQL Server (Azure SQL in production; SQL Server LocalDB for local development) |
| Azure host | acip-sql-server.database.windows.net |
| Database name | ApexInsurance |
| Connection name | `ApexDb` (referenced via `ConfigurationManager.ConnectionStrings["ApexDb"]`) |
| Connection string location | `config/connectionStrings.config.template`; referenced in `Web.config` |
| ORM | Entity Framework 6.4.4 (DbContext: `ApexDbContext` in `src/Repositories/`) |
| Schema management | SQL scripts in `/database/schema/`, `/database/procedures/`, `/database/views/`, `/database/functions/`, `/database/triggers/`, `/database/indexes/`; applied via `scripts/Apply-Database.ps1` |
| Seed data | `/database/seed/` — loaded via `scripts/Seed-Database.ps1` |

Key tables: Policies, Claims, ClaimPayments, Customers, Brokers, Documents, OcrJobs, DocumentMetadata, Invoices, Payments, Notifications, WorkflowTasks, Users, Roles, Permissions, Products, Coverages, Risks, Premiums, PolicyVersions, AuditLog, FeatureFlags, ReferenceData.

### Caching: Redis

| Property | Value |
|---|---|
| Client library | StackExchange.Redis 2.6.122 |
| Default connection | localhost:6379 |
| Cache TTL | 30 minutes default; 15 minutes for feature flags |
| Implementation | `RedisCacheService` (`src/Infrastructure/Caching/RedisCacheService.cs`); falls back to `MemoryCacheService` |
| Key prefix | `AppConstants.CacheKeyPrefix` applied to all cache keys |

## Authentication & Authorization

### JWT Bearer Authentication

| Property | Value |
|---|---|
| Approach | Custom JWT tokens; self-issued (no external identity provider) |
| Library | System.IdentityModel.Tokens.Jwt 6.35.0 + Microsoft.IdentityModel.Tokens 6.35.0 |
| OWIN middleware | Microsoft.Owin.Security.Jwt 4.2.2 |
| Algorithm | HMAC-SHA256 (symmetric key) |
| Token generation | `JwtTokenService` (`src/Infrastructure/Auth/JwtTokenService.cs`) |
| Token lifetime | 480 minutes default (`Apex.Jwt.ExpiryMinutes`) |
| Signing key | `Apex.Jwt.Secret` (appSettings); hardcoded fallback in code (FIXME APEX-4412 — should use Azure Key Vault) |
| Claims | UserId (NameIdentifier), UserName (Name), Roles (ClaimTypes.Role), apex_platform = "commercial_v1" |
| Filter | `JwtAuthenticationAttribute` (`src/API/Filters/JwtAuthenticationAttribute.cs`) applied globally |

### ASP.NET Identity

| Property | Value |
|---|---|
| Library | Microsoft.AspNet.Identity.Core 2.2.4 + Microsoft.AspNet.Identity.Owin 2.2.4 |
| Usage | User account management, password hashing (`IdentityConfig` in `src/Infrastructure/Auth/`) |
| Role-based access | `RolesController`; custom `UserRole` enum in `Apex.Common` |

## External APIs & Services

### OCR Vendor

| Property | Value |
|---|---|
| Endpoint | `Apex.Ocr.VendorEndpoint` (appSettings) |
| Authentication | API key via `Apex.Ocr.ApiKey` |
| Purpose | Document text extraction (policies, claims documents) |
| Implementation | `OcrProcessingJob` (`src/Infrastructure/Jobs/OcrProcessingJob.cs`) |
| Local mode | Simulator enabled via `Apex.Ocr.SimulatorEnabled` flag |

### SMTP / Email

| Property | Value |
|---|---|
| Host | `Apex.Smtp.Host` (appSettings) |
| Port | `Apex.Smtp.Port` (appSettings) |
| Purpose | User notifications (`NotificationsController`, `Notification` entity) |

### Integration Partners (runtime health-checked)

The `IntegrationsController` (`src/API/Controllers/IntegrationsController.cs`) exposes `/api/integrations/health` monitoring:

| Integration | Purpose | Status |
|---|---|---|
| Rating Engine | Commercial insurance premium rating | External service |
| Claims TPA Feed | Third-party claims administrator data feed | Currently "Degraded" (stub) |
| Document OCR | OCR processing vendor | See OCR section above |
| Payment Gateway | Payment processing service | Referenced in health check |
| Broker Portal Sync | Broker-facing portal data synchronization | Currently "Down" (stub) |

### Webhook System

Outbound webhooks supported via `IWebhooksService`; managed through `/api/integrations/webhooks`.

## Infrastructure

### Cloud Provider: Microsoft Azure

| Component | Azure Service | Notes |
|---|---|---|
| API hosting | Azure App Service | Deployed via `scripts/Deploy-Api-AzureZip.ps1`; app name: acip-api |
| Database | Azure SQL Database | Server: acip-sql-server.database.windows.net |
| Deployment | Azure CLI (`az webapp deploy`) with zip deployment | Build artifact: `artifacts/acip-api.zip` |
| Secrets management | Azure Key Vault (intended) | JWT signing key currently hardcoded (FIXME APEX-4412) |

### Local Development

| Component | Tool |
|---|---|
| API server | IIS Express (port 56123) |
| Database | SQL Server LocalDB (MSSQLLocalDB instance, ApexInsurance database) |
| OCR | Simulator (`Apex.Ocr.SimulatorEnabled` flag) |
| Reporting API | Self-hosted HTTP listener (port 56124) |

### File Storage

| Property | Value |
|---|---|
| Reports output | UNC file share configured via `Apex.Reports.OutputShare` |
| Document storage | Local filesystem (`ReportStore` in `src/Reporting/Apex.Reporting.Core/ReportStore.cs`) |
| Max upload | 50 MB (`Apex.FileUpload.MaxBytes`) |

## Messaging & Events

### RabbitMQ (Report Generation)

| Property | Value |
|---|---|
| Client library | RabbitMQ.Client 5.2.0 |
| Default host | `Apex.Reporting.RabbitMq.Host` (default: localhost) |
| Default port | 5672 (AMQP) |
| Exchange | acip.reports (topic exchange, durable) |
| Queue | q.reports.generate (durable) |
| Routing key | reports.generate |
| Publisher | `Apex.Reporting.Api` publishes via `RabbitTopology.PublishGenerate()` |
| Consumer | `Apex.Reporting.Worker` (standalone .exe) consumes and processes with `AcipReportBuilder` |
| Pattern | Command-based messaging; persistent messages (DeliveryMode=2); AutomaticRecoveryEnabled=true |

### Background Jobs (Hangfire)

| Property | Value |
|---|---|
| Library | Hangfire.Core 1.7.37 |
| Storage | Not persisted (TODO — SQL Server storage intended but not yet wired) |
| Fallback | ThreadPool for local IIS Express where Hangfire storage is unavailable |
| Jobs | `OcrProcessingJob` (document OCR); `SampleHeartbeat` (validation) |
| Dashboard | Enabled via `Apex.Hangfire.DashboardEnabled` |
