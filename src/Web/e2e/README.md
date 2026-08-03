# ACIP Playwright E2E

End-to-end coverage for every leaf ui-router screen, Angular feature flows, and downgraded hosts.

## Prerequisites

1. **SPA** on `http://localhost:9000`
2. **API** on `http://localhost:8080` (default mode uses the live API: login + MFA)
3. Demo admin: `mary.johnson1@apexinsurance.local` / `$2a$10$PLACEHOLDER_HASH_REPLACE_IN_PRODUCTION` / MFA any 6 digits

Offline/SQL-down fallback: `ACIP_E2E_MOCK_API=1 npm run test:e2e`

## Run

```bash
cd src/Web
ACIP_E2E_CHANNEL=chrome ACIP_SKIP_WEBSERVER=1 npm run test:e2e

# Feature flows only (Angular modules + core ops)
npm run test:e2e:features

# Create / validation functionality (customer, claim, policy, UW, users, task/quote)
npm run test:e2e:functionality

# Screens catalog / auth / hybrid hosts
npm run test:e2e:screens
npm run test:e2e:auth
npm run test:e2e:hybrid
```

## Screenshots

By default Playwright captures a **full-page screenshot for every test** (pass and fail).

| Location | Contents |
|----------|----------|
| `test-results/` | Per-test PNGs (`test-finished-1.png` on pass, `test-failed-1.png` on fail) |
| `playwright-report/` | HTML report with embedded screenshots — `npm run test:e2e:report` |

```bash
# default: screenshot on pass + fail
npm run test:e2e:features

# failures only
ACIP_E2E_SCREENSHOT=only-on-failure npm run test:e2e

# disable
ACIP_E2E_SCREENSHOT=off npm run test:e2e
```

## Specs

| Path | Coverage |
|------|----------|
| `e2e/specs/features/*.features.spec.ts` | Feature behaviors (search/filter/forms/nav) |
| `e2e/specs/features/create-*.functionality.spec.ts` | Create + validation (customer, claim, policy, UW, users, task/quote/payment) |
| `e2e/specs/all-screens.spec.ts` | Every leaf route mounts |
| `e2e/specs/auth.spec.ts` | Public auth screens |
| `e2e/specs/hybrid-components.spec.ts` | Downgraded / shim hosts |
| `e2e/specs/angularjs-screens.spec.ts` | AngularJS-only modules |
| `e2e/specs/list-to-detail.spec.ts` | List → detail when seeded rows exist |

## Env

| Variable | Meaning |
|----------|---------|
| `ACIP_E2E_CHANNEL=chrome` | Use system Chrome |
| `ACIP_SKIP_WEBSERVER=1` | Reuse existing SPA on :9000 |
| `ACIP_E2E_MOCK_API=1` | Mock `/api/**` instead of live backend |
| `ACIP_E2E_SCREENSHOT` | `on` (default), `only-on-failure`, or `off` |
| `ACIP_API_HOST` | Default `http://localhost:8080` |
