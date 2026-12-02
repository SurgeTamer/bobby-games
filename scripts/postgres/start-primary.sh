#!/bin/sh
set -eu

if [ -f /var/lib/postgresql/failover/primary-disabled ]; then
  echo 'Original primary is disabled after PostgreSQL failover.'
  exit 0
fi

exec docker-entrypoint.sh "$@"
