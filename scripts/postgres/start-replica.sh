#!/bin/sh
set -eu

passfile=/var/lib/postgresql/data/replication.pgpass
umask 077
printf 'postgres:5432:replication:bobby_replication:%s\n' "$REPLICATION_PASSWORD" > "$passfile"
chown postgres:postgres "$passfile"
chmod 600 "$passfile"

if [ ! -s "$PGDATA/PG_VERSION" ]; then
  if [ -f /var/lib/postgresql/failover/primary-disabled ]; then
    echo 'Replica data is missing after failover. Restore the promoted node from backup.' >&2
    exit 1
  fi

  staging="$PGDATA.bootstrap"
  rm -rf "$staging"
  install -d -m 700 -o postgres -g postgres "$staging"
  until gosu postgres pg_basebackup -D "$staging" -R -X stream -w \
    -d "host=postgres user=bobby_replication passfile=$passfile connect_timeout=3"; do
    sleep 3
  done
  mv "$staging" "$PGDATA"
fi

exec docker-entrypoint.sh postgres
