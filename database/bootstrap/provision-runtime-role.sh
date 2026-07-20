#!/bin/sh
set -eu

: "${PGHOST:?PGHOST is required}"
: "${PGDATABASE:?PGDATABASE is required}"
: "${PGUSER:?PGUSER is required}"
: "${PGPASSWORD:?PGPASSWORD is required}"
: "${POUPA_RUNTIME_DB_USER:?POUPA_RUNTIME_DB_USER is required}"
: "${POUPA_RUNTIME_DB_PASSWORD:?POUPA_RUNTIME_DB_PASSWORD is required}"

psql --no-psqlrc --set=ON_ERROR_STOP=1 \
  --set=runtime_role="$POUPA_RUNTIME_DB_USER" \
  --set=runtime_password="$POUPA_RUNTIME_DB_PASSWORD" <<'SQL'
SELECT format('CREATE ROLE %I LOGIN PASSWORD %L', :'runtime_role', :'runtime_password')
WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = :'runtime_role')
\gexec
SELECT format(
  'ALTER ROLE %I LOGIN PASSWORD %L NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION',
  :'runtime_role',
  :'runtime_password')
\gexec
SQL
