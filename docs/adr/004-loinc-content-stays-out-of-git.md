# 004. LOINC content stays out of git until the license review says otherwise

- Status: Superseded by [006](006-loinc-out-of-git-ci-downloads-pinned-release.md)
- Date: 2026-12-14

## Context

LOINC® is free to use, but it is distributed under the Regenstrief Institute's license: downloading it requires an
account and accepting the license, the license asks for a copyright notice when LOINC is incorporated into a product,
and Regenstrief's trademark guidelines restrict the LOINC name and reserve the LOINC logo
([trademark guidelines](https://loinc.org/?p=7862),
[license 5.0 review](https://loinc.org/files/meetings/fall-2020/20201013_LOINC_license_review.pdf)). This is a
public repository, and what may be redistributed in it (codes, names, subsets, synthetic data derived from LOINC
names) is not verified yet: loinc.org refuses automated reads, so the full license has to be read by a person.

## Decision

- No LOINC release file, extract, subset or dataset derived from LOINC files is committed until
  `docs/research/loinc-licensing.md` concludes what is allowed. That research updates this ADR.
- Each developer downloads the release with their own account into `terminology/loinc/<version>/`, which is
  git-ignored. A committed `terminology/manifest.json` lists the expected files and their SHA-256, so every load is
  reproducible and verified.
- Tests and CI use small synthetic terms in fixtures, never the LOINC files.
- Public docs write LOINC® and carry the trademark notice; the LOINC logo is never used.

## Consequences

- CI cannot run the evals on real LOINC data until the licensing research settles how; local runs can.
- Anyone reproducing the results needs a free LOINC account.
- The research may allow committing a published subset, which would simplify CI.

## Alternatives considered

- Commit the LOINC table or a subset now: possibly allowed with the notice, but not verified.
- Download LOINC in CI with stored credentials: unclear under the terms, and the site blocks automated clients.
- Query a LOINC terminology server from CI: network and rate limits in every run, and terms to check as well.
