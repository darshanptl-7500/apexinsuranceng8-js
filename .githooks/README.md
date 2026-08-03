# Git hooks (`.githooks/`)

Repository-shipped hooks. Bootstrap **once per clone**:

```bash
git config core.hooksPath .githooks
```

## Hooks enforced

### `pre-commit`

- **Blocks `appsettings.Development.json`** from being added to any commit (D-10
  non-negotiable compensating control). Use `appsettings.Development.template.json` for
  shared placeholders instead.
- **Runs `gitleaks protect --staged`** with the repo's `.gitleaks.toml` config when
  `gitleaks` is available locally on `PATH`. Missing gitleaks is not a failure — CI has a
  dedicated gitleaks job that will still fire on the PR.

## Why not Husky / lefthook / similar?

POSIX `sh` scripts under `.githooks/` are dependency-free, so this works out of the box on
macOS and Windows (Git for Windows ships a POSIX shell). The plan 01-06 CI backstop
duplicates the D-10 check on the PR, so a developer forgetting to run
`git config core.hooksPath .githooks` still cannot land the file.
