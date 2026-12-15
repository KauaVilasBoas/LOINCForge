# .github: issues, pull requests and CI

## Issues

- Title in Conventional Commits form: `feat(core): ...`, `chore(ai): ...`, `research: ...`.
- Body sections, in order: `## Context` (why, with links to ADRs, research or the issue it comes from), `## Scope`
  (bullets), `## Out of scope`, `## Acceptance criteria` (checkboxes, each observable and testable), `## Depends on`
  (`#n`, or "Nothing").
- Labels: one type (`enhancement`, `bug`, `documentation`, `research`), one or more `area: *`, and `security` when it
  touches tenancy, auth or secrets. Milestone = phase.
- `status: in progress` while its branch is open; `status: blocked` with a comment that names the blocker.
- Create with `gh issue create --title ... --body-file ... --label ... --milestone ...`.

## Pull requests

- The body follows `pull_request_template.md` and contains `Closes #<issue>`.
- Merge only with a merge commit (`gh pr merge <n> --merge`); the branch is deleted on merge.

## Workflows

- `ci.yml` runs the hook self-test and the `attribution` check (`scripts/check-attribution.sh`) on every PR and push
  to `main`. The check accepts Kauã and only the two bots of ADR 007, matched by name and email.
- `release-please.yml` keeps the release pull request open on every push to `main` (config in
  `release-please-config.json`, current version in `.release-please-manifest.json`). Merge it with a merge commit to
  tag the version and publish the release; never edit `CHANGELOG.md` or the manifest by hand. It runs no CI (opened
  with `GITHUB_TOKEN`).
- `dependabot.yml`: weekly grouped version updates for GitHub Actions, NuGet and uv. A front's skeleton issue adds its
  ecosystem there (npm for `src/web`). The NuGet updater ignores `include: scope`, so the nuget block writes the scope
  in its prefix (`chore(deps)`); it always capitalizes "Bump", and its pull requests are merged with that title.
  `Microsoft.Extensions.*` gets no major updates (the nuget `ignore` list): it follows the .NET runtime, and a runtime
  upgrade is its own issue. A runtime-aligned family that enters `Directory.Packages.props` adds its pattern to that
  list (`Microsoft.AspNetCore.*`, `Microsoft.EntityFrameworkCore*`, and `Npgsql.EntityFrameworkCore.PostgreSQL`, which
  follows the EF Core major).
- Each front owns its workflow file (`ci-core.yml`, `ci-ai.yml`, `ci-web.yml`), added by its skeleton issue.
- Pin every action by full commit SHA with the version in a comment; `permissions: contents: read` unless a job needs
  more; `persist-credentials: false` on checkout.
- Secrets only through GitHub Actions secrets; never echo them.
