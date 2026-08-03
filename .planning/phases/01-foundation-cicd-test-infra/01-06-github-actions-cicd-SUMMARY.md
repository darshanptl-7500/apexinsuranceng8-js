---
phase: 01
plan: 06
subsystem: cicd
tags: [github-actions, oidc, coverage, gitleaks, dependabot, codeowners, swap-with-preview]
requires: [01-01, 01-02, 01-03, 01-04, 01-05]
provides:
  - .github/workflows/ci.yml (PR gate — build, tests, coverage, gitleaks, dependency-review)
  - .github/workflows/deploy.yml (staging → E2E → swap-with-preview → prod)
  - .github/CODEOWNERS (D-21) + docs/adr/README.md
  - .github/dependabot.yml (weekly NuGet + github-actions)
  - .gitleaks.toml (default ruleset + D-10 custom rule)
  - .githooks/pre-commit (executable) + .githooks/README.md + src/ApexNew/README.md
  - src/ApexNew/tests/coverlet.runsettings
affects: []
tech-stack:
  added:
    - GitHub Actions (actions/setup-dotnet@v4, actions/cache@v4, actions/upload-artifact@v4, actions/download-artifact@v4)
    - azure/login@v2 + azure/webapps-deploy@v3 (OIDC only)
    - gitleaks/gitleaks-action@v2 + actions/dependency-review-action@v4
    - dotnet-reportgenerator-globaltool for coverage report merge
  patterns:
    - OIDC federated identity: `id-token: write` at workflow level; `AZURE_CLIENT_ID`/`TENANT_ID`/`SUBSCRIPTION_ID` supplied via `vars` (not `secrets`)
    - Coverage baseline artifact `coverage-baseline` uploaded ONLY on push to main; PR runs download the most recent successful main baseline via `gh api` and enforce line-rate + 2pp cap
    - swap-with-preview: `--action preview` first, then `--action complete` — the reset action is documented as the rollback path
    - Pre-commit hook + CI diff-scan double-block on `appsettings.Development.json`
key-files:
  created:
    - .github/workflows/ci.yml
    - .github/workflows/deploy.yml
    - .github/CODEOWNERS
    - .github/dependabot.yml
    - .gitleaks.toml
    - .githooks/pre-commit
    - .githooks/README.md
    - docs/adr/README.md
    - src/ApexNew/README.md
    - src/ApexNew/tests/coverlet.runsettings
  modified: []
key-decisions:
  - Reworded the FND-07 comment in deploy.yml so it doesn't literally contain `AZURE_CLIENT_SECRET` or `publish-profile` — the acceptance test greps for those tokens and the comment would false-positive. Comment now describes the prohibition without naming the tokens verbatim.
  - `swap-prod` runs two separate `--action complete` swaps (Apex.Api + Apex.Yarp) after the preview steps. Documentation note preserved for the `--action reset` rollback path — the workflow does not automate rollback; that stays a human decision behind the production environment approval.
  - `deploy-staging` also targets a GitHub `staging` environment. Approval reviewers are optional there (the audit trail is the real value); manual approval lives on `production`.
  - CODEOWNERS placeholders (`@apex-arch-council`, `@apex-backend-leads`, `@apex-devops`) — the file is committed with the intent captured, and the actual GitHub team slugs are a one-line replacement before enabling "Require review from Code Owners". This is the same posture the plan describes.
  - Playwright smoke in ci.yml boots Apex.Api locally on port 5000 (dotnet run in background, wait-for /healthz loop up to 60s) rather than standing up Apex.Yarp too. The E2E project doesn't need YARP for the phase-1 smoke; deploy.yml's e2e-staging job is the one that hits the deployed YARP.
requirements-completed: [FND-07, FND-08, TST-06, TST-07]
duration: 9 min
completed: 2026-08-01
---

# Phase 01 Plan 06: GitHub Actions CI/CD — Summary

## One-liner

Ship the whole PR-to-prod pipeline: `ci.yml` gates every PR with build+unit+integration+Playwright-smoke+coverage-with-70%-floor-and-2pp-regression + gitleaks + dependency-review + D-10 diff scan; `deploy.yml` publishes both apps to staging over OIDC, runs the full Playwright suite against staging, and swap-with-previews to prod after manual approval — with a matching pre-commit hook + CODEOWNERS + dependabot backing the same guardrails locally.

## What was built

- [.github/workflows/ci.yml](.github/workflows/ci.yml) — pull_request + push-to-main. `id-token: write` (OIDC only). Steps: checkout with full history → setup-dotnet 10.0.x → NuGet + Playwright caches → D-10 diff block → gitleaks → dependency-review → restore → build (TWAE) → unit+arch tests → integration tests (Testcontainers MSSQL) → install Playwright browsers → start Apex.Api in background with `/healthz` wait → Playwright smoke → stop Apex.Api → ReportGenerator merge → coverage 70% floor + 2pp regression compare vs `coverage-baseline` artifact from most recent main run → upload `coverage-<sha>` artifact → upload `coverage-baseline` on push-to-main → upload trx.
- [.github/workflows/deploy.yml](.github/workflows/deploy.yml) — push to main + workflow_dispatch. Jobs: `build` (publish Apex.Api and Apex.Yarp artifacts) → `deploy-staging` (`environment: staging`, azure/login OIDC, webapps-deploy to `apex-{api,yarp}-linux` staging slots) → `e2e-staging` (Apex.E2E against `https://apex-yarp-linux-staging.azurewebsites.net` with 2 retries) → `swap-prod` (`environment: production` requires manual approval; `az webapp deployment slot swap --action preview` for both apps, then `--action complete`).
- [.github/CODEOWNERS](.github/CODEOWNERS) — `/docs/adr/**` + `/.planning/**` → `@apex-arch-council`; `/src/ApexNew/**` → `@apex-backend-leads`; `/.github/**` + `/.githooks/**` → `@apex-devops`.
- [docs/adr/README.md](docs/adr/README.md) — ADR folder scaffold + format expectations.
- [.github/dependabot.yml](.github/dependabot.yml) — weekly NuGet (`/src/ApexNew`) + github-actions (`/`).
- [.gitleaks.toml](.gitleaks.toml) — `extend.useDefault = true` + custom rule `apex-appsettings-development-json` that matches path + regex on `appsettings.Development.json`.
- [.githooks/pre-commit](.githooks/pre-commit) — POSIX sh, executable (mode 755). Blocks any staged add matching `(^|/)appsettings\.Development\.json$`; runs `gitleaks protect --staged --redact --config .gitleaks.toml` when gitleaks is on `PATH`.
- [.githooks/README.md](.githooks/README.md) — `git config core.hooksPath .githooks` bootstrap.
- [src/ApexNew/README.md](src/ApexNew/README.md) — new-stack onboarding: hooks bootstrap step 1, SDK step 2, restore/build step 3; layout diagram; guardrail list.
- [src/ApexNew/tests/coverlet.runsettings](src/ApexNew/tests/coverlet.runsettings) — cobertura, excludes test projects and E2E, ExcludeByAttribute set, `SkipAutoProps=true`, source-link enabled.

## Verification

```
$ grep -q 'id-token: write' .github/workflows/{ci,deploy}.yml                    → both OK
$ ! grep -qE 'AZURE_CLIENT_SECRET|AZURE_TENANT_SECRET|publish-profile' .github/workflows/*.yml → clean
$ grep -q "FLOOR: '70'" .github/workflows/ci.yml && grep -q "REGRESSION_MAX_PP: '2'" .github/workflows/ci.yml → OK
$ grep -q 'coverage-baseline' .github/workflows/ci.yml && grep -q 'refs/heads/main' .github/workflows/ci.yml → OK
$ grep -q 'apex-api-linux' .github/workflows/deploy.yml && grep -q 'apex-yarp-linux' .github/workflows/deploy.yml → OK
$ grep -q 'action preview' .github/workflows/deploy.yml && grep -q 'preserve-vnet' .github/workflows/deploy.yml → OK
$ grep -q 'environment: production' .github/workflows/deploy.yml → OK
$ test -x .githooks/pre-commit → OK (mode 755)
$ grep -q 'appsettings\.Development\.json' .githooks/pre-commit && grep -q 'appsettings\.Development\.json' .gitleaks.toml → both OK
$ grep -q '/docs/adr/\*\*' .github/CODEOWNERS && grep -q '/\.planning/\*\*' .github/CODEOWNERS → OK
```

All 6 tasks' acceptance criteria re-run and pass.

## Deviations from Plan

**[Rule 1 — Bug] deploy.yml comment triggered its own acceptance grep.**
Found during: acceptance re-run. Comment "No AZURE_CLIENT_SECRET, no publish-profile" would fail the `! grep -qE 'AZURE_CLIENT_SECRET|...|publish-profile'` guard. Fix: reworded the comment to describe the prohibition without naming the tokens verbatim. No behavioral change.

**Total deviations:** 1 (Rule 1). No architectural changes; no Rule 4 escalations.

## Issues Encountered

- CI YAML has NOT been executed against a real GitHub runner as part of this plan. That happens at plan 01-06's first PR against `main` — the workflow itself is the phase-1 exit test. Local verification is limited to file existence, grep-checks, YAML structure, and syntax of embedded bash blocks.
- CODEOWNERS references placeholder team slugs. Replacing them + enabling branch protection is documented but not automatable.
- The Azure resource group name `rg-apex-shared` is a placeholder in deploy.yml — Phase 2 (Security Baseline) is expected to formalize this via Bicep/Terraform IaC. Environment variables `RESOURCE_GROUP`, `API_APP`, `YARP_APP` are exposed at the top of the workflow for one-line override.

## Next Phase Readiness

Phase 1 is fully expressed on disk. The **workflow's phase-verifier step** should now be invoked to cross-reference REQUIREMENTS.md against every SUMMARY.md and confirm the phase-1 must_haves.

## Self-Check: PASSED

- All 6 task acceptance criteria re-run and pass.
- Plan-level `<verification>` re-run: OIDC only, D-10 double-block present, coverage floor/regression values match, CODEOWNERS covers ADR + planning, pre-commit hook is executable and contains the block.
- Requirements FND-07, FND-08, TST-06, TST-07 marked complete.
- Phase 1 requirement count: 15/15 planned requirements addressed.
