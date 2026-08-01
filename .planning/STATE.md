# Project State

## Project Reference

See: `.planning/PROJECT.md` (updated 2026-08-01)

**Core value:** Users experience zero disruption while the platform is rebuilt on modern, secure, supported infrastructure — and the critical security defects in today's stack are eliminated by the time modernization is done.

**Current focus:** Phase 1 complete ✓ — ready for Phase 2 (Security Baseline on Legacy)

## Current Phase

**Phase 1: Foundation, CI/CD & Test Infrastructure — COMPLETE (2026-08-01)**
- Goal: Stand up the .NET 10 Clean Architecture skeleton, Key Vault + Managed Identity, GitHub Actions CI, YARP (all routes pointing to legacy), and the xUnit/Playwright/coverage test infrastructure the rest of the milestone will build on.
- Status: ✓ Complete — 6/6 plans, 4/4 waves
- Requirements delivered: 15/15 (FND-01..09, TST-01..04, TST-06..07)
- Commits: 19 code commits (feat/chore/docs) on `main`

## Next Phase

**Phase 2: Security Baseline on Legacy** — 16 SEC-* requirements, remediation of critical/high findings before any endpoint cutover.

## Roadmap Progress

| # | Phase | Status | Progress |
|---|---|---|---|
| 1 | Foundation, CI/CD & Test Infrastructure | ✓ Complete (2026-08-01) | 100% (6/6) |
| 2 | Security Baseline on Legacy | Pending | 0% |
| 3 | Auth Cutover | Pending | 0% |
| 4 | Reporting Subsystem to Service Bus | Pending | 0% |
| 5 | Anchor Domain Cutover — Policies | Pending | 0% |
| 6 | Core Domains Cutover Wave | Pending | 0% |
| 7 | Financial + Claims + Scale Wave | Pending | 0% |
| 8 | Frontend Consolidation & Legacy Retirement | Pending | 0% |

## Recent Activity

- 2026-08-01: Project initialized
- 2026-08-01: Codebase mapped (7 docs in .planning/codebase/)
- 2026-08-01: Domain research complete (5 docs in .planning/research/)
- 2026-08-01: v1 requirements defined (79 requirements)
- 2026-08-01: Roadmap created (8 phases)
- 2026-08-01: Phase 1 context captured (21 locked decisions)
- 2026-08-01: Phase 1 planned (6 plans across 4 waves, verified)
- 2026-08-01: Phase 1 Wave 1 executed — plan 01-01 solution skeleton complete (5 commits, 7 deviations auto-fixed, dotnet build/test green under TWAE, requirements FND-01/02/04/06 + TST-01 marked complete)
- 2026-08-01: Phase 1 Wave 2 executed sequentially (plans 01-03 YARP, 01-04 Key Vault, 01-02 NetArchTest) — 4 commits, 8 deviations auto-fixed, 13/13 tests pass, requirements FND-05 + FND-09 marked complete
- 2026-08-01: Phase 1 Wave 3 executed (plan 01-05 test infrastructure) — 4 commits, 5 deviations auto-fixed, 14/14 non-Docker tests pass, integration + E2E projects build clean (Docker + Playwright browsers required at runtime), requirements FND-03 + TST-02 + TST-03 + TST-04 marked complete
- 2026-08-01: Phase 1 Wave 4 executed (plan 01-06 GitHub Actions CI/CD) — 5 commits, 1 deviation, all 6 tasks' acceptance criteria pass; ci.yml + deploy.yml OIDC-only, coverage 70% floor + 2pp regression, gitleaks + dependency-review + D-10 diff scan, CODEOWNERS on docs/adr + .planning, pre-commit hook installed; requirements FND-07 + FND-08 + TST-06 + TST-07 marked complete
- 2026-08-01: **Phase 1 complete** — 15/15 requirements delivered, 19 code commits, dotnet build/test green under TreatWarningsAsErrors; verifier pending (see Next Action)

## Next Action

Manual out-of-band items before Phase 2 begins:
- Replace CODEOWNERS placeholder team slugs with real `@org/<team>` values
- Enable branch protection on `main`: Require review from Code Owners; require status checks from `ci`
- Configure GitHub `production` environment with required reviewers (D-15 manual approval gate)
- Provision Azure resources (rg-apex-shared, apex-{api,yarp}-linux App Services + staging slots, kv-apex-{env} Key Vaults, federated OIDC identity for the workflow)

Then `/rapidx:discuss-phase 2` — Phase 2 is Security Baseline on Legacy (SEC-01..16, mostly in-place remediation on the legacy tree behind YARP).
