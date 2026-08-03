# Test seed scripts

Baseline reference-data seed for integration tests (D-18).

## Naming

`NNN_description.sql` — three-digit prefix so scripts apply in lexical order.

## When they run

Applied once per test-run against a fresh Testcontainers-hosted SQL Server, from
`SqlServerFixture.InitializeAsync`. Between tests, Respawn resets every table that is
NOT listed in `SqlServerFixture.TablesToIgnore` — reference/lookup tables listed there
survive the reset. Non-reference data belongs in per-test setup, never in seed files.

## What belongs here

- Schema creation (`CREATE SCHEMA`, `CREATE TABLE`).
- Reference/lookup rows that every test may read but no test should mutate.
- Idempotent DDL / MERGE so re-running against an existing DB is a no-op.

## What does NOT belong here

- Business fixtures or scenario data — those live per-test in the arrange step.
- Anything that assumes prior state (`INSERT INTO … SELECT …` cross-table).

## E2E parity

The plan 01-06 deploy pipeline is expected to apply the same scripts against the staging
DB before each Playwright run so E2E and integration tests share the same reference data.
