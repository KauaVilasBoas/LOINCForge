# 001. Core in .NET, AI in Python

- Status: Accepted
- Date: 2026-12-14

## Context

LOINCForge has two kinds of work. One is a B2B domain: tenants, lab catalogs, mapping decisions, a review workflow,
an audit trail and FHIR export. The other is machine learning: text normalization, embedding and full-text
retrieval, a re-ranker, fine-tuning on synthetic pairs, calibration and evals.

The .NET ecosystem fits the first well (DDD with EF Core, ASP.NET Core, the Firely .NET SDK for FHIR), and the module
is meant to be reused in SISLAB, an existing .NET system. The training and eval tooling the second needs
(sentence-transformers, PyTorch, the Hugging Face Hub) lives in Python. Normetry already runs this split in
production-like conditions.

## Decision

- A .NET 10 core owns the domain, the public API, authentication, tenancy and FHIR output.
- A Python 3.12+ service owns normalization, retrieval, matching, calibration, training, evals and the LOINC loader
  job. It has no public ingress: only the core calls it, with an internal token.
- A React + TypeScript app is the user interface and talks only to the core.
- One PostgreSQL holds three schemas: `core` (written by .NET through EF Core), `ai` (written by Python through
  Alembic) and `terminology` (written only by the LOINC loader job, read by both).
- Batch work crosses the boundary as queue events through an outbox (core) and an idempotent inbox; interactive
  suggestions use internal HTTP. Both are defined in `src/shared/contracts`.

## Consequences

- Two runtimes and toolchains, two CI jobs and a network boundary with versioned contracts.
- The ML side can change models and pipelines without touching the domain, and the evals measure every change.
- The core stays the single place for authentication, tenancy, quotas and audit.

## Alternatives considered

- Python only (FastAPI for everything): fewer moving parts, but DDD and CQRS are less idiomatic there and the module
  could not drop into SISLAB.
- .NET only (ML.NET or ONNX Runtime for inference): fine for serving a model, weak for fine-tuning and evals, which
  are the point of this project.
