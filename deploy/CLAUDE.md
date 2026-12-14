# deploy: local infrastructure

PostgreSQL bootstrap (roles; schemas `core`, `ai`, `terminology`), Keycloak dev realm, RabbitMQ definitions. The
cloud target is decided later by an ADR; until then everything runs locally through the .NET Aspire AppHost. Area
label: `area: infra`.

Status: empty. The Phase 0 issue "chore(infra): local environment" fills it.

## Rules

- One database role per writer: `core_owner` and `app_core`, `ai_owner` and `app_ai`, `terminology_loader`. Runtime
  roles have no `BYPASSRLS` and own nothing.
- Owner credentials exist only in migration steps, never in a running service.
- Scripts run inside Linux containers: POSIX sh, LF line endings (`.gitattributes`).
- Demo users and passwords in a realm file are for local development only, and the file says so.
- No secret values in files: generated on the first run (Aspire parameters) or read from the environment.
