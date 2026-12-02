#!/bin/sh
set -eu
cd "$(dirname "$0")/.."

replica_sql() {
  docker compose exec -T postgres-replica psql -XAt -v ON_ERROR_STOP=1 -U postgres -d postgres -c "$1"
}

if [ "$(replica_sql 'SELECT CASE WHEN pg_is_in_recovery() THEN NOT pg_is_wal_replay_paused() ELSE true END')" != t ]; then
  echo 'Реплика недоступна или воспроизведение WAL приостановлено.' >&2
  exit 1
fi

# Fence the old primary before promoting the replica. The marker survives container recreation.
docker compose exec -T postgres-replica touch /var/lib/postgresql/failover/primary-disabled
docker compose stop postgres
if [ -n "$(docker compose ps -q --status running postgres)" ]; then
  echo 'Не удалось остановить основной PostgreSQL. Переключение прервано.' >&2
  exit 1
fi

if [ "$(replica_sql 'SELECT CASE WHEN pg_is_in_recovery() THEN pg_promote(true, 30) ELSE true END')" != t ]; then
  echo 'PostgreSQL не подтвердил переключение. Проверьте журнал реплики.' >&2
  exit 1
fi

echo 'postgres-replica принимает запись. Приложения переподключатся автоматически.'
