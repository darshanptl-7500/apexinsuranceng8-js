# Coding Conventions
_Last updated: 2026-07-31_

## C# Code Style

- **Access modifiers**: All fields are `private readonly`, named with underscore prefix: `private readonly IPolicyService _policyService;`
- **Interfaces**: Defined in the same `.cs` file as the implementing class (e.g., `IPolicyService` lives at top of `PolicyService.cs`)
- **Async**: No `async`/`await` anywhere — the entire backend pipeline is synchronous (EF6 `.ToList()`, not `ToListAsync()`; `SaveChanges()` not `SaveChangesAsync()`)
- **Nullable**: No nullable reference type annotations — `.NET Framework 4.7.2` target; `#nullable enable` absent
- **var**: Explicit types preferred; `var` used sparingly for non-obvious cases
- **sealed**: Not used in production code; only in handwritten test stubs

## Result Pattern

Non-generic `Result` and generic `Result<T>` in `src/Common/Results/`:

```csharp
// Result.cs — base result
public static Result Ok(string message = null)
public static Result Fail(string error)
public static Result Fail(IList<string> errors)
// Properties: bool Success, string Message, IList<string> Errors

// ResultOfT.cs — generic result
public class Result<T> : Result
public T Data { get; private set; }
public T Value { get { return Data; } }  // Legacy alias — prefer Data
public static Result<T> Ok(T data, string message = null)
public new static Result<T> Fail(string error)
```

Usage in services — always one of three forms:
```csharp
if (entity == null) return Result<PolicyDto>.Fail("Policy not found.");
return Result<PolicyDto>.Ok(Mapper.Map<PolicyDto>(entity));
return Result<IList<PolicyDto>>.Ok(dtos);
```

Services never throw — they return `Result.Fail(...)` for expected failures. Exceptions are reserved for truly unexpected cases and handled by `GlobalExceptionFilter`.

## Error Handling

`GlobalExceptionFilter` (`src/API/Filters/GlobalExceptionFilter.cs`) — registered `ExceptionFilterAttribute`:

| Exception | HTTP Status |
|---|---|
| `NotFoundException` | 404 |
| `ValidationException` | 400 |
| All others | 500 (generic message) |

NLog used for logging in the filter: `Logger.Error(context.Exception, "Unhandled API exception")`.

## Naming Conventions

### Backend (C#)

| Element | Convention | Example |
|---|---|---|
| Private fields | `_camelCase` | `_policyService`, `_repository` |
| Service interface+impl | `I<Domain>Service` / `<Domain>Service` | `IPolicyService` / `PolicyService` |
| Repository interface+impl | `I<Domain>Repository` / `<Domain>Repository` | `IPolicyRepository` / `PolicyRepository` |
| DTOs (read) | `<Domain>Dto` | `PolicyDto`, `CustomerDto` |
| DTOs (write/request) | `<Domain>RequestDto` | `RenewalRequestDto`, `FnolRequestDto` |
| JSON wire format | camelCase | Configured via `CamelCasePropertyNamesContractResolver` in `WebApiConfig.cs` |

### Frontend (JavaScript)

| Element | Convention | Example |
|---|---|---|
| AngularJS controllers | PascalCase + "Controller" | `CustomerDetailController` |
| AngularJS services | PascalCase + "Service" | `ApiService`, `SessionService` |
| Module files | `<domain>.module.js` | `policies.module.js` |
| Controller files | `<view>.controller.js` | `details.controller.js` |
| Service files | `<domain>.service.js` | `policies.service.js` |
| Controller body | `var vm = this;` convention throughout | — |
| DI annotation | Array-style everywhere | `['$state', 'ApiService', function($state, ApiService) {` |

`.jshintrc` (`src/Web/.jshintrc`): `esversion: 5`, `undef: true`, `unused: false`, `browser: true`. Globals: `angular`, `moment`, `_`, `Chart`, `ACIP_GLOBAL`, `ACIP_DOM`. Lodash and Moment are globals, not Angular DI dependencies.

## Dependency Injection

Unity IoC wired in `src/API/App_Start/UnityConfig.cs`:
```csharp
_container = new UnityContainer();
_container.RegisterFactory<ApexDbContext>(_ => new ApexDbContext());
_container.RegisterType<IPolicyRepository, PolicyRepository>();
_container.RegisterType<IPolicyService, PolicyService>();
GlobalConfiguration.Configuration.DependencyResolver = new UnityDependencyResolver(_container);
```

- `RegisterType` without lifetime manager = **transient** (new instance per resolve)
- `ApexDbContext` uses a factory (one new context per resolution)
- **Constructor injection** universally — no property injection or service locator in production code
- Deviation: `PolicyService` constructs `PremiumCalculator` directly (`new PremiumCalculator()`), bypassing DI

## Entity Patterns

`BaseEntity` (`src/Repositories/Entities/BaseEntity.cs`):
```csharp
public abstract class BaseEntity {
    public Guid Id { get; set; }           // All PKs are Guid
    public DateTime CreatedAt { get; set; }
    public DateTime? ModifiedAt { get; set; }
    public string CreatedBy { get; set; }
    public string ModifiedBy { get; set; }
    public bool IsDeleted { get; set; }    // Soft delete
}
```

- All primary keys are `Guid`, never int identity
- Soft delete: `IsDeleted` flag — queries filter `!p.IsDeleted` (inconsistently applied)
- Audit trail on every entity: `CreatedAt`, `ModifiedAt`, `CreatedBy`, `ModifiedBy`
- Navigation properties marked `virtual` (EF6 lazy loading enabled)
- No Fluent API `EntityTypeConfiguration<>` classes — relies on EF conventions

## Service Patterns

Services call repository methods directly (no Unit of Work wrapper). `SaveChanges()` is called explicitly after mutations:
```csharp
_policyRepository.Update(policy);
_policyRepository.SaveChanges();
return Result<PolicyDto>.Ok(Mapper.Map<PolicyDto>(policy));
```

AutoMapper called via static `MapperConfig.GetMapper()` accessor (workaround for build agent DI issues — noted as a known anti-pattern):
```csharp
Mapper.Map<PolicyDto>(entity)
policies.Select(p => Mapper.Map<PolicyDto>(p)).ToList()
```

Some services also take `ApexDbContext` directly (bypassing the repository abstraction for certain queries).

## Controller Patterns

All controllers:
- Inherit `BaseApiController : ApiController` (ASP.NET Web API 2 — not ASP.NET Core)
- Decorated with `[RoutePrefix("api/xxx")]` and `[JwtAuthentication]` at class level
- Use attribute routing: `[HttpGet]`, `[Route("{id:guid}")]`
- Return `IHttpActionResult` via `FromResult(service.Method(...))` — never call `Ok()` or `BadRequest()` directly
- Take a single service interface via constructor (complex controllers take multiple)
- No async action methods

Response mapping in `BaseApiController.FromResult()`:
- `result.Success` → `Ok(result.Data)`
- `result.Failure` → `Content(HttpStatusCode.BadRequest, new { error = message })`
- Multiple errors joined with `"; "`
- `null` result → `InternalServerError()`

## Frontend AngularJS Patterns

`ApiService` (`src/Web/app/services/api.service.js`) is the central HTTP abstraction:
```javascript
// Broadcasts LOADING_START/LOADING_END on $rootScope
// Returns response.data on success, rejects with normalizeError on failure
service.get = function (url, config) { return request('GET', url, null, config); };
service.post = function (url, data, config) { return request('POST', url, data, config); };
```

Controllers follow the `vm = this` controller-as pattern:
```javascript
angular.module('apexApp')
  .controller('CustomerDetailController', ['$state', '$stateParams', 'ApiService', 'ACIP_API',
    function ($state, $stateParams, ApiService, ACIP_API) {
      var vm = this;
      vm.customer = null; vm.isLoading = true; vm.error = null;
```

`'use strict';` at the top of every JS file. `ACIP_API` constant provides base URL for all API calls.
