#!/bin/sh
set -eu

psql -X -v ON_ERROR_STOP=1 -U postgres -d postgres \
  -v password="$REPLICATION_PASSWORD" <<'SQL'
SET password_encryption = 'scram-sha-256';
SELECT 'CREATE ROLE bobby_replication LOGIN REPLICATION'
WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bobby_replication') \gexec
SELECT format('ALTER ROLE bobby_replication PASSWORD %L', :'password') \gexec
SQL
