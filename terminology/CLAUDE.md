# terminology: LOINC release manifest

The manifest of each LOINC release the project loads, and how to get the files. The files are licensed by the
Regenstrief Institute and stay on the machine: `terminology/loinc/` is git-ignored (ADR 004). Area label:
`area: terminology`.

Status: empty. The Phase 1 issue "feat(terminology): LOINC release loader" adds `manifest.json`; the loader code
lives in `src/ai`.

## How the files get here

1. Sign in at loinc.org with your own free account and accept the license.
2. Download the LOINC release (it includes the linguistic variants, among them pt-BR).
3. Extract it to `terminology/loinc/<version>/`. The loader checks every file against `manifest.json` (SHA-256)
   before loading.

## Rules

- Never commit LOINC files, extracts, subsets or files derived from them until `docs/research/loinc-licensing.md`
  allows it; update ADR 004 in the same PR.
- Never use the LOINC logo. Write LOINC® on first use in public docs, with the notice the licensing research
  defines.
- Tests and CI never need these files: they use small synthetic terms in fixtures.
- The loader is the only writer of schema `terminology`, through its own database role.
