# LOINCForge

Maps messy local lab test names to LOINC® codes and emits HL7® FHIR® resources: retrieval plus a fine-tuned model, a
human review queue, and accuracy measured before and after fine-tuning. Multi-tenant. Public portfolio repository.

- Product, architecture summary, decisions table and roadmap: `README.md`. Decisions: `docs/adr/`. System diagram:
  `docs/architecture/` (always current).
- Private product scope (git-ignored; read it when a task touches product scope): `.local/ESCOPO.md`.
- Status: Phase 0 (foundation). No product code yet: each front's first issue scaffolds its folder. Update this line
  when a phase closes.

## Layout (monorepo)

| Path | What | Rules |
|---|---|---|
| `src/core/` | .NET 10 core: DDD + CQRS, tenants, catalogs, mapping, review, FHIR export; the only public entry point | `src/core/CLAUDE.md` |
| `src/ai/` | Python 3.12+ AI service: normalization, candidate retrieval, re-ranker, calibration, training, LOINC loader; never public | `src/ai/CLAUDE.md` |
| `src/web/` | React + TypeScript (Vite) review app | `src/web/CLAUDE.md` |
| `src/shared/contracts/` | HTTP and queue contracts both backends implement | `src/shared/contracts/CLAUDE.md` |
| `terminology/` | LOINC release manifest and loading instructions; the licensed files stay local | `terminology/CLAUDE.md` |
| `evals/` | datasets, dataset cards, eval reports | `evals/CLAUDE.md` |
| `samples/` | synthetic catalogs and instrument messages (CSV, HL7 v2, ASTM) | `samples/CLAUDE.md` |
| `deploy/` | local infrastructure (PostgreSQL bootstrap, Keycloak realm, RabbitMQ); cloud decided later | `deploy/CLAUDE.md` |
| `docs/architecture/` | system diagram as code | `docs/architecture/CLAUDE.md` |
| `docs/adr/` | architecture decision records | `docs/adr/CLAUDE.md` |
| `docs/research/` | domain and market research with sources | `docs/research/CLAUDE.md` |
| `.github/` | issue forms, PR template, workflows, issue format | `.github/CLAUDE.md` |
| `.claude/` | settings, hooks, agents; skills stay local (git-ignored) | `.claude/hooks/CLAUDE.md` |

## Invariants (changing one needs a new ADR)

- .NET writes only schema `core`; Python writes only schema `ai`; only the LOINC loader job writes schema
  `terminology`, which both services read. Results cross services as queue events (ADR 001).
- Tenant isolation is PostgreSQL RLS with the tenant set per transaction, taken from the validated JWT, never from the
  body, query string or client headers. LOINC is global reference data (ADR 003).
- The Python service is never public: only the core reaches it, with an internal token.
- No mapping is accepted without an explicit policy match or a person's decision; every decision records who, when,
  and which model and LOINC versions (ADR 005).
- LOINC release files, data derived from them and the LOINC logo never enter git until
  `docs/research/loinc-licensing.md` says otherwise (ADR 004).
- No real patient data anywhere: samples and eval sets are synthetic or public.
- Nothing secret in the repo. Local: `.env` (git-ignored) and `dotnet user-secrets`. CI: GitHub Actions secrets.
  Never read, print or write secret values.

## Architecture rules (ADR 002)

- Clean Architecture: Domain ← Application ← Infrastructure and Api. Domain holds no EF Core, ASP.NET Core or Firely
  types; architecture tests enforce it.
- DDD: one aggregate per transaction; invariants in the aggregate or a value object; logic spanning aggregates in a
  domain service; names from the ubiquitous language (glossary in `src/core/CLAUDE.md`).
- CQRS: a command changes one aggregate through its repository; a query reads a projection and never changes state.
- Design patterns where they pay: at least two real variants or a documented extension point (input formats,
  matchers, export formats). Name the pattern in the type name or its doc comment. An interface with one
  implementation exists only as a port to infrastructure.
- Clean Code: one job per function; guard clauses, not nested `if`s; constants or value objects, not magic numbers or
  strings; no boolean flag parameters; comments say why, not what; tests named after the behavior they prove.
- Reuse across code systems through the `CodeSystem` value object; build a generic engine only when a second code
  system arrives.

## Workflow

- Every change starts as a GitHub issue with acceptance criteria. Work that has no issue gets one first (format in
  `.github/CLAUDE.md`).
- One issue = one branch `feat/<issue>-<slug>` (or `fix/`, `docs/`, `chore/`, `refactor/`, `test/`, `ci/`) = one PR
  whose body has `Closes #<issue>`.
- Issue lifecycle: on start, `gh issue edit <n> --add-assignee @me --add-label "status: in progress"`; after the
  merge, remove the label and comment the PR link with a short summary of what shipped.
- Conventional Commits, atomic: one logical change per commit. Commit or push only when the user asks. Never push
  to `main`; merge only with `gh pr merge <n> --merge` (a merge commit; rebase and squash merges are disabled).
- Commits, PRs, issues, comments and releases are authored by Kauã only, except the release and dependency bots of
  ADR 007 (`github-actions[bot]` through release-please, `dependabot[bot]`): no `Co-authored-by` trailer, no
  `Claude-Session`, no "Generated with Claude Code". The `guard-shell` hook and the CI `attribution` job enforce it.
- Code, comments, docs, commits, issues and PRs in English.
- Done = the affected builds and tests ran and passed; prompt, retrieval, model or dataset changes also ran the evals.

## Keep the docs alive (same PR)

- Commands, layout or folder rules changed: update that folder's `CLAUDE.md` and the layout table above.
- Components, services, integrations, data stores or infrastructure changed: update and re-render
  `docs/architecture/`.
- A significant decision made or reversed: add an ADR.
- Capabilities, status or measured results changed: update `README.md`.
- Claude repeats a mistake: add a specific, checkable rule to the closest `CLAUDE.md`.

## Parallel sessions

- One front per session: a session writes only inside its issue's folder (`src/core`, `src/ai`, `docs/research`...).
  Root files (`README.md`, this file, `.gitignore`, `.claude/settings.json`) change only in an issue that names them.
- Each front owns its CI workflow file (`ci-core.yml`, `ci-ai.yml`, `ci-web.yml`), so fronts never edit the same one.
- Work happens in a worktree; the root checkout stays on `main`. Orchestrated waves follow the local
  `orchestrator` skill.

## Commands

- Claude hooks self-test: `node --test ".claude/hooks/*.test.mjs"`
- Architecture diagram: `uv run docs/architecture/diagram.py` (needs Graphviz)
- Each front adds its own commands to its folder's `CLAUDE.md`.

## Tooling

- MCP (`.mcp.json`): `context7` for library docs (Aspire, EF Core, Firely SDK, FastAPI, sentence-transformers,
  pgvector) and `microsoft-learn` for .NET and Azure. Check the docs before using a fast-moving API from memory.
  Never put secrets or private code in queries.
- Hooks (`.claude/settings.json`, details in `.claude/hooks/CLAUDE.md`): secrets, risky shell commands, pushes to
  `main`, skipped git hooks and AI attribution are blocked; edited files are formatted once a formatter exists.

## Agents

Project subagents in `.claude/agents/`. Reviewers are read-only and have no shell: pass them the diff text or the path
of a saved patch (`git diff base..head > file`, saved outside the worktree, for example in the session scratchpad),
with `git diff --name-status base..head`, plus the worktree path.

| Agent | Use when | Tools |
|---|---|---|
| `dotnet-core-engineer` | a feature or fix touches C# in `src/core/` | all |
| `ai-engineer` | a feature or fix touches Python in `src/ai/` | all |
| `architecture-reviewer` | before a change under `src/` is called done, and on every commit an orchestrated wave sends to review: ADR 002, the architecture rules, docs kept alive | Read, Grep, Glob |
| `tenant-isolation-reviewer` | a change touches persistence, SQL, RLS, migrations, roles, auth, the internal token, queues, caches, file storage, search or training data | Read, Grep, Glob |
