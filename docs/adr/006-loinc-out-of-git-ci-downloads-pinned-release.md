# 006. LOINC stays out of git; CI downloads the pinned release

- Status: Accepted
- Date: 2026-12-14
- Issue: #1
- Supersedes: [004](004-loinc-content-stays-out-of-git.md)

## Context

ADR 004 kept LOINC® content out of git until the license was read in full. It also kept LOINC files out of CI,
because automated downloads looked blocked. The licensing research
([`docs/research/loinc-licensing.md`](../research/loinc-licensing.md)) has now read the license:

- The license allows distributing copies and subsets, and building portions of LOINC into products. Each comes with
  conditions: the notice, unchanged fields, third-party rows handled, and every code kept with an official display
  name ([license §3, §9, §10](https://loinc.org/kb/license)). Committing LOINC content is therefore a project choice,
  not a license barrier.
- Committed LOINC content would sit in an MIT repository under another license. It would also need a refresh at every
  release, and releases become monthly in 2027 ([downloads](https://loinc.org/downloads)).
- Regenstrief offers a Download API "designed for automated processing". It uses HTTP Basic authentication with a
  LOINC account and asks clients to poll at most once a day
  ([Download API](https://loinc.org/kb/api/download), [authentication](https://loinc.org/kb/api/auth)).
- The evals need real LOINC data in CI, so that a pull request cannot lower accuracy unnoticed (#27).
- The license does not settle whether synthetic variants of LOINC names, paired with their codes, may be published.
  The question goes to Regenstrief (§11, §12).

## Decision

- **No LOINC content in git.** No LOINC release file, extract, subset or dataset derived from LOINC files is
  committed. Each developer downloads the release with their own free account into `terminology/loinc/<version>/`,
  which is git-ignored.
- **CI downloads the pinned release.**
  - `terminology/manifest.json` pins the release: version, expected files and their SHA-256.
  - CI downloads that version through the Download API, with the maintainer's LOINC credentials in a GitHub Actions
    secret. The credentials are never printed.
  - The zip is cached by version, so CI downloads it only on a cache miss.
  - The files exist only on the runner and in the repository's Actions cache.
  - The loader checks every file against the manifest before loading.
- **Forks and unit tests.** Pull requests from forks get no secrets, so their eval jobs skip. Unit tests use small
  synthetic fixtures, never LOINC files.
- **The synthetic dataset stays local.** The dataset made from LOINC names stays under `evals/**/private/` until
  Regenstrief answers in writing whether it may be published.
- **Notices.**
  - Public docs write LOINC® in headings and on first use in body text.
  - The README carries the LOINC notice from §10 of the license, word for word. The LOINC logo is never used.
  - Every output that carries LOINC content keeps each code with an official display name.
  - It carries the notice where §10 asks: FHIR `copyright` elements, and the terms of use of the online service.

## Consequences

- The evals run in CI on the real LOINC release. A new LOINC version is a deliberate change to the manifest.
- The repository stays MIT throughout, with nothing to refresh in git when LOINC releases.
- Reproducing the results needs a free LOINC account, locally and as a CI secret, and that secret must be kept and
  rotated.
- CI needs a cache step. Eval jobs on fork pull requests skip, so the maintainer's pull requests carry the eval gate.

## Alternatives considered

- **Commit a small subset of LOINC lab terms as the CI candidate pool.** The license allows it. It lost because it
  puts non-MIT content in the repository, carries the license file and notice beside it, and needs an extraction
  script and a refresh at every release.
- **Fixtures only, with evals run locally.** No secret needed, but the eval gate cannot run in CI.
- **Query a LOINC terminology server from CI.** Network and rate limits on every run, and its answers are not pinned
  to the manifest.
