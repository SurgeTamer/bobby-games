#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
mkdir -p .local/keys
if [ ! -f .local/keys/private.pem ]; then
  openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 -out .local/keys/private.pem
  openssl rsa -in .local/keys/private.pem -pubout -out .local/keys/public.pem
  chmod 600 .local/keys/private.pem
fi
if [ ! -f .env ]; then
  umask 077
  cat > .env <<EOF
POSTGRES_PASSWORD=$(openssl rand -hex 24)
REPLICATION_PASSWORD=$(openssl rand -hex 24)
IDENTITY_DB_PASSWORD=$(openssl rand -hex 24)
CATALOG_DB_PASSWORD=$(openssl rand -hex 24)
BASKET_DB_PASSWORD=$(openssl rand -hex 24)
ORDERING_DB_PASSWORD=$(openssl rand -hex 24)
RABBIT_USER=bobby
RABBIT_PASSWORD=$(openssl rand -hex 24)
ADMIN_EMAIL=admin@bobby.games
ADMIN_PASSWORD=$(openssl rand -hex 16)
EOF
fi
if ! grep -q '^REPLICATION_PASSWORD=.' .env; then
  printf '\nREPLICATION_PASSWORD=%s\n' "$(openssl rand -hex 24)" >> .env
fi
echo 'Созданы .env и .local/keys. Пароль администратора находится в .env.'
