# PostgreSQL bootstrap

`init/` runs once, through the image's initdb hook, when the data directory is empty. The AppHost mounts it into
`/docker-entrypoint-initdb.d` of the `pgvector/pgvector:1.0.0-pg18` image with `WithInitFiles`; the integration tests
(`src/core/tests/LoincForge.IntegrationTests`) start the same image with the same script.

## What it creates

In database `loincforge`, one role per writer (ADR 001):

| Role | Purpose | Privileges |
|---|---|---|
| `core_owner` | EF Core migrations | owns schema `core`; nothing on `ai` or `terminology` |
| `app_core` | .NET API at runtime | `USAGE` on `core`; DML on tables and `USAGE` on sequences that `core_owner` creates; `SELECT` on `terminology` |
| `ai_owner` | Alembic migrations | owns schema `ai`; nothing on `core` or `terminology` |
| `app_ai` | AI service at runtime | `USAGE` on `ai`; DML on tables and `USAGE` on sequences that `ai_owner` creates; `SELECT` on `terminology` |
| `terminology_loader` | LOINC loader job | owns schema `terminology`; nothing on `core` or `ai` |

Every role is `LOGIN NOSUPERUSER NOBYPASSRLS NOCREATEROLE NOCREATEDB`. The runtime roles (`app_core`, `app_ai`) own
nothing, belong to no other role and create nothing: no `CREATE` on any schema. The script also creates the `vector`
extension, revokes `CREATE` on schema `public` and `TEMPORARY` on the database from `PUBLIC`, and takes away
`PUBLIC`'s default `EXECUTE` on every function an owner creates later: a migration that adds a function grants it to
the roles that call it.

Owner credentials never go to a running service: an owner can switch RLS off, so only the short-lived migration steps
and the loader job use them (ADR 003). Default privileges also reach the migration history tables
(`core."__EFMigrationsHistory"`, `ai.alembic_version`); the first migration on each side revokes the runtime role's
access to them.

`LoincForge.IntegrationTests` proves it connected as the real roles: `Database/RolePrivilegeListTests.cs` holds
each role's exact attributes, its memberships (none), the settings on the database and the roles (none), the only
roles besides PostgreSQL's own, and every privilege each role has on the database, on every schema and on what each
owner creates (a table with a `serial` key, its sequence and a function), so an extra grant fails as surely as a
missing one;
`Database/BootstrapTests.cs` runs the statements each privilege allows or denies.

## Environment variables

The container needs all of these; the script stops if any password is empty.

| Variable | Value |
|---|---|
| `POSTGRES_PASSWORD` | superuser password (required by the image) |
| `POSTGRES_DB` | `loincforge` |
| `CORE_OWNER_PASSWORD`, `AI_OWNER_PASSWORD`, `TERMINOLOGY_LOADER_PASSWORD` | owner role passwords |
| `APP_CORE_PASSWORD`, `APP_AI_PASSWORD` | runtime role passwords |

Passwords are read inside psql with `\getenv`, so they never appear in a file or on a command line, and the script
sets `log_min_error_statement = panic`, `log_statement = 'none'`, `log_min_duration_statement = -1`,
`log_min_duration_sample = -1` and `log_transaction_sample_rate = 0` for its session, so no `CREATE ROLE` text,
password included, reaches the server log, failed or not, whatever the server's own logging settings. The tests
generate random values per run.

The AppHost hands the passwords to the container as environment variables, so they stay in the container's
configuration while it exists: `docker inspect` shows them, and the Aspire dashboard shows them masked. That is
accepted for local development: whoever can run `docker inspect` already controls the container (`docker exec` as
root, the data volume), so the environment gives away nothing that Docker access does not.

## Local data and reset

The AppHost generates every password on the first run (`postgres-password` for the superuser, `core-owner-password`,
`app-core-password`, `ai-owner-password`, `app-ai-password`, `terminology-loader-password`) and keeps it in its user
secrets; the data lives in a Docker volume whose name starts with `loincforge.apphost-` and ends with
`-postgres-data` (`docker volume ls`), mounted at `/var/lib/postgresql` because the PostgreSQL 18 image keeps its data
under `/var/lib/postgresql/18`. The script never runs again on an existing volume, so a change to `init/` needs a new
volume, and the volume and the passwords go together:

1. Stop the AppHost.
2. `docker volume rm <the postgres-data volume>`.
3. To also get new passwords: `dotnet user-secrets clear --project src/core/LoincForge.AppHost`. This clears every
   generated password, the broker's too, so delete the RabbitMQ volume as well (`deploy/rabbitmq/README.md`).
   Clearing the passwords without deleting the volumes leaves roles and users whose passwords nobody knows.
4. Start the AppHost again: the script runs on the empty volume.

The AppHost publishes PostgreSQL on a random host port, so a PostgreSQL already listening on 5432 on the machine does
not get in the way.
