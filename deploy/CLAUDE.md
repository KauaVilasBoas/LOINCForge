# deploy: local infrastructure

PostgreSQL bootstrap (roles; schemas `core`, `ai`, `terminology`), Keycloak dev realm, RabbitMQ definitions. The
cloud target is decided later by an ADR; until then everything runs locally through the .NET Aspire AppHost. Area
label: `area: infra`.

Status: PostgreSQL bootstrap (`postgres/init/`), Keycloak dev realm (`keycloak/`) and RabbitMQ definitions
(`rabbitmq/`). Each folder's `README.md` lists its roles or users and how to reset it.

## Rules

- One database role per writer: `core_owner` and `app_core`, `ai_owner` and `app_ai`, `terminology_loader`. Runtime
  roles have no `BYPASSRLS` and own nothing.
- Owner credentials exist only in migration steps, never in a running service.
- Scripts run inside Linux containers: POSIX sh, LF line endings (`.gitattributes`).
- Demo users and passwords in a realm file are for local development only, and the file says so.
- No secret values in files: generated on the first run (Aspire parameters) or read from the environment.
- `postgres/init/` runs only on an empty data volume: a change to it needs a new volume (see its README), and its
  privileges are proven by `src/core/tests/LoincForge.IntegrationTests`, which runs the same script.
- The broker declares the whole topology and the services declare nothing: a new queue, binding or routing key
  changes `rabbitmq/definitions.json` and its permissions in the same PR as the contract that needs it.
