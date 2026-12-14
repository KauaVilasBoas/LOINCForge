# src/ai: Python AI service

Normalization, LOINC candidate retrieval, re-ranking, confidence calibration, training, evals and the LOINC loader
job. Never public: only the core calls it, with an internal token. Area label: `area: ai`.

Status: empty. The Phase 0 issue "chore(ai): Python service skeleton" scaffolds it; update this file in that PR.

## Target layout

uv project (`pyproject.toml`, `uv.lock`), package `loincforge_ai/`, tests in `tests/`, settings with the env prefix
`LOINCFORGE_` (pydantic-settings, `SecretStr` for secrets).

- `api/`: FastAPI app factory, internal-token middleware, `/health`, `/suggest`.
- `normalization/`: abbreviations (pt-BR and English), accents, casing, units.
- `retrieval/`: full-text and vector search over schema `terminology`, Reciprocal Rank Fusion.
- `matching/`: matcher strategies the evals compare (lexical, ready-made embedding, fine-tuned embedding; LLM later).
- `calibration/`: score to confidence.
- `training/`: synthetic data generator, fine-tuning.
- `terminology/`: the LOINC loader job (checks the manifest's SHA-256, loads schema `terminology`).
- `messaging/`: queue consumers and publishers.
- `evals/`: scoring and reports.

## Rules

- Writes only schema `ai`; reads `terminology`; results for the core go out as queue events.
- The mapping pipeline is a chain of small steps (normalize → retrieve → fuse → re-rank → calibrate → explain); each
  step is measurable on its own.
- A matcher is a Strategy behind one `Protocol`; the evals choose between matchers, not opinion.
- Model ids and revisions are settings, never literals. Trained weights go to the root `/models/` folder
  (git-ignored).
- Lab test names are untrusted input: pass them as parameters, never interpolate them into SQL or prompts.
- Logs carry ids, counts and times, never a tenant's catalog text.
- Tests never call a paid API and never need the LOINC files: use fixtures from `samples/` or generated terms.
- Type hints on every public function.

## Commands

None yet: the skeleton issue adds `uv sync`, `uv run pytest`, `uv run ruff check` and `uv run ruff format --check`
here.
