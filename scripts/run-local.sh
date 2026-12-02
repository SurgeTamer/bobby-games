#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
if [ ! -f .env ] || [ ! -f .local/keys/private.pem ]; then
  echo 'Сначала выполните: sh scripts/setup-local.sh' >&2
  exit 1
fi
set -a
. ./.env
set +a

export Jwt__PublicKeyPath="$PWD/.local/keys/public.pem"
export RabbitMq__Uri="amqp://$RABBIT_USER:$RABBIT_PASSWORD@localhost:5672/"
database_hosts='Host=127.0.0.1:5432,127.0.0.1:5433;Target Session Attributes=read-write;Host Recheck Seconds=2'

ASPNETCORE_URLS=http://localhost:5101 \
Jwt__PrivateKeyPath="$PWD/.local/keys/private.pem" \
ConnectionStrings__Database="$database_hosts;Database=identity;Username=identity;Password=$IDENTITY_DB_PASSWORD" \
Seed__AdminEmail="$ADMIN_EMAIL" Seed__AdminPassword="$ADMIN_PASSWORD" \
dotnet run --project backend/Services/Identity --no-launch-profile &
identity_pid=$!

ASPNETCORE_URLS=http://localhost:5102 \
ConnectionStrings__Database="$database_hosts;Database=catalog;Username=catalog;Password=$CATALOG_DB_PASSWORD" \
dotnet run --project backend/Services/Catalog --no-launch-profile &
catalog_pid=$!

ASPNETCORE_URLS=http://localhost:5103 \
ConnectionStrings__Database="$database_hosts;Database=basket;Username=basket;Password=$BASKET_DB_PASSWORD" \
Services__Catalog=http://localhost:5102 \
dotnet run --project backend/Services/Basket --no-launch-profile &
basket_pid=$!

ASPNETCORE_URLS=http://localhost:5104 \
ConnectionStrings__Database="$database_hosts;Database=ordering;Username=ordering;Password=$ORDERING_DB_PASSWORD" \
dotnet run --project backend/Services/Ordering --no-launch-profile &
ordering_pid=$!

trap 'kill "$identity_pid" "$catalog_pid" "$basket_pid" "$ordering_pid" 2>/dev/null || true' EXIT INT TERM
wait
