# 002. DDD, CQRS, Clean Architecture, and design patterns where they pay

- Status: Accepted
- Date: 2026-12-14

## Context

The product grows along known axes: new input formats (each lab system and instrument exports differently), new
matching techniques, new export formats and, later, other code systems such as SNOMED CT or TUSS. Scalable here
means that each of those is an addition, not a rewrite. Patterns used without a real variation point only add
indirection.

## Decision

- Clean Architecture: Domain ← Application ← Infrastructure and Api. The Domain holds no EF Core, ASP.NET Core or
  Firely types. NetArchTest rules fail the build when a layer depends on one it should not.
- DDD with the bounded contexts Tenancy & Identity, Terminology, Catalog, Mapping, Interoperability and (phase 4)
  Instruments. One aggregate per transaction; invariants live in aggregates and value objects; logic that spans
  aggregates lives in domain services; names come from the ubiquitous language in `src/core/CLAUDE.md`.
- CQRS with an in-house dispatcher (commands, queries, pipeline behaviors for logging, validation, transactions and
  authorization), like Normetry's ADR 009. Expected failures return `Result`.
- A pattern enters only where there are at least two real variants or a documented extension point:

| Pattern | Where | Why |
|---|---|---|
| Strategy + registry (keyed DI) | catalog readers: CSV, XLSX; later HL7 v2, ASTM E1394, LIVD | a new format is a new class |
| Anti-corruption layer (Adapter) | instrument and vendor formats | vendor codes and jargon never reach the domain |
| Specification | the auto-accept policy (ADR 005) | a composed business rule, testable and configurable per tenant |
| Decorator | dispatcher pipeline behaviors | cross-cutting rules without touching handlers |
| Pipeline (chain of steps) | normalize → retrieve → fuse → re-rank → calibrate → explain | each step is measured and replaceable |
| Strategy (Python `Protocol`) | matchers: lexical, embedding, fine-tuned embedding, optional LLM | the evals pick the matcher |
| Domain events + outbox + inbox | `CatalogImported`, `MappingSuggested`, `MappingApproved`, `LoincReleaseLoaded` | no lost or duplicated work |
| Builder | FHIR resources | readable, testable export |
| Value object | `LoincCode`, `CodeSystem`, `Confidence`, `UcumUnit`, `Specimen` | invariants in the type |

- Clean Code rules are checkable and listed in the root `CLAUDE.md`.
- Reuse across code systems goes through the `CodeSystem` value object; a generic mapping engine is extracted only
  when a second code system is actually added.

## Consequences

- More types up front; adding a format, matcher or export is additive and isolated.
- Reviews check each pattern against the "two real variants or a documented extension point" rule.
- Architecture tests keep the layering honest as several sessions write code in parallel.

## Alternatives considered

- Transaction scripts over an anemic model: fastest start, but the third input format or the second matcher turns
  into conditionals spread across handlers.
- MediatR: commercial license since 2025, and a small dispatcher shows the pattern just as well.
- A generic terminology-mapping platform from day one: speculative before a second code system exists.
