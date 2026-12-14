# src/core: .NET 10 core

Business logic and the only public entry point: tenants, catalogs, mapping, review, FHIR export. Area label:
`area: core`.

Status: empty. The Phase 0 issue "chore(core): .NET 10 solution skeleton" scaffolds it; update this file in that PR.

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

None yet: the skeleton issue adds `dotnet build`, `dotnet test` and the CSharpier check here.
