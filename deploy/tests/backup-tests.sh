#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
WORK="$(mktemp -d)"
export COMPOSE_PROJECT_NAME="mythbyte-backup-test"

source "$ROOT/update.sh"

clean_up() {
  docker compose down --volumes > /dev/null 2>&1 || true
  rm -rf "$WORK"
}

query() {
  in_database psql -U "$DATABASE_USER" -d "$1" -v ON_ERROR_STOP=1 -qtAc "$2" < /dev/null
}

expect() {
  local description="$1" expected="$2" actual="$3"
  if [[ "$actual" != "$expected" ]]; then
    printf 'FAIL %s: expected "%s", got "%s"\n' "$description" "$expected" "$actual"
    exit 1
  fi
  printf 'PASS %s\n' "$description"
}

cp "$ROOT/docker-compose.yml" "$WORK/"
printf 'DB_PASSWORD=backup-test\nJWT_KEY=backup-test\n' > "$WORK/.env"
mkdir "$WORK/backups"
cd "$WORK"
trap clean_up EXIT

compose up -d --wait db

BACKUP_FILE="unset"
backup_database first.dump
expect "no database gives no backup" "" "$BACKUP_FILE"

query postgres "CREATE DATABASE ${DATABASE}"
query "$DATABASE" 'CREATE TABLE "Users" ("Username" text NOT NULL, "NormalizedUsername" text GENERATED ALWAYS AS (lower("Username")) STORED)'
query "$DATABASE" 'CREATE UNIQUE INDEX "IX_Users" ON "Users" ("NormalizedUsername")'
query "$DATABASE" "INSERT INTO \"Users\" VALUES ('Mira'), ('Zoë')"

backup_database before.dump
expect "backup is made" "before.dump" "$BACKUP_FILE"

query "$DATABASE" 'DROP TABLE "Users"'
query "$DATABASE" 'CREATE TABLE "FailedMigration" ("Id" integer)'

restore_database "$BACKUP_FILE"
expect "rows are back" "Mira,Zoë" "$(query "$DATABASE" 'SELECT string_agg("Username", $$,$$ ORDER BY "Username") FROM "Users"')"
expect "changes after the backup are gone" "0" "$(query "$DATABASE" "SELECT count(*) FROM pg_tables WHERE tablename = 'FailedMigration'")"
if query "$DATABASE" "INSERT INTO \"Users\" VALUES ('MIRA')" 2> /dev/null; then
  expect "unique index is back" "rejected" "accepted"
fi
expect "unique index is back" "2" "$(query "$DATABASE" 'SELECT count(*) FROM "Users"')"
