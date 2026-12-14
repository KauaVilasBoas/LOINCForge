# evals: datasets and reports

Eval datasets, their dataset cards and the reports behind the README's Results section. The scoring code lives in
`src/ai/loincforge_ai/evals`. Area label: `area: evals`.

Status: empty. Phase 1 issues add the synthetic generator, the dataset cards and the harness.

## Rules

- Metrics: top-1 and top-5 accuracy per matcher, coverage at 95% precision, errors per LOINC axis, calibration
  error, time per 1,000-test catalog, p95 of `/suggest`, cost per catalog.
- Splits by LOINC code: no code appears in both training and test data.
- Every dataset has a card: source, license, how it was generated, size, known biases.
- A report is a dated Markdown file in `evals/reports/` with the commit, model ids and revisions, the dataset
  version and the command that produced it.
- Numbers reach the README only from a committed report.
- Data that cannot be published yet (license pending) goes under a `private/` folder, which is git-ignored.
- A change to prompts, retrieval, matching, models or datasets runs the evals and reports the deltas in its PR.
