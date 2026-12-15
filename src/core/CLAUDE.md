# src/core: .NET 10 core

Business logic and the only public entry point: tenants, catalogs, mapping, review, FHIR export. Area label:
`area: core`.

Status: skeleton. BuildingBlocks (dispatcher, `Result`), empty Domain, Application, Infrastructure and Api projects,
the Aspire AppHost (PostgreSQL, RabbitMQ, Keycloak and the Api) and ServiceDefaults, unit, architecture and integration
tests; the integration tests prove the database bootstrap in `deploy/postgres`. Migrations come with the tenancy issue
(#10).

## Target layout

Solution `LoincForge.slnx` at the repo root; shared settings in the root `Directory.Build.props` and
`Directory.Packages.props` (central package management).

- `LoincForge.BuildingBlocks`: CQRS dispatcher (commands, queries, pipeline behaviors), `Result` and `Error`; no
  project, EF Core or ASP.NET Core dependency.
- `LoincForge.Domain`: aggregates, value objects, domain events, domain services; references only BuildingBlocks.
- `LoincForge.Application`: commands, queries, handlers and validators, one folder per bounded context.
- `LoincForge.Infrastructure`: EF Core (Npgsql, schema `core`), outbox and inbox, messaging, file storage, Firely
  mapping.
- `LoincForge.Migrations`: EF Core migrations in `Schema/` and `Data/`, run as the owner role before the API starts.
- `LoincForge.Api`: composition root (endpoints, auth, gateway to the AI service, SignalR).
- `LoincForge.AppHost` and `LoincForge.ServiceDefaults`: .NET Aspire.
- `tests/`: unit, integration (Testcontainers), architecture (NetArchTest).

## Dispatcher

- A request is an `ICommand`, `ICommand<T>` or `IQuery<T>` with one `ICommandHandler` or `IQueryHandler`; send it
  through `IDispatcher`. `AddDispatcher(assemblies)` registers every handler and `IValidator<T>` it finds; a second
  handler for the same request fails at startup.
- Requests are `sealed`: the dispatcher finds the handler and validators by the request's exact type, so a derived
  request would miss them. An architecture test enforces it.
- `IDispatcher` has one implementation on purpose, an exception to the root "one implementation" rule: it is the
  dispatcher's documented extension point, so callers depend on the contract and the implementation can be replaced
  or wrapped as the core scales.
- Pipeline behaviors (`IPipelineBehavior<TRequest, TResult>`, Decorator) run in registration order: logging, then
  validation, then any behavior registered after `AddDispatcher`. Logging writes the request type name, never the
  request.
- `IValidator<T>` checks the request's shape (required fields, lengths, formats) and returns `FieldError`s; a failure
  becomes `Error.Validation` and the handler never runs. Business invariants stay in the aggregate.

## Bounded contexts

| Context | Owns |
|---|---|
| Tenancy & Identity | tenants, users, roles (Owner, Mapper, Viewer), permissions |
| Terminology | read model over schema `terminology`: LOINC terms, axes, status and replacements, pt-BR names, UCUM units |
| Catalog | catalogs, local tests, import batches and row errors; one reader per input format (Strategy, keyed DI) |
| Mapping | suggestions with their engine version, decisions, the tenant's auto-accept policy (Specification), audit trail |
| Interoperability | `ConceptMap`, `$translate`, `Observation` transform (Builders over Firely types) |
| Instruments (phase 4) | instrument dialects and adapters behind an anti-corruption layer, LIVD import |

## Ubiquitous language

- Local test: a test as the lab's catalog names it (local code, name, specimen, unit, method).
- Candidate: a LOINC code proposed for a local test, with a score and the axes that match or differ.
- Suggestion: the ranked candidates one engine version produced for one local test.
- Decision: auto-accepted, approved, rejected, or no LOINC applies; with who, when, model and LOINC versions.
- Auto-accept policy: the tenant's Specification (minimum confidence, specimen consistent, unit compatible, not on the
  always-review list).
- Axis: one of the six parts of a LOINC name (component, property, time, system, scale, method).

## Rules

- Follow the root architecture rules. NetArchTest checks layer dependencies: fix the dependency, not the rule.
- Expected failures return `Result`; exceptions are for bugs and infrastructure faults.
- Tenant-owned tables: RLS policy `TO` the app role, tenant read as
  `(SELECT NULLIF(current_setting('app.tenant_id', true), '')::uuid)`, isolation tests for each table.
- EF Core migrations never touch schemas `ai` or `terminology`; the core only reads `terminology`.
- Options classes validated at startup; secrets through `dotnet user-secrets` or Aspire parameters, never
  `appsettings*.json`.

## Commands

From the repo root (CI: `.github/workflows/ci-core.yml`):

- `dotnet build` · `dotnet test` (xUnit v3 on Microsoft.Testing.Platform, set in `global.json`)
- `dotnet test --project src/core/tests/LoincForge.ArchitectureTests`: the layer rules only
- `dotnet test --project src/core/tests/LoincForge.IntegrationTests`: Testcontainers PostgreSQL with the real
  `deploy/postgres/init/`, connected as the real roles. Needs Docker: without it the tests fail. Only
  `LOINCFORGE_SKIP_DOCKER_TESTS=1` skips them, and a run with skipped integration tests is not done. With Docker
  running the variable changes nothing; with `CI` set as well, the tests fail and say so. A change to
  `deploy/postgres/`, `deploy/rabbitmq/` or `deploy/keycloak/` runs `ci-core.yml` too: the tests load those files.
- `dotnet run --project src/core/LoincForge.AppHost`: the local environment, with Docker running. Aspire 17 takes the
  DCP and the dashboard from the Aspire CLI bundle: the first build fetches `Aspire.Cli` (the version paired with
  `Aspire.Hosting.AppHost`) through `dnx` (`AspireCliInvocationMode=DnxPinned`), so nothing is installed by hand. The
  default `https` profile trusts the dev certificate on the first run; `--launch-profile http` skips it. Every
  password is generated on the first run into the AppHost user secrets; never read or print them. Reset:
  `deploy/postgres/README.md`, `deploy/rabbitmq/README.md`.
- `aspire run` (the Aspire CLI on PATH) starts the same AppHost: from the repo root it finds the one AppHost project
  by searching the folders below; from `src/core/LoincForge.AppHost` or below it reads `aspire.config.json`
  (`appHost.path`), which the CLI wrote on the first run.
- AppHost resources: `AddDotnetProject` with the project path (Aspire 17 made `AddProject<T>` obsolete); a new
  password is a generated parameter (`AddGeneratedSecret`), never a value in a file. The Api gets only the `app_core`
  connection string and the `loincforge-core` broker credentials, built from their parameters; never
  `WithReference(postgres)` or `WithReference(rabbitmq)`, which would hand it the superuser and the broker
  administrator.
- `dotnet tool restore`, then `dotnet csharpier check .` (or `format .`)
- Packages: versions only in `Directory.Packages.props`; a project's `PackageReference` has no `Version`.
