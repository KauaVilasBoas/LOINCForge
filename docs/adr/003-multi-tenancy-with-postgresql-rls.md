# 003. Multi-tenancy with PostgreSQL Row-Level Security

- Status: Accepted
- Date: 2026-12-14

## Context

LOINCForge is meant to become a product that labs, lab networks and integrators use side by side. A lab's catalog,
its mapping decisions and its review history are business information it does not share. Retrofitting isolation
into a single-tenant system is expensive and risky, while doing it from the start costs little; Normetry proved the
pattern.

## Decision

- Tenant = the customer organization (a lab, a lab network or an integrator).
- Every tenant-owned table, in schemas `core` and `ai`, has Row-Level Security enabled and forced, with policies
  scoped `TO` the runtime role and the tenant read as
  `(SELECT NULLIF(current_setting('app.tenant_id', true), '')::uuid)`.
- The tenant comes from the validated JWT and is set per transaction (`set_config(..., true)`); no query reaches
  tenant data without one (fail closed). It never comes from a request body, query string or client header.
- Runtime roles have no `BYPASSRLS` and own nothing; owner credentials exist only in migration steps.
- Schema `terminology` (LOINC and its translations) is global reference data: read-only for the runtime roles,
  written only by the loader job's role.
- Decisions approved in one tenant never train or tune the models another tenant uses, unless the tenant opts in.
- Each tenant-owned table gets isolation tests (Testcontainers, connected as the real roles).

## Consequences

- Connection pooling stays safe because the tenant is set per transaction, never per session.
- One database to operate and back up; isolation is enforced below the application code.
- Every new table needs its policy and tests; a reviewer agent checks it.

## Alternatives considered

- Database per tenant: the strongest isolation, but heavy to operate for a product with many small labs.
- Schema per tenant: migrations multiply with tenants.
- Filtering in application code only: one missed filter leaks a catalog.
