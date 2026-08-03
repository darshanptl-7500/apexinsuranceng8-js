# Architecture Decision Records (ADRs)

## Location

ADRs live under `docs/adr/NNNN-title.md` where `NNNN` is a monotonic four-digit index.
The [CODEOWNERS](../../.github/CODEOWNERS) rule assigns `@apex-arch-council` as required
reviewers on every change under this tree (D-21).

## Enforcement

Enable **Require review from Code Owners** on `main` in the repository's branch
protection settings. That is a manual, out-of-band setup step — this file is the record
that the intent has been signed off.

## What lands here in Phase 1

Only this README. The first substantive ADR (`0001-jwt-signing-key-source.md`) is a Phase 2
deliverable per the roadmap — Phase 1 stands up the folder + CODEOWNERS gate so future
architecture decisions have somewhere to land the day they are made.

## Format

Every ADR should contain:

1. **Status** — Proposed / Accepted / Superseded (link to successor).
2. **Context** — the problem, constraints, and forces at play.
3. **Decision** — the chosen path in one paragraph.
4. **Consequences** — what this makes easier and harder; risks.
5. **Alternatives considered** — one paragraph per rejected option with the rejection reason.
