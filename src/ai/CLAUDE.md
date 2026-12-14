# src/ai: Python AI service

Normalization, LOINC candidate retrieval, re-ranking, confidence calibration, training, evals and the LOINC loader
job. Never public: only the core calls it, with an internal token. Area label: `area: ai`.

Status: skeleton. `api/` and `settings.py` exist; the other folders below arrive with their issues.

## Layout

uv project (`pyproject.toml`, `uv.lock`; a virtual project, so pytest imports the package from this folder), package
`loincforge_ai/`, tests in `tests/`. Settings (`settings.py`) come from `LOINCFORGE_*` environment variables, then
`src/ai/.env` (git-ignored; copy `.env.example`), found from any working directory; unknown keys in it are ignored.
Secrets are `SecretStr`.

- `api/`: FastAPI app factory (`create_app`), `InternalTokenMiddleware`, `/health`; `/suggest` later.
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
- Type hints on every public function (Ruff `ANN` checks it).
- Every route sits behind `InternalTokenMiddleware`: no `X-LoincForge-Internal-Token`, no access, unknown paths
  included (401, never 404). Never add a route or mount that skips it, and keep OpenAPI and the docs off.
- `create_app()` raises without `LOINCFORGE_INTERNAL_TOKEN` of 32 or more visible ASCII characters (`!` to `~`, no
  spaces: they would not survive a header). Settings errors hide their input, so a token never reaches a log; keep
  `hide_input_in_errors`.
- Tests never read `src/ai/.env`: an autouse fixture turns `env_file` off, and a test that needs a dotenv file
  writes one in `tmp_path` and passes `_env_file`.

## Commands

Run from `src/ai/` (CI: `.github/workflows/ci-ai.yml`, Python 3.12).

- `uv sync`: create `.venv` with the dev tools; the `format-on-edit` hook then formats edited `.py` files.
- `uv run pytest`: tests.
- `uv run ruff check` and `uv run ruff format --check`: lint and format (`uv run ruff format` fixes).
