#!/usr/bin/env bash
set -euo pipefail

: "${POSTGRES_DB:?POSTGRES_DB is required}"
: "${POSTGRES_USER:?POSTGRES_USER is required}"
: "${EDUQUEST_MIGRATOR_PASSWORD:?EDUQUEST_MIGRATOR_PASSWORD is required}"
: "${EDUQUEST_APP_PASSWORD:?EDUQUEST_APP_PASSWORD is required}"

psql -v ON_ERROR_STOP=1 \
  --username "$POSTGRES_USER" \
  --dbname "$POSTGRES_DB" \
  -v migrator_pw="$EDUQUEST_MIGRATOR_PASSWORD" \
  -v app_pw="$EDUQUEST_APP_PASSWORD" <<'EOSQL'
-- 1. Create dedicated migrator (DDL owner) and runtime app (least-privilege DML) roles
DO $$
BEGIN
  IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'eduquest_migrator') THEN
    CREATE ROLE eduquest_migrator LOGIN;
  END IF;
  IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'eduquest_app') THEN
    CREATE ROLE eduquest_app LOGIN;
  END IF;
END
$$;

ALTER ROLE eduquest_migrator WITH PASSWORD :'migrator_pw';
ALTER ROLE eduquest_app WITH PASSWORD :'app_pw';

REVOKE CREATE ON SCHEMA public FROM PUBLIC;
GRANT USAGE, CREATE ON SCHEMA public TO eduquest_migrator;
GRANT USAGE ON SCHEMA public TO eduquest_app;

-- 2. Create bounded-context schemas owned strictly by eduquest_migrator
CREATE SCHEMA IF NOT EXISTS outbox        AUTHORIZATION eduquest_migrator;
CREATE SCHEMA IF NOT EXISTS identity      AUTHORIZATION eduquest_migrator;
CREATE SCHEMA IF NOT EXISTS governance    AUTHORIZATION eduquest_migrator;
CREATE SCHEMA IF NOT EXISTS core          AUTHORIZATION eduquest_migrator;
CREATE SCHEMA IF NOT EXISTS access        AUTHORIZATION eduquest_migrator;
CREATE SCHEMA IF NOT EXISTS billing       AUTHORIZATION eduquest_migrator;
CREATE SCHEMA IF NOT EXISTS migration     AUTHORIZATION eduquest_migrator;
CREATE SCHEMA IF NOT EXISTS notifications AUTHORIZATION eduquest_migrator;

-- 3. Grant USAGE on all module schemas to runtime app role
GRANT USAGE ON SCHEMA
  outbox, identity, governance, core, access, billing, migration, notifications
TO eduquest_app;

-- 4. Standard operational schemas: runtime app gets SELECT, INSERT, UPDATE, DELETE (zero DDL)
ALTER DEFAULT PRIVILEGES FOR ROLE eduquest_migrator IN SCHEMA outbox, identity, core, access, billing, migration, notifications
  GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO eduquest_app;

ALTER DEFAULT PRIVILEGES FOR ROLE eduquest_migrator IN SCHEMA outbox, identity, core, access, billing, migration, notifications
  GRANT USAGE, SELECT ON SEQUENCES TO eduquest_app;

-- 5. Governance schema: strictly APPEND-ONLY (SELECT + INSERT only; UPDATE/DELETE/TRUNCATE forbidden)
ALTER DEFAULT PRIVILEGES FOR ROLE eduquest_migrator IN SCHEMA governance
  GRANT SELECT, INSERT ON TABLES TO eduquest_app;

ALTER DEFAULT PRIVILEGES FOR ROLE eduquest_migrator IN SCHEMA governance
  GRANT USAGE, SELECT ON SEQUENCES TO eduquest_app;
EOSQL

echo "[INIT] EduQuest PostgreSQL schemas and least-privilege roles initialized."
