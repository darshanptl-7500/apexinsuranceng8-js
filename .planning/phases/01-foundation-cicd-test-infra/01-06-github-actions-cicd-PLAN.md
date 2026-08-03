---
plan: 06
phase: 01
title: GitHub Actions CI/CD — OIDC to Azure, coverage gate, secret-scan, CODEOWNERS, App Service slots
wave: 4
depends_on: [01, 02, 03, 04, 05]
files_modified:
  - .github/workflows/ci.yml
  - .github/workflows/deploy.yml
  - .github/CODEOWNERS
  - .github/dependabot.yml
  - .githooks/pre-commit
  - .gitleaks.toml
  - docs/adr/README.md
  - src/ApexNew/tests/coverlet.runsettings
autonomous: true
requirements: [FND-07, FND-08, TST-06, TST-07]
must_haves:
  - "ci.yml runs on PR: restore/build/unit/integration/playwright-smoke/coverage on Ubuntu, fails PR below 70% line coverage or >2pp regression vs main"
  - "deploy.yml runs on push to main: builds artifacts, deploys to staging slot, runs full Playwright, awaits manual approval, swaps to prod (swap-with-preview)"
  - "OIDC federated identity is the only auth path to Azure — no long-lived secrets in workflow"
  - "Secret scanning (gitleaks) + dependency-review-action on every PR"
  - "Pre-commit / CI gate blocks any commit that adds appsettings.Development.json (D-10 non-negotiable compensating control)"
  - "CODEOWNERS enforces required review on docs/adr/** and .planning/**"
  - "Coverage HTML report published as PR artifact via ReportGenerator (TST-07)"
---

<objective>
Ship the GitHub Actions pipeline for the new stack: `ci.yml` for PRs (build, unit + integration + Playwright smoke on Ubuntu with Testcontainers, Coverlet+ReportGenerator with the D-16 70%-line + 2pp-regression gate, HTML artifact per PR), and `deploy.yml` for main (staging slot → full Playwright against staging → manual approval → swap-with-preview to prod for both `Apex.Api` and `Apex.Yarp` Linux App Services). OIDC federated identity is the only auth path (FND-07 — no long-lived secrets). CODEOWNERS enforces required review on `docs/adr/**` and `.planning/**` (D-21). Gitleaks + dependency-review-action run on every PR. A pre-commit hook plus a CI check block any commit that adds `appsettings.Development.json` (D-10 compensating control).
</objective>

<tasks>

### Task 1 — Coverlet runsettings + solution coverage collection

<action>
Create `src/ApexNew/tests/coverlet.runsettings`:
```xml
<?xml version="1.0" encoding="utf-8"?>
<RunSettings>
  <DataCollectionRunSettings>
    <DataCollectors>
      <DataCollector friendlyName="XPlat code coverage">
        <Configuration>
          <Format>cobertura</Format>
          <Exclude>[xunit.*]*,[*.Tests]*,[Apex.E2E]*,[Apex.Architecture.Tests]*</Exclude>
          <ExcludeByAttribute>Obsolete,GeneratedCodeAttribute,CompilerGeneratedAttribute</ExcludeByAttribute>
          <SingleHit>false</SingleHit>
          <UseSourceLink>true</UseSourceLink>
          <IncludeTestAssembly>false</IncludeTestAssembly>
          <SkipAutoProps>true</SkipAutoProps>
        </Configuration>
      </DataCollector>
    </DataCollectors>
  </DataCollectionRunSettings>
</RunSettings>
```
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-16)
</read_first>
<acceptance_criteria>
- `test -f src/ApexNew/tests/coverlet.runsettings`
- `grep -q 'cobertura' src/ApexNew/tests/coverlet.runsettings`
- `grep -q 'Apex.E2E' src/ApexNew/tests/coverlet.runsettings`
</acceptance_criteria>

### Task 2 — Author `.github/workflows/ci.yml` (PR pipeline)

<action>
Create `.github/workflows/ci.yml`. On `pull_request` (main + release/*) it runs:
1. `actions/checkout@v4` (full history for coverage-baseline compare)
2. `actions/setup-dotnet@v4` with `dotnet-version: 10.0.x`
3. NuGet cache via `actions/cache@v4` keyed on `**/packages.lock.json` (or fallback on `Directory.Packages.props`)
4. Playwright browsers cache
5. **Block `appsettings.Development.json` in the diff (D-10 non-negotiable):**
   ```yaml
   - name: Block appsettings.Development.json
     run: |
       if git diff --name-only --diff-filter=A origin/${{ github.base_ref }}...HEAD | grep -E '(^|/)appsettings\.Development\.json$'; then
         echo "::error::D-10: appsettings.Development.json must never be committed. Use appsettings.Development.template.json."
         exit 1
       fi
   ```
6. **Gitleaks:** `gitleaks/gitleaks-action@v2` using config `.gitleaks.toml`.
7. **dependency-review-action:** `actions/dependency-review-action@v4` scoped to PR base…head.
8. `dotnet restore src/ApexNew/Apex.sln`
9. `dotnet build src/ApexNew/Apex.sln -c Release --no-restore /warnaserror`
10. Unit + architecture: `dotnet test src/ApexNew/Apex.sln --no-build -c Release --filter "FullyQualifiedName!~IntegrationTests&FullyQualifiedName!~Apex.E2E" --collect:"XPlat Code Coverage" -s src/ApexNew/tests/coverlet.runsettings --results-directory TestResults/unit`
11. Integration (Testcontainers-hosted MSSQL on same Ubuntu runner per D-19): `dotnet test src/ApexNew/tests/Apex.Api.IntegrationTests/Apex.Api.IntegrationTests.csproj -c Release --collect:"XPlat Code Coverage" -s src/ApexNew/tests/coverlet.runsettings --results-directory TestResults/int`
12. Install Playwright browsers: `pwsh src/ApexNew/tests/Apex.E2E/bin/Release/net10.0/playwright.ps1 install --with-deps chromium`
13. Playwright smoke (filter Category=Smoke) against an ephemeral `Apex.Api` started via `dotnet run` in background against a Testcontainers DB (or against `dotnet run --project src/ApexNew/Apex.Api` bound to `APEX_E2E_BASE_URL=http://localhost:5000`).
14. Merge coverage: `dotnet tool install -g dotnet-reportgenerator-globaltool && reportgenerator "-reports:TestResults/**/coverage.cobertura.xml" "-targetdir:TestResults/CoverageReport" "-reporttypes:HtmlSummary;Cobertura;MarkdownSummaryGithub"`.
15. **Coverage 70% floor + 2pp regression gate (D-16)** — CONCRETE compare logic, no prose:
    ```yaml
    - name: Enforce coverage floor and regression
      env:
        FLOOR: '70'
        REGRESSION_MAX_PP: '2'
        GH_TOKEN: ${{ secrets.GITHUB_TOKEN }}
      shell: bash
      run: |
        set -euo pipefail
        LINE=$(xmllint --xpath "string(/coverage/@line-rate)" TestResults/CoverageReport/Cobertura.xml)
        PCT=$(python3 -c "print(round(float('$LINE') * 100, 2))")
        echo "$PCT" > TestResults/CoverageReport/line-rate.txt
        echo "PR coverage: $PCT%"
        awk -v a="$PCT" -v b="$FLOOR" 'BEGIN{ exit !(a+0 >= b+0) }' \
          || { echo "::error::coverage $PCT% below floor $FLOOR%"; exit 1; }

        # Baseline compare — find most recent successful main-branch ci run and pull its coverage-baseline artifact.
        BASE_URL=$(gh api "repos/${{ github.repository }}/actions/artifacts?per_page=100" \
          --jq '.artifacts[] | select(.name=="coverage-baseline" and .workflow_run.head_branch=="${{ github.base_ref }}") | .archive_download_url' \
          | head -1 || true)
        if [ -z "$BASE_URL" ]; then
          echo "No baseline artifact yet on ${{ github.base_ref }}; skipping regression compare (first run)."
          exit 0
        fi
        curl -sSL -H "Authorization: Bearer $GH_TOKEN" -o base.zip "$BASE_URL"
        unzip -o base.zip -d base >/dev/null
        BASE_PCT=$(cat base/line-rate.txt)
        echo "Baseline coverage: $BASE_PCT%"
        awk -v base="$BASE_PCT" -v curr="$PCT" -v cap="$REGRESSION_MAX_PP" \
          'BEGIN { drop = base - curr; if (drop > cap+0) { printf "::error::coverage dropped %.2fpp (base %.2f%% -> curr %.2f%%, cap %spp)\n", drop, base, curr, cap; exit 1 } }'
    ```
16. **Publish coverage HTML as PR artifact (TST-07):** `actions/upload-artifact@v4` with `name: coverage-${{ github.sha }}`, `path: TestResults/CoverageReport` (which now includes `line-rate.txt` and Cobertura.xml — so future PRs can read the baseline).
16b. **Publish `coverage-baseline` on push-to-main only** (separate step, `if: github.event_name == 'push' && github.ref == 'refs/heads/main'`) — `actions/upload-artifact@v4` with `name: coverage-baseline`, `path: TestResults/CoverageReport/line-rate.txt`. This is the file the regression compare downloads. Without this step, no baseline ever exists.
17. Publish trx test results as artifact.

The workflow uses OIDC via `permissions: id-token: write, contents: read, pull-requests: read`. No `AZURE_*` long-lived secrets referenced.
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-10, D-14, D-16, D-19, D-21)
- src/ApexNew/tests/coverlet.runsettings
</read_first>
<acceptance_criteria>
- `test -f .github/workflows/ci.yml`
- `grep -q 'pull_request' .github/workflows/ci.yml`
- `grep -q 'dotnet-version: 10\.0\.x' .github/workflows/ci.yml`
- `grep -q 'appsettings.Development.json' .github/workflows/ci.yml`
- `grep -q 'gitleaks' .github/workflows/ci.yml`
- `grep -q 'dependency-review-action' .github/workflows/ci.yml`
- `grep -q 'XPlat Code Coverage' .github/workflows/ci.yml`
- `grep -q 'reportgenerator' .github/workflows/ci.yml`
- `grep -q 'coverage-\${{ github.sha }}' .github/workflows/ci.yml`
- `grep -q 'FLOOR' .github/workflows/ci.yml && grep -q '70' .github/workflows/ci.yml`
- `grep -q 'REGRESSION_MAX_PP' .github/workflows/ci.yml`
- Concrete compare step (not prose): `grep -q 'line-rate.txt' .github/workflows/ci.yml` AND `grep -q 'coverage-baseline' .github/workflows/ci.yml`
- Baseline publish is main-only: `grep -q "refs/heads/main" .github/workflows/ci.yml`
- `grep -q 'id-token: write' .github/workflows/ci.yml`
- No long-lived Azure secrets: `! grep -q 'AZURE_CLIENT_SECRET\|AZURE_TENANT_SECRET' .github/workflows/ci.yml`
</acceptance_criteria>

### Task 3 — Author `.github/workflows/deploy.yml` (staging slot + swap-with-preview)

<action>
Create `.github/workflows/deploy.yml`. On `push: branches: [main]`:
1. Build + publish artifacts for `Apex.Api` and `Apex.Yarp`: `dotnet publish -c Release -o out/api|yarp`.
2. Upload each as workflow artifact.
3. Job `deploy-staging` — environment: `staging` (approval gate optional here):
   - `permissions: id-token: write, contents: read`
   - `azure/login@v2` with OIDC: `client-id: ${{ vars.AZURE_CLIENT_ID }}`, `tenant-id: ${{ vars.AZURE_TENANT_ID }}`, `subscription-id: ${{ vars.AZURE_SUBSCRIPTION_ID }}`.
   - `azure/webapps-deploy@v3` to `app-name: apex-api-linux`, `slot-name: staging`, `package: out/api`.
   - `azure/webapps-deploy@v3` to `app-name: apex-yarp-linux`, `slot-name: staging`, `package: out/yarp`.
4. Job `e2e-staging` — depends on `deploy-staging`:
   - Install Playwright browsers.
   - `APEX_E2E_BASE_URL=https://apex-yarp-linux-staging.azurewebsites.net dotnet test src/ApexNew/tests/Apex.E2E/Apex.E2E.csproj -c Release --logger trx`
   - Upload trx + Playwright traces as artifact.
5. Job `swap-prod` — depends on `e2e-staging`, environment: `production` (required reviewers configured in GitHub environment — that is the manual approval per D-15):
   - `azure/login@v2` OIDC.
   - `az webapp deployment slot swap --resource-group $RG --name apex-api-linux --slot staging --preserve-vnet true --action preview` then a follow-up `--action complete` after any smoke.
   - Same for `apex-yarp-linux`.
   - Rollback path documented in README: `--action reset` reverses the preview.

**No long-lived secrets** — OIDC federated credential per env scoped to specific branch (`main`) + specific workflow (`deploy.yml`).
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-14, D-15, D-17)
</read_first>
<acceptance_criteria>
- `test -f .github/workflows/deploy.yml`
- `grep -q 'branches: \[main\]' .github/workflows/deploy.yml || grep -q 'branches:\\s*\\[.*main.*\\]' .github/workflows/deploy.yml`
- `grep -q 'azure/login@v2' .github/workflows/deploy.yml`
- `grep -q 'id-token: write' .github/workflows/deploy.yml`
- `grep -q 'apex-api-linux' .github/workflows/deploy.yml`
- `grep -q 'apex-yarp-linux' .github/workflows/deploy.yml`
- `grep -q 'slot-name: staging' .github/workflows/deploy.yml`
- `grep -q 'deployment slot swap' .github/workflows/deploy.yml`
- `grep -q 'preserve-vnet' .github/workflows/deploy.yml`
- `grep -q 'action preview' .github/workflows/deploy.yml`
- `grep -q 'environment: production' .github/workflows/deploy.yml`
- `grep -q 'Apex.E2E' .github/workflows/deploy.yml`
- No long-lived secrets: `! grep -qE 'AZURE_CLIENT_SECRET|AZURE_TENANT_SECRET|publish-profile' .github/workflows/deploy.yml`
</acceptance_criteria>

### Task 4 — CODEOWNERS enforcing ADR + planning review (D-21)

<action>
Create `.github/CODEOWNERS`:
```
# D-21: architectural + planning changes require owner review.
/docs/adr/**       @apex-arch-council
/.planning/**      @apex-arch-council
/src/ApexNew/**    @apex-backend-leads
/.github/**        @apex-devops
```
Also create `docs/adr/README.md` with:
- Statement that ADRs live under `docs/adr/NNNN-title.md` and any change here fires the CODEOWNERS required-review rule.
- Note that maturity of ADR-0001 is a task for Phase 2 (JWT/Key Vault decision) — Phase 1 only stands up the folder + review gate.

In GitHub repo settings (documented in this file, not executable): enable "Require review from Code Owners" on `main` branch protection.
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-21)
</read_first>
<acceptance_criteria>
- `test -f .github/CODEOWNERS`
- `grep -q '/docs/adr/\*\*' .github/CODEOWNERS`
- `grep -q '/\.planning/\*\*' .github/CODEOWNERS`
- `test -f docs/adr/README.md`
</acceptance_criteria>

### Task 5 — Gitleaks config + Dependabot

<action>
Create `.gitleaks.toml` extending the default ruleset with an explicit rule that matches `appsettings.Development.json`:
```toml
title = "apex-gitleaks"
[extend]
useDefault = true

[[rules]]
id = "apex-appsettings-development-json"
description = "D-10: appsettings.Development.json must never be committed"
regex = '''(?i)appsettings\.Development\.json'''
path = '''(?i)appsettings\.Development\.json$'''
tags = ["secret-hygiene", "D-10"]
```

Create `.github/dependabot.yml` monitoring NuGet + GitHub Actions:
```yaml
version: 2
updates:
  - package-ecosystem: nuget
    directory: "/src/ApexNew"
    schedule: { interval: weekly }
    open-pull-requests-limit: 10
  - package-ecosystem: github-actions
    directory: "/"
    schedule: { interval: weekly }
```
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-10, D-21)
</read_first>
<acceptance_criteria>
- `test -f .gitleaks.toml`
- `grep -q 'appsettings\\.Development\\.json' .gitleaks.toml`
- `test -f .github/dependabot.yml`
- `grep -q 'package-ecosystem: nuget' .github/dependabot.yml`
</acceptance_criteria>

### Task 6 — Pre-commit hook blocking `appsettings.Development.json`

<action>
Create `.githooks/pre-commit` (POSIX sh, chmod +x):
```sh
#!/bin/sh
# D-10 non-negotiable: block commits adding appsettings.Development.json.
if git diff --cached --name-only --diff-filter=A | grep -E '(^|/)appsettings\.Development\.json$' >/dev/null; then
  echo "ERROR: appsettings.Development.json must not be committed (D-10)." >&2
  echo "Use appsettings.Development.template.json for shared placeholders." >&2
  exit 1
fi

# Also block anything Gitleaks would catch on staged diff, if gitleaks is installed locally.
if command -v gitleaks >/dev/null 2>&1; then
  gitleaks protect --staged --redact --config .gitleaks.toml || exit 1
fi
```

CREATE `.githooks/README.md` (do not treat as optional). Content:
```
# Git hooks (.githooks)

Bootstrap once per clone:

    git config core.hooksPath .githooks

Hooks enforced:
- pre-commit: blocks appsettings.Development.json (D-10 non-negotiable);
  runs gitleaks if installed locally.
```
ALSO create `src/ApexNew/README.md` (do not "add if missing" — the task must create it) documenting the same `git config core.hooksPath .githooks` as onboarding step 1.
</action>
<read_first>
- .planning/phases/01-foundation-cicd-test-infra/01-CONTEXT.md (D-10 — non-negotiable)
- CLAUDE.md (§Git — no real secrets committed)
</read_first>
<acceptance_criteria>
- `test -x .githooks/pre-commit`
- `grep -q 'appsettings\\.Development\\.json' .githooks/pre-commit`
- `test -f .githooks/README.md && test -f src/ApexNew/README.md`
- Bootstrap doc grep returns real exit status (no `| head -1` swallowing failure): `grep -q 'core.hooksPath' .githooks/README.md || grep -q 'core.hooksPath' src/ApexNew/README.md`
</acceptance_criteria>

</tasks>

<verification>
```
# YAML lint the workflow files (best-effort — CI itself is the ultimate check)
yamllint .github/workflows/ci.yml .github/workflows/deploy.yml || true
# Confirm no long-lived Azure secrets anywhere in workflow YAML
! grep -REn 'AZURE_CLIENT_SECRET|AZURE_TENANT_SECRET|publish-profile' .github/workflows/
# Confirm the D-10 block exists in ci.yml
grep -q 'appsettings.Development.json' .github/workflows/ci.yml
# Confirm the D-10 block exists in the pre-commit hook
grep -q 'appsettings.Development.json' .githooks/pre-commit && test -x .githooks/pre-commit
# Confirm coverage gate values
grep -Eq "FLOOR: '70'" .github/workflows/ci.yml
grep -Eq "REGRESSION_MAX_PP: '2'" .github/workflows/ci.yml
# Confirm CODEOWNERS covers ADR + planning
grep -q '/docs/adr/\*\*' .github/CODEOWNERS && grep -q '/\.planning/\*\*' .github/CODEOWNERS
```
Manual (out-of-band): configure GitHub `production` environment with required reviewers so `swap-prod` job blocks on manual approval (D-15).
</verification>

<must_haves>
- `ci.yml` runs on PR: build, unit + architecture tests, Testcontainers integration tests, Playwright smoke, coverage collection → ReportGenerator → 70% floor + 2pp regression gate (D-16) → HTML artifact per PR (TST-07).
- `deploy.yml` on main: publish artifacts, deploy `Apex.Api` + `Apex.Yarp` to `staging` slot, run full Playwright against staging (D-17), await manual approval via `production` environment protection, swap-with-preview (D-15).
- OIDC federated identity only; no long-lived Azure secrets anywhere (FND-07).
- CI + pre-commit hook block `appsettings.Development.json` from ever being committed (D-10 non-negotiable compensating control).
- CODEOWNERS enforces required review on `docs/adr/**` and `.planning/**` (D-21).
- Gitleaks + `dependency-review-action` run on every PR (D-21).
</must_haves>
