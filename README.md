<h1 align="center">LOINCForge</h1>

<p align="center">
  <i>Maps messy local lab test names to LOINC® codes and emits HL7® FHIR® resources,<br/>
  using retrieval plus a fine-tuned model, with top-1 accuracy tracked before and after fine-tuning.</i>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/status-phase_0_·_foundation-F2C744?labelColor=0B1220" alt="Status: phase 0, foundation"/>
  <a href="https://github.com/KauaVilasBoas/LOINCForge/actions/workflows/ci.yml">
    <img src="https://github.com/KauaVilasBoas/LOINCForge/actions/workflows/ci.yml/badge.svg?branch=main" alt="CI"/>
  </a>
  <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white&labelColor=0B1220" alt=".NET 10"/>
  <img src="https://img.shields.io/badge/Python-3.12+-3776AB?logo=python&logoColor=white&labelColor=0B1220" alt="Python 3.12+"/>
  <img src="https://img.shields.io/badge/PostgreSQL-pgvector-4169E1?logo=postgresql&logoColor=white&labelColor=0B1220" alt="PostgreSQL + pgvector"/>
  <img src="https://img.shields.io/badge/FHIR-R4-E95420?labelColor=0B1220" alt="FHIR R4"/>
  <a href="https://www.conventionalcommits.org/">
    <img src="https://img.shields.io/badge/Conventional_Commits-1.0.0-FE5196?logo=conventionalcommits&logoColor=white&labelColor=0B1220" alt="Conventional Commits"/>
  </a>
  <a href="LICENSE">
    <img src="https://img.shields.io/badge/License-MIT-3FB950?labelColor=0B1220" alt="MIT"/>
  </a>
</p>

<p align="center">
  <a href="#what-is-this">Why</a> &nbsp;·&nbsp;
  <a href="#how-it-will-work">How</a> &nbsp;·&nbsp;
  <a href="#architecture-at-a-glance">Architecture</a> &nbsp;·&nbsp;
  <a href="#engineering-decisions">Decisions</a> &nbsp;·&nbsp;
  <a href="#results">Results</a> &nbsp;·&nbsp;
  <a href="#roadmap">Roadmap</a> &nbsp;·&nbsp;
  <a href="#engineering-workflow">Workflow</a>
</p>

> [!NOTE]
> LOINCForge is being built in public, one phase at a time. Nothing is implemented yet: this README describes the
> design and marks every capability with its planned phase. Numbers appear here only after an eval report is
> committed.

## What is this?

Every laboratory names the same test its own way: "GLIC JEJUM", "Glicose basal", "FBG". National health networks
and public health surveillance need each result coded in LOINC, the international code system for lab tests and
observations, and delivered in standard messages such as FHIR resources. Today that mapping is mostly manual:

- Regenstrief's own mapping tool, RELMA, is a free Windows application, now in maintenance mode
  ([LOINC](https://loinc.org/mapping)). In a CDC and Indian Health Service pilot at five facilities, an automated tool
  mapped 63% to 76% of local tests, and 11% to 27% still had to be mapped by hand
  ([PMC1479929](https://pmc.ncbi.nlm.nih.gov/articles/PMC1479929)).
- In 7 million electronic lab reports sent to health departments in two US states, fewer than 20% carried a LOINC
  code for the test or a SNOMED CT code for the result ([PMC4832593](https://pmc.ncbi.nlm.nih.gov/articles/PMC4832593)).
- In the US, LOINC is the vocabulary for laboratory data in USCDI
  ([ONC ISA](https://isp.healthit.gov/uscdi-data-class/laboratory?page=1)) and for lab results reported to public
  health ([ONC](https://www.healthit.gov/test-method/transmission-public-health-agencies-reportable-laboratory-tests-and-valueresults)).
  In Brazil, since September 2025 every lab result in the country must follow the national lab result model and be
  sent to the national health data network (RNDS), with the result coded according to LOINC or the public lab
  system's (GAL) coding
  ([Portaria GM/MS 8.276/2025](https://bvsms.saude.gov.br/bvs/saudelegis/gm/2025/prt8276_01_10_2025.html)). The
  Ministry of Health still calls that coverage partial
  ([work plan](https://www.gov.br/saude/pt-br/acesso-a-informacao/licitacoes-e-contratos/termos-de-cooperacao/2024/act-no-14-2024-seidigi/plano-de-trabalho-aditivo)).

Buyers, triggers and the tools that exist today are researched in [`docs/research/market.md`](docs/research/market.md).

LOINCForge takes a lab's test catalog (local name, specimen, unit, method) and returns, for each test, ranked LOINC
candidates with a calibrated confidence and the reason for each match, axis by axis. Matches that pass the lab's
explicit policy are accepted; the rest go to a review queue where a person decides. Approved mappings come out as a
FHIR `ConceptMap`, a `$translate` API and LOINC-coded `Observation` resources.

It is multi-tenant: each lab's catalog, decisions and policies are isolated, while LOINC itself is shared reference
data. Training data is synthetic, generated from LOINC's own names and its Brazilian Portuguese linguistic variant,
so the project works for Portuguese and English catalogs.

## How it will work

```mermaid
flowchart LR
    IN["Lab catalog<br/><sub>CSV · XLSX · later HL7 v2, ASTM</sub>"] --> NORM["Normalize<br/><sub>abbreviations · pt-BR and EN · units</sub>"]
    NORM --> CAND["Candidates<br/><sub>full-text + vectors over LOINC</sub>"]
    CAND --> RR["Re-rank + calibrate<br/><sub>fine-tuned model</sub>"]
    RR --> POL{"Auto-accept policy<br/><sub>confidence · specimen · unit</sub>"}
    POL -->|passes| MAP["Approved mapping<br/><sub>audit trail</sub>"]
    POL -->|otherwise| REV["Review queue<br/><sub>a person decides</sub>"]
    REV --> MAP
    MAP --> OUT["FHIR output<br/><sub>ConceptMap · $translate · Observation</sub>"]
```

| Capability | What it does | Core technique | Status |
|---|---|---|---|
| Catalog import | Reads a lab's catalog and reports row-level errors | One reader per format (Strategy) behind an anti-corruption layer | Planned (phase 2) |
| LOINC suggestions | Ranks LOINC candidates with a confidence and the axes that match or differ | Full-text + vector search over LOINC and its pt-BR variant, re-ranker, calibration | Planned (phases 1 to 3) |
| Review queue | Accepts what the lab's policy allows and sends the rest to a person, with an audit trail | Specification-based policy, human review ([ADR 005](docs/adr/005-human-in-the-loop-mapping-policy.md)) | Planned (phase 2) |
| Fine-tuned matcher | Learns lab jargon, abbreviations and typos | sentence-transformers fine-tuning with hard negatives from LOINC siblings | Planned (phase 3) |
| FHIR output | `ConceptMap` per catalog version, `$translate`, LOINC-coded `Observation` | Firely .NET SDK, validated against a HAPI FHIR server | Planned (phase 3) |
| Instrument adapters | Reads analyzer and LIS messages and codes their results | HL7 v2.5.1 (IHE LAW), ASTM E1394, LIVD vendor mappings | Planned (phase 4) |

## Architecture at a glance

<p align="center">
  <img src="docs/architecture/architecture.png" alt="LOINCForge system map: a React review app and lab systems call the .NET 10 core (API with tenants and RLS, catalog import, mapping and review, FHIR export); the core queues mapping jobs on RabbitMQ and calls the internal Python AI service (suggest endpoint, mapping pipeline, training and evals, LOINC loader); PostgreSQL with pgvector holds the core, ai and terminology schemas; a local LOINC copy feeds the loader and a HAPI FHIR server validates the output; Keycloak, OpenTelemetry and GitHub Actions form the platform; the cloud target is still to be decided" width="900">
</p>

The map is generated from [`docs/architecture/diagram.py`](docs/architecture/diagram.py) and updated in the same pull
request as any architectural change.

- The .NET core owns the domain and is the only public entry point; the Python service owns the machine learning and
  has no public ingress ([ADR 001](docs/adr/001-core-in-dotnet-ai-in-python.md)).
- One PostgreSQL holds three schemas: `core` (.NET), `ai` (Python) and `terminology` (LOINC, written only by the
  loader job and read by both).
- Tenants are isolated by Row-Level Security on every tenant-owned table
  ([ADR 003](docs/adr/003-multi-tenancy-with-postgresql-rls.md)).

### Bounded contexts (core)

| Context | Responsibility |
|---|---|
| Tenancy & Identity | Tenants, users, roles (Owner, Mapper, Viewer) |
| Terminology | Read model over the loaded LOINC release: terms, the six axes, status and replacements, pt-BR names, UCUM units |
| Catalog | Catalogs, local tests, import batches and their row errors |
| Mapping | Suggestions with their engine version, decisions, the tenant's auto-accept policy, the audit trail |
| Interoperability | `ConceptMap`, `$translate`, `Observation` |
| Instruments (phase 4) | Instrument dialects and adapters, LIVD import |

### Design patterns where they pay

A pattern is used only where there are at least two real variants or a documented extension point
([ADR 002](docs/adr/002-ddd-cqrs-clean-architecture-and-patterns.md)):

| Pattern | Where |
|---|---|
| Strategy + registry | Catalog readers (CSV, XLSX, later HL7 v2, ASTM E1394, LIVD) and matchers (lexical, embedding, fine-tuned) |
| Anti-corruption layer | Instrument and vendor formats, so vendor codes never reach the domain |
| Specification | The auto-accept policy: confidence, specimen, unit and the always-review list, composed and testable |
| Pipeline | Normalize → retrieve → fuse → re-rank → calibrate → explain, each step measured |
| CQRS + Decorator | Commands and queries through an in-house dispatcher with logging, validation and transaction behaviors |
| Domain events + outbox | Mapping jobs cross to the AI service without being lost or duplicated |

## Engineering decisions

| ADR | Decision | Why | Trade-off |
|---|---|---|---|
| [001](docs/adr/001-core-in-dotnet-ai-in-python.md) | Core in .NET, AI in Python | .NET fits the B2B domain and FHIR (Firely); training and evals live in Python | Two runtimes and a network boundary |
| [002](docs/adr/002-ddd-cqrs-clean-architecture-and-patterns.md) | DDD, CQRS, Clean Architecture, patterns where they pay | New formats, matchers and exports become additions, not rewrites | More types up front |
| [003](docs/adr/003-multi-tenancy-with-postgresql-rls.md) | Multi-tenancy with PostgreSQL RLS | A query bug still cannot return another lab's catalog | The tenant must be set per transaction |
| [004](docs/adr/004-loinc-content-stays-out-of-git.md) | LOINC content stays out of git (superseded by 006) | LOINC is licensed; redistribution terms were under review | Reproducing results needs a free LOINC account |
| [005](docs/adr/005-human-in-the-loop-mapping-policy.md) | A mapping is accepted only by an explicit policy or a person | A wrong code changes how a result is read | More review work until the policy is calibrated |
| [006](docs/adr/006-loinc-out-of-git-ci-downloads-pinned-release.md) | LOINC stays out of git; CI downloads the pinned release | The evals run on real LOINC in CI while the repository stays MIT | One CI secret and a cache step; fork pull requests skip the evals |
| [007](docs/adr/007-release-and-dependency-bots-may-commit.md) | Release and dependency bots may commit | SemVer releases and dependency updates without manual chores | Two bots appear as contributors |

## Results

Not measured yet. These are the numbers the evals will publish, each from a committed report:

| Metric | How it will be measured |
|---|---|
| Top-1 and top-5 accuracy | Per matcher: lexical baseline, ready-made multilingual embedding, fine-tuned embedding |
| Coverage at 95% precision | Share of a catalog auto-accepted while at least 95% of the accepted mappings are right |
| Errors by LOINC axis | Which of the six axes (component, property, time, system, scale, method) the wrong candidates miss |
| Calibration | Expected calibration error of the confidence |
| Speed | Time per 1,000-test catalog; p95 of an interactive suggestion |
| Cost | Compute per catalog |

Published results for automated LOINC mapping range from about 80% to 95% on in-house datasets
([PMC7646911](https://pmc.ncbi.nlm.nih.gov/articles/PMC7646911),
[PMC8861721](https://pmc.ncbi.nlm.nih.gov/articles/PMC8861721), [JMIR 2026](https://www.jmir.org/2026/1/e92499/PDF))
and are not comparable across studies. LOINCForge will publish its numbers on a documented dataset, with the command
that reproduces them.

## Roadmap

| Phase | Delivery | Status |
|---|---|---|
| [0 · Foundation](https://github.com/KauaVilasBoas/LOINCForge/milestone/1) | Domain and licensing research, .NET and Python skeletons, local environment, tenancy with RLS | In progress |
| [1 · Terminology & baseline](https://github.com/KauaVilasBoas/LOINCForge/milestone/2) | LOINC and pt-BR loader, synthetic dataset, lexical and embedding baselines, eval harness | Planned |
| [2 · Mapping workflow](https://github.com/KauaVilasBoas/LOINCForge/milestone/3) | Catalog import, mapping jobs, auto-accept policy, review queue, audit trail | Planned |
| [3 · Fine-tune & FHIR](https://github.com/KauaVilasBoas/LOINCForge/milestone/4) | Fine-tuned matcher, calibration, eval gate in CI, `ConceptMap`, `$translate`, `Observation` | Planned |
| [4 · Instruments & polish](https://github.com/KauaVilasBoas/LOINCForge/milestone/5) | HL7 v2 and ASTM adapters, LIVD, observability, cloud deploy, demo video | Planned |

Out of scope: a physical connection to instruments (serial or TCP), billing, corporate SSO and a mobile app.

## Project structure

```
loincforge/
├── src/
│   ├── core/              # .NET 10: domain, CQRS, EF Core, API, Aspire AppHost
│   ├── ai/                # Python: normalization, retrieval, matching, training, evals, LOINC loader
│   ├── web/               # React + TypeScript review app
│   └── shared/contracts/  # HTTP and queue contracts both backends implement
├── terminology/           # LOINC release manifest (the licensed files stay local)
├── evals/                 # datasets, dataset cards, reports
├── samples/               # synthetic catalogs and instrument messages
├── deploy/                # PostgreSQL bootstrap, Keycloak realm, RabbitMQ
├── docs/
│   ├── architecture/      # the system map as code
│   ├── adr/               # architecture decision records
│   └── research/          # domain and market research with sources
└── .github/               # issue forms, PR template, workflows
```

## Engineering workflow

- Every change starts as a GitHub issue with acceptance criteria, gets its own branch and lands through a pull request
  that closes the issue. Pull requests land as merge commits and merged branches are deleted.
- Commits follow [Conventional Commits](https://www.conventionalcommits.org/), one logical change per commit.
- Architecture decisions are recorded as ADRs in [`docs/adr/`](docs/adr/), and the system map is regenerated with
  every architectural change.
- Development uses Claude Code with a harness committed in this repository: a lean [`CLAUDE.md`](CLAUDE.md) at the
  root and one per folder, loaded only when that folder is touched, and hooks that block secret-looking content,
  secret-file reads, pushes to `main`, skipped git hooks and destructive commands. Parallel sessions each own one
  folder and one CI workflow file. Project agents in [`.claude/agents/`](.claude/agents/) implement the .NET core
  and the AI service test first, and two read-only reviewers check changes against the architecture rules and tenant
  isolation.

## Licensing and trademarks

- LOINCForge works with LOINC content, and wherever this repository or its outputs include it, the LOINC notice
  applies:

  > This material contains content from LOINC (http://loinc.org). LOINC is copyright © Regenstrief Institute, Inc.
  > and the Logical Observation Identifiers Names and Codes (LOINC) Committee and is available at no cost under the
  > license at http://loinc.org/license. LOINC® is a registered United States trademark of Regenstrief Institute,
  > Inc.

- The LOINC release files are not in this repository: to run LOINCForge, download LOINC with your own free account at
  loinc.org ([ADR 006](docs/adr/006-loinc-out-of-git-ci-downloads-pinned-release.md)). LOINC content keeps its own license; the MIT
  license below does not cover it. What the license allows here is researched in
  [`docs/research/loinc-licensing.md`](docs/research/loinc-licensing.md).
- The LOINC logo is not used.
- HL7® and FHIR® are the registered trademarks of Health Level Seven International; their use here does not
  constitute an endorsement by HL7.
- LOINCForge is an independent project, not affiliated with or endorsed by Regenstrief Institute or HL7.

## Author

Kauã Vilas Boas, backend engineer working in .NET and C#. I build .NET systems and libraries with documented
architecture and CI/CD.

<p>
  <a href="https://www.linkedin.com/in/kauavilasboas/">
    <img src="https://img.shields.io/badge/LinkedIn-kauavilasboas-0A66C2?logo=linkedin&logoColor=white" alt="LinkedIn"/>
  </a>
  <a href="https://github.com/KauaVilasBoas">
    <img src="https://img.shields.io/badge/GitHub-KauaVilasBoas-181717?logo=github&logoColor=white" alt="GitHub"/>
  </a>
</p>

Based in Brazil (UTC−3), with full overlap with US East Coast hours and European afternoons. Open to remote
opportunities.

## License

[MIT](LICENSE)
