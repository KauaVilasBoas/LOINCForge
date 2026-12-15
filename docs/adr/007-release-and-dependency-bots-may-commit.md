# 007. Release and dependency bots may commit

- Status: Accepted
- Date: 2026-12-14
- Issue: #12
- Corrected: 2026-12-15, #58. The text said release-please also updates `version.txt`. The `simple` type bumps that
  file only if it already exists (`createIfMissing: false` in `src/strategies/simple.ts` of `googleapis/release-please`
  v17.12.0, the version the action v5.0.2 runs). The repository keeps none, because the manifest holds the version and
  nothing reads a `version.txt`, so the release pull request changes only `CHANGELOG.md` and
  `.release-please-manifest.json`. The decision is unchanged.

## Context

The repository credits one person: every commit, pull request, issue, comment and release is authored by Kauã, and
the CI `attribution` job fails on any other author. SemVer releases with a changelog and dependency updates are
cheapest with bots, as in Normetry: release-please and Dependabot. Both commit under bot identities
(`github-actions[bot]` when release-please uses the workflow's `GITHUB_TOKEN`, `dependabot[bot]`), which GitHub lists
as contributors and which the `attribution` job rejected. Issue #12 weighed four options; Kauã chose to accept the
bots.

## Decision

- release-please (`googleapis/release-please-action`, with `GITHUB_TOKEN`) runs on every push to `main` and keeps one
  release pull request open. One package, the whole repository (`.`), release type `simple`: it updates
  `CHANGELOG.md` and `.release-please-manifest.json`, which holds the version. The first release is 0.1.0; before
  1.0.0 a breaking change bumps the minor version. Kauã merges the release pull request with a merge commit, and the
  bot then tags it and publishes the GitHub release.
- Dependabot opens weekly version updates, one grouped pull request per ecosystem (GitHub Actions, NuGet, uv), with
  Conventional Commit titles. Dependabot alerts and security updates are on.
- `check-attribution.sh` accepts exactly two bot identities, by name and email:
  `github-actions[bot] <41898282+github-actions[bot]@users.noreply.github.com>` and
  `dependabot[bot] <49699333+dependabot[bot]@users.noreply.github.com>`. Every other commit must be Kauã's. The
  attribution markers (`Co-authored-by`, `Claude-Session`, "Generated with Claude Code") still fail any commit,
  a bot's included. The check lints the identity a commit declares; it is not authentication, since anyone can
  commit with `--author` set to a bot.
- No bot merges: a bot's pull request reaches `main` only through Kauã's merge.
- Any other bot or identity needs a new ADR.

## Consequences

- `github-actions[bot]` and `dependabot[bot]` appear in the commit history, among the contributors and as the author
  of releases and tags.
- A pull request created with `GITHUB_TOKEN` does not trigger workflows (GitHub prevents recursive runs), so the
  release pull request runs no CI. It changes only `CHANGELOG.md` and `.release-please-manifest.json`. The
  `attribution` job checks its commit on the push to `main` after the merge.
- Dependabot pull requests run CI with a read-only token and no secrets.
- The repository must allow GitHub Actions to create pull requests, and Dependabot alerts and security updates must be
  on. The default workflow token stays read-only; the release workflow asks for write access in its own job.
- A new front adds its ecosystem to `.github/dependabot.yml` in its skeleton issue (npm for `src/web`).

## Alternatives considered

- (a) No bots, versions tagged by hand: keeps the single author, but the changelog and dependency updates become
  manual chores that get skipped.
- (b) release-please with its release commits rebased and authored by Kauã: a manual rewrite on every release, and a
  rebase of a published branch.
- (c) Dependabot security alerts only, without update pull requests: no bot commits, but versions drift until a
  vulnerability forces an update, and releases stay manual.
