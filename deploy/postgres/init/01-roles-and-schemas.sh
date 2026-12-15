#!/bin/sh
# Database bootstrap, run once by the postgres image's initdb hook (/docker-entrypoint-initdb.d) on an
# empty data directory. Passwords come only from the environment: see deploy/postgres/README.md.
# The entrypoint sources this file when it is not executable, so it must work both ways.
set -e

: "${POSTGRES_DB:?must be set (loincforge)}"
: "${CORE_OWNER_PASSWORD:?must be set}"
: "${APP_CORE_PASSWORD:?must be set}"
: "${AI_OWNER_PASSWORD:?must be set}"
: "${APP_AI_PASSWORD:?must be set}"
: "${TERMINOLOGY_LOADER_PASSWORD:?must be set}"

# \getenv reads the passwords inside psql: they never appear on a command line or in this file.
psql -v ON_ERROR_STOP=1 --no-psqlrc --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" <<'SQL'
-- A CREATE ROLE's text holds the password, so this session logs no statement text: not on error,
-- not by type, not by duration, not by sampling, whatever the server's own settings are.
SET log_min_error_statement = panic;
SET log_statement = 'none';
SET log_min_duration_statement = -1;
SET log_min_duration_sample = -1;
SET log_transaction_sample_rate = 0;
\getenv core_owner_password CORE_OWNER_PASSWORD
\getenv app_core_password APP_CORE_PASSWORD
\getenv ai_owner_password AI_OWNER_PASSWORD
\getenv app_ai_password APP_AI_PASSWORD
\getenv terminology_loader_password TERMINOLOGY_LOADER_PASSWORD

-- One role per writer (ADR 001). None is a superuser, bypasses RLS, or creates roles or databases.
CREATE ROLE core_owner LOGIN NOSUPERUSER NOBYPASSRLS NOCREATEROLE NOCREATEDB PASSWORD :'core_owner_password';
CREATE ROLE app_core LOGIN NOSUPERUSER NOBYPASSRLS NOCREATEROLE NOCREATEDB PASSWORD :'app_core_password';
CREATE ROLE ai_owner LOGIN NOSUPERUSER NOBYPASSRLS NOCREATEROLE NOCREATEDB PASSWORD :'ai_owner_password';
CREATE ROLE app_ai LOGIN NOSUPERUSER NOBYPASSRLS NOCREATEROLE NOCREATEDB PASSWORD :'app_ai_password';
CREATE ROLE terminology_loader LOGIN NOSUPERUSER NOBYPASSRLS NOCREATEROLE NOCREATEDB PASSWORD :'terminology_loader_password';

CREATE EXTENSION IF NOT EXISTS vector;
-- Objects live only in core, ai and terminology; nobody creates anything in public.
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
-- No temp tables either: a pooled connection could otherwise carry one into another tenant's request.
REVOKE TEMPORARY ON DATABASE :"DBNAME" FROM PUBLIC;

-- Each owner owns one schema and has no privilege on the others. Migrations (EF Core for core,
-- Alembic for ai) run as the owner; the LOINC loader job runs as terminology_loader.
CREATE SCHEMA core AUTHORIZATION core_owner;
CREATE SCHEMA ai AUTHORIZATION ai_owner;
CREATE SCHEMA terminology AUTHORIZATION terminology_loader;

-- Runtime roles get DML on what their owner creates later, never ownership. RLS restricts the rows.
GRANT USAGE ON SCHEMA core TO app_core;
ALTER DEFAULT PRIVILEGES FOR ROLE core_owner IN SCHEMA core
  GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO app_core;
ALTER DEFAULT PRIVILEGES FOR ROLE core_owner IN SCHEMA core
  GRANT USAGE ON SEQUENCES TO app_core;

GRANT USAGE ON SCHEMA ai TO app_ai;
ALTER DEFAULT PRIVILEGES FOR ROLE ai_owner IN SCHEMA ai
  GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO app_ai;
ALTER DEFAULT PRIVILEGES FOR ROLE ai_owner IN SCHEMA ai
  GRANT USAGE ON SEQUENCES TO app_ai;

-- LOINC is global reference data (ADR 003): both services read it, only the loader writes it.
GRANT USAGE ON SCHEMA terminology TO app_core, app_ai;
ALTER DEFAULT PRIVILEGES FOR ROLE terminology_loader IN SCHEMA terminology
  GRANT SELECT ON TABLES TO app_core, app_ai;

-- PostgreSQL lets PUBLIC execute every new function. Not for the owners' functions: a migration
-- that adds one grants EXECUTE to the roles that need it. This is the global form, because a
-- per-schema default cannot take away a global one.
ALTER DEFAULT PRIVILEGES FOR ROLE core_owner REVOKE EXECUTE ON FUNCTIONS FROM PUBLIC;
ALTER DEFAULT PRIVILEGES FOR ROLE ai_owner REVOKE EXECUTE ON FUNCTIONS FROM PUBLIC;
ALTER DEFAULT PRIVILEGES FOR ROLE terminology_loader REVOKE EXECUTE ON FUNCTIONS FROM PUBLIC;
SQL
