# Apex.E2E — Playwright end-to-end suite (D-20)

## Parallelism (D-20)

`PlaywrightConfig` reads runtime knobs from the environment:

| Setting  | Local (`CI` unset) | CI (`CI=true`)        |
|----------|--------------------|-----------------------|
| Workers  | max(1, CPU/2)      | `Environment.ProcessorCount` |
| Retries  | 0                  | 2                     |
| BaseUrl  | `http://localhost:5000` | `$APEX_E2E_BASE_URL` (staging slot) |

`AssemblyInfo.cs` sets `[assembly: CollectionBehavior(MaxParallelThreads = 0)]` so xUnit
uses its own cap (CPU count). Feature sharding is expressed as `[Trait("Feature", "<name>")]`
on each test class — CI can shard by these trait values.

## When it runs (D-17)

E2E runs against the **deployed staging slot** after `deploy.yml`, not against a
`WebApplicationFactory` host. Integration tests (`Apex.Api.IntegrationTests`) own the
in-process HTTP + Testcontainers SQL flow.

## Deterministic seed (D-18)

E2E uses the same versioned SQL under `tests/seed/` refreshed on staging DB before each
run — owned by the plan 01-06 deploy pipeline. Every reference row a test relies on must
land in a numbered script under `tests/seed/`.

## Installing browsers

Playwright needs its bundled browsers on disk. After building once:

```bash
pwsh src/ApexNew/tests/Apex.E2E/bin/Debug/net10.0/playwright.ps1 install
```

CI (plan 01-06) runs the same command as part of the E2E job.

## No placeholder asserts

`true.Should().BeTrue()` and `expect(true).toBe(true)` are banned by CLAUDE.md §Testing;
the plan 01-02 `NoPlaceholderAssertionsRule` fails the build if either appears anywhere
under `tests/`.
