#!/usr/bin/env bash
set -uo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

mkdir "$WORK/bin"
cp "$ROOT"/tests/stubs/* "$WORK/bin/"
chmod +x "$WORK"/bin/*
export PATH="$WORK/bin:$PATH"

passed=0
failed=0

begin() {
  name="$1"
  problems=0
  export STUB_DIR="$WORK/$name/stub" MYTHBYTE_DIR="$WORK/$name/app" MYTHBYTE_UPDATER_ENV="$WORK/$name/updater.env"
  mkdir -p "$STUB_DIR" "$MYTHBYTE_DIR"
  cp "$ROOT/docker-compose.yml" "$MYTHBYTE_DIR/"
  printf 'APP_VERSION=latest\nDB_PASSWORD=secret\nAPI_PORT=5390\n' > "$MYTHBYTE_DIR/.env"
  printf 'GITHUB_TOKEN=\nBACKUPS_TO_KEEP=2\nHEALTH_TIMEOUT_SECONDS=1\n' > "$MYTHBYTE_UPDATER_ENV"
  touch "$STUB_DIR/calls"
}

installed() {
  sed -i "s/^APP_VERSION=.*/APP_VERSION=$1/" "$MYTHBYTE_DIR/.env"
  echo "$1" > "$STUB_DIR/installed"
  echo "$1" > "$STUB_DIR/running"
  echo "data of $1" > "$STUB_DIR/database"
}

release() {
  echo "$1" > "$STUB_DIR/latest"
}

update() {
  : > "$STUB_DIR/calls"
  output="$(bash "$ROOT/update.sh" "$@" 2>&1)"
  code=$?
}

check() {
  local description="$1"
  shift
  if ! "$@"; then
    printf '  not ok: %s\n' "$description"
    problems=$((problems + 1))
  fi
}

finish() {
  if ((problems == 0)); then
    printf 'PASS %s\n' "$name"
    passed=$((passed + 1))
  else
    printf 'FAIL %s\n%s\n' "$name" "$output"
    failed=$((failed + 1))
  fi
}

exits() { [[ "$code" -eq "$1" ]]; }
runs() { [[ "$(cat "$STUB_DIR/running" 2> /dev/null)" == "$1" ]]; }
is_down() { [[ ! -f "$STUB_DIR/running" ]]; }
configured() { grep -qx "APP_VERSION=$1" "$MYTHBYTE_DIR/.env"; }
called() { grep -q -- "$1" "$STUB_DIR/calls"; }
not_called() { ! called "$1"; }
says() { [[ "$output" == *"$1"* ]]; }
is_quiet() { [[ -z "$output" ]]; }
restored() { [[ "$(cat "$STUB_DIR/restored" 2> /dev/null)" == "$1" ]]; }
leaves_no_partial_backup() { [[ -z "$(find "$MYTHBYTE_DIR/backups" -name '*.partial')" ]]; }
failed_before() { grep -qx "$1" "$MYTHBYTE_DIR/state/failed-versions" 2> /dev/null; }
not_failed_before() { ! failed_before "$1"; }
pinned_to() { [[ "$(cat "$MYTHBYTE_DIR/state/pinned" 2> /dev/null)" == "$1" ]]; }
not_pinned() { [[ ! -f "$MYTHBYTE_DIR/state/pinned" ]]; }
is_settled() { [[ ! -f "$MYTHBYTE_DIR/state/updating" ]]; }
is_unsettled() { [[ -f "$MYTHBYTE_DIR/state/updating" ]]; }
backup_count() { [[ "$(find "$MYTHBYTE_DIR/backups" -name '*.dump' | wc -l)" -eq "$1" ]]; }

begin first_install
release 1.0.0
update
check "exits 0" exits 0
check "runs the release" runs 1.0.0
check "writes the version" configured 1.0.0
check "makes no backup" backup_count 0
finish

begin first_install_fails
release 1.0.0
echo 1.0.0 > "$STUB_DIR/broken"
update
check "exits 1" exits 1
check "stops the services" is_down
check "resets the version" configured latest
check "remembers the failure" failed_before 1.0.0
release 1.0.1
update
check "installs the next release" runs 1.0.1
finish

begin nothing_new
installed 1.0.0
release 1.0.0
update
check "exits 0" exits 0
check "says nothing" is_quiet
check "pulls nothing" not_called "compose pull"
finish

begin latest_tag_already_running
installed 1.0.0
sed -i 's/^APP_VERSION=.*/APP_VERSION=latest/' "$MYTHBYTE_DIR/.env"
release 1.0.0
update
check "writes the running version" configured 1.0.0
check "does not restart" not_called "compose stop"
finish

begin no_release_yet
update
check "exits 0" exits 0
check "says so" says "no published release"
finish

begin github_down
installed 1.0.0
touch "$STUB_DIR/github-down"
update
check "exits 1" exits 1
check "keeps running" runs 1.0.0
finish

begin github_token
installed 1.0.0
release 1.0.0
echo "GITHUB_TOKEN=token-value" >> "$MYTHBYTE_UPDATER_ENV"
update
check "sends the token" grep -q "Bearer token-value" "$STUB_DIR/github-request"
finish

begin good_release
installed 1.0.0
release 1.1.0
printf 'ghcr.io/mythbytedevelopment/mythbyte-api:%s\n' 0.9.0 1.0.0 1.1.0 > "$STUB_DIR/images"
update
check "exits 0" exits 0
check "runs the release" runs 1.1.0
check "makes a backup" backup_count 1
check "backs up the old data" grep -rqx "data of 1.0.0" "$MYTHBYTE_DIR/backups"
check "removes the oldest image" called "image rm ghcr.io/mythbytedevelopment/mythbyte-api:0.9.0"
check "keeps the previous image" not_called "image rm ghcr.io/mythbytedevelopment/mythbyte-api:1.0.0"
check "is settled" is_settled
finish

begin images_not_published_yet
installed 1.0.0
release 1.1.0
echo 1.1.0 > "$STUB_DIR/missing-images"
update
check "exits 0" exits 0
check "keeps running" runs 1.0.0
check "does not stop anything" not_called "compose stop"
check "is not a failed version" not_failed_before 1.1.0
rm "$STUB_DIR/missing-images"
update
check "installs it later" runs 1.1.0
finish

begin broken_release
installed 1.0.0
release 1.1.0
echo 1.1.0 > "$STUB_DIR/broken"
update
check "exits 1" exits 1
check "runs the previous version" runs 1.0.0
check "writes the previous version" configured 1.0.0
check "restores the database" restored "data of 1.0.0"
check "remembers the failure" failed_before 1.1.0
check "is settled" is_settled
update
check "skips it next time" is_quiet
check "exits 0 next time" exits 0
check "does not pull it again" not_called "compose pull"
release 1.1.1
update
check "installs the next release" runs 1.1.1
finish

begin crashing_gameserver
installed 1.0.0
release 1.1.0
echo 1.1.0 > "$STUB_DIR/crashing-gameserver"
update
check "exits 1" exits 1
check "runs the previous version" runs 1.0.0
check "remembers the failure" failed_before 1.1.0
finish

begin backup_fails
installed 1.0.0
release 1.1.0
touch "$STUB_DIR/backup-fails"
update
check "exits 1" exits 1
check "keeps the version" configured 1.0.0
check "starts again" runs 1.0.0
check "is not a failed version" not_failed_before 1.1.0
check "keeps no broken backup" backup_count 0
check "removes the partial file" leaves_no_partial_backup
finish

begin restore_fails_once
installed 1.0.0
release 1.1.0
echo 1.1.0 > "$STUB_DIR/broken"
touch "$STUB_DIR/restore-fails"
update
check "exits 1" exits 1
check "stays down" is_down
check "is unsettled" is_unsettled
rm "$STUB_DIR/restore-fails"
update
check "finishes the rollback" runs 1.0.0
check "restores the database" restored "data of 1.0.0"
check "is settled" is_settled
finish

begin power_loss_during_update
installed 1.0.0
release 1.1.0
touch "$STUB_DIR/power-loss"
update
check "is unsettled" is_unsettled
update
check "finishes the update" runs 1.1.0
check "is settled" is_settled
check "made one backup" backup_count 1
finish

begin pin_older_version
installed 1.1.0
release 1.1.0
update v1.0.0
check "exits 0" exits 0
check "runs the pinned version" runs 1.0.0
check "is pinned" pinned_to 1.0.0
check "warns about the database" says "the database is not changed back"
release 1.2.0
update
check "the timer keeps the pin" runs 1.0.0
check "the timer says nothing" is_quiet
update latest
check "unpins" not_pinned
check "installs the latest" runs 1.2.0
finish

begin pin_running_version
installed 1.0.0
release 1.1.0
update v1.0.0
check "is pinned" pinned_to 1.0.0
check "does not restart" not_called "compose stop"
finish

begin pin_fails
installed 1.0.0
release 1.0.0
echo 0.9.0 > "$STUB_DIR/broken"
update v0.9.0
check "exits 1" exits 1
check "is not pinned" not_pinned
check "runs the previous version" runs 1.0.0
finish

begin pin_unknown_version
installed 1.0.0
echo 9.9.9 > "$STUB_DIR/missing-images"
update v9.9.9
check "exits 1" exits 1
check "is not pinned" not_pinned
check "keeps running" runs 1.0.0
finish

begin latest_retries_failed_version
installed 1.0.0
release 1.1.0
echo 1.1.0 > "$STUB_DIR/broken"
update
rm "$STUB_DIR/broken"
update latest
check "exits 0" exits 0
check "runs the release" runs 1.1.0
check "forgets the failure" not_failed_before 1.1.0
finish

begin never_downgrades_by_itself
installed 1.1.0-beta.1
release 1.0.0
update
check "the timer keeps it" runs 1.1.0-beta.1
update latest
check "unpinning keeps it" runs 1.1.0-beta.1
release 1.1.0
update
check "installs the final release" runs 1.1.0
finish

begin old_backups_are_removed
installed 1.0.0
for version in 1.0.1 1.0.2 1.0.3; do
  release "$version"
  update
  /bin/sleep 1
done
check "keeps two backups" backup_count 2
finish

begin only_one_at_a_time
installed 1.0.0
release 1.1.0
mkdir -p "$MYTHBYTE_DIR/state"
exec 8> "$MYTHBYTE_DIR/state/update.lock"
flock 8
update
check "the timer stops quietly" is_quiet
check "the timer exits 0" exits 0
update latest
check "a manual run fails" exits 1
exec 8>&-
check "keeps running" runs 1.0.0
finish

begin wrong_argument
update 'v1.0'
check "exits 2" exits 2
check "shows the usage" says "Usage"
finish

printf '\n%s passed, %s failed\n' "$passed" "$failed"
((failed == 0))
