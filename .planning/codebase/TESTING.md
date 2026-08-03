# Testing
_Last updated: 2026-07-31_

## Backend Tests — MSTest

**Framework**: Microsoft.VisualStudio.TestTools.UnitTesting 2.2.10 (`[TestClass]`, `[TestMethod]`).

**Test projects** under `tests/`:
- `Apex.Business.Tests/` — unit tests for services and business logic (no HTTP context)
- `Apex.Api.Tests/` — controller-layer tests using real controllers wired with `HttpConfiguration`

**Assertion style**: Standard MSTest assertions (`Assert.IsTrue/IsFalse`, `Assert.AreEqual`, `Assert.IsNotNull`, `StringAssert.Contains`). No fluent assertion library.

**Naming**: `MethodName_Condition` or `MethodName_ExpectedOutcome` per test method:
- `GetById_FailsWhenMissing`
- `BindPolicy_RejectsActivePolicy`
- `BindPolicy_BindsQuotedPolicy`

## Backend Mock/Fake Strategy

**No mocking framework** — all fakes and stubs are handwritten.

### Business Tests: FakeRepository Pattern

Custom in-memory `FakeRepository<T>` (`tests/Apex.Business.Tests/Fakes/FakeRepositories.cs`):
```csharp
// Abstract base holds List<T>, implements IRepository<T>
// Seed(params T[] entities) populates test data
// SaveChangesCount tracked for assertion
var repo = new FakePolicyRepository();
repo.Seed(new Policy { Id = id, PolicyNumber = "POL-2", Status = PolicyStatus.Quoted, ... });
var svc = new PolicyService(repo, null);  // null for DbContext — fragile if code path hits _context
var result = svc.BindPolicy(id);
Assert.IsTrue(result.Success);
Assert.AreEqual(1, repo.SaveChangesCount);
```

Concrete fakes: `FakeCustomerRepository`, `FakePolicyRepository`, `FakeClaimRepository`.

**Known fragility**: `null` is passed for `ApexDbContext` in many tests. Works only if the tested path doesn't touch `_context` directly.

### API/Controller Tests: Sealed Stub Pattern

Inner `sealed class StubXxxService : IXxxService` per test class. Default behavior returns `Fail("n/a")`:
```csharp
private sealed class StubPolicyService : IPolicyService {
    public Result<PolicyDto> BindResult { get; set; }
    public Result<PolicyDto> BindPolicy(Guid policyId) => BindResult;
    public Result<PolicyDto> GetById(Guid id) => Result<PolicyDto>.Fail("n/a");
    // All other interface methods return Fail("n/a") by default
}
```

### API Test Infrastructure

`ApiTestHelpers` (`tests/Apex.Api.Tests/ApiTestHelpers.cs`) wires real `ApiController` instances without a running web server:
```csharp
public static T WireController<T>(T controller) where T : ApiController {
    var config = new HttpConfiguration();
    var request = new HttpRequestMessage();
    request.SetConfiguration(config);
    controller.Configuration = config;
    controller.Request = request;
    return controller;
}
public static HttpResponseMessage Execute(IHttpActionResult result) {
    return result.ExecuteAsync(CancellationToken.None).Result;
}
// Also: ReadJson, AssertBadRequestMessage, AssertSuccessResponse
```

Tests call controller action methods synchronously, then inspect `HttpResponseMessage.StatusCode` and parse JSON body with `JObject`.

## Frontend Unit Tests — Karma/Jasmine

**Framework**: Karma 6.4.2 + Jasmine 5.1.1, `ChromeHeadless` browser, single-run mode.

**Config**: `src/Web/karma.conf.js`. Loads all production AngularJS source, then `test/spec/**/*.spec.js`.

**Spec pattern** (e.g., `test/spec/filters/policyStatus.spec.js`):
```javascript
describe('policyStatus filter', function () {
  var policyStatus;
  beforeEach(module('apexApp'));
  beforeEach(inject(function ($filter) { policyStatus = $filter('policyStatus'); }));
  it('returns label for PENDING', function () { expect(policyStatus('PENDING')).toBe('Pending'); });
});
```

**HTTP mocking**: `$httpBackend` from `angular-mocks`. `test-helpers.js` auto-stubs all HTTP via a `$provide.decorator` in a global `beforeEach`. Individual specs can then override with `$httpBackend.whenGET(...)` / `$httpBackend.expectGET(...)`.

**Known gap**: Directive specs under `test/spec/directives/` are scaffolded placeholders — they assert `expect(true).toBe(true)` with no real behavioral coverage. Genuine tests exist only for filters and some scale-module utilities.

## E2E Tests — Playwright

**Framework**: Playwright 1.49.1, Chromium/Desktop Chrome only.

**Config**: `src/Web/playwright.config.ts`
- `baseURL`: `http://localhost:9000` (or `ACIP_BASE_URL` env var)
- API expected at `http://localhost:8080` (or `ACIP_API_HOST`)
- `workers: 1`, `fullyParallel: false` — tests run **serially**
- Default timeout 60s; expect timeout 15s; action timeout 10s
- `screenshot: 'on'` (every test; override via `ACIP_E2E_SCREENSHOT`)
- `retries: 0`, `forbidOnly: !!process.env.CI`

### Auth Fixture

`e2e/helpers/auth.fixture.ts` — worker-scoped `workerPage`: one browser page per worker, authenticated once and reused across all tests in that worker. `authenticatedPage` fixture aliases the worker page.

**Two auth modes**:
1. **Live API** (default): `fetchLiveAdminSession` posts to `/api/auth/login` and `/api/auth/mfa/verify`, seeds JWT into `localStorage` and cookies via `addInitScript` + `addCookies`
2. **Mock mode** (`ACIP_E2E_MOCK_API=1`): `installApiMocks` intercepts all `/api/**` with `page.route(...)`, returning empty collections for GETs and `{ success: true }` for mutations

### Helper Structure (no Page Object classes)

Helpers are plain functions in `src/Web/e2e/helpers/`:

| File | Key Functions |
|---|---|
| `navigation.ts` | `gotoHash(page, path)`, `waitForPageIdle(page)`, `expectScreenLoaded(page, marker, titleHint)`, `loginAsAdmin(page)` |
| `forms.ts` | `fieldByLabel(page, label)`, `fillLabeled(page, label, value)`, `pickTypeaheadFirst(page, placeholder, query)`, `clickCreateSubmit(page)`, `expectValidationFeedback(page)`, `expectCreateSucceeded(page, successText)` |
| `assert.ts` | Assertion helpers |
| `api-mock.ts` | API route interceptors |

Defensive pattern: `catch(() => false)` on `isVisible()` calls to avoid exceptions from detached elements.

### Spec Organization

```
src/Web/e2e/specs/
├── all-screens.spec.ts              # Breadth test — navigates all screens
├── angularjs-screens.spec.ts        # AngularJS-specific screen coverage
└── features/
    ├── create-claim.functionality.spec.ts
    ├── create-customer.functionality.spec.ts
    ├── create-policy.functionality.spec.ts
    ├── create-task-quote-payment.functionality.spec.ts
    ├── create-underwriting.functionality.spec.ts
    └── create-users.functionality.spec.ts
```

Tests use `test.skip(condition, reason)` for soft-skips when live data is unavailable (e.g., `test.skip(!customerOk, 'No customers available from API typeahead')`).

## Coverage Gaps

| Gap | Severity | Notes |
|---|---|---|
| No CI configuration | High | No `azure-pipelines.yml`, `Jenkinsfile`, or `.github/workflows/` — tests run manually only |
| Directive unit tests are stubs | Medium | `test/spec/directives/*.spec.js` all assert `expect(true).toBe(true)` — no real coverage |
| `null` DbContext in business tests | Medium | `new PolicyService(repo, null)` — fragile; tests break if code path touches `_context` |
| No AutoMapper initialization in tests | Medium | `MapperConfig.GetMapper()` not configured in test projects — mapping paths untested |
| E2E tests depend on live seeded data | Medium | Many create-flow tests `test.skip()` without seeded data; mock mode returns empty collections |
| Business rule duplication untested | Low | `PolicyRepository` and `PolicyService` both filter by `Active/Bound` — no combined E2E test |
| Legacy `findPolicy` vs `GetByPolicyNumber` | Low | Two methods, inconsistent callers — no test coverage for the divergence |
