#!/bin/sh
set -eu

for service in identity catalog basket ordering; do
  case "$service" in
    identity) password="$IDENTITY_DB_PASSWORD" ;;
    catalog) password="$CATALOG_DB_PASSWORD" ;;
    basket) password="$BASKET_DB_PASSWORD" ;;
    ordering) password="$ORDERING_DB_PASSWORD" ;;
  esac
  psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname postgres \
    -v service="$service" -v password="$password" <<'SQL'
SELECT format('CREATE ROLE %I LOGIN PASSWORD %L', :'service', :'password') \gexec
SELECT format('CREATE DATABASE %I OWNER %I', :'service', :'service') \gexec
SQL
done

sh /opt/bobby/init-replication.sh
