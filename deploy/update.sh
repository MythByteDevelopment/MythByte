#!/usr/bin/env bash
set -euo pipefail

APP_DIR="${MYTHBYTE_DIR:-/opt/mythbyte}"
UPDATER_ENV="${MYTHBYTE_UPDATER_ENV:-/etc/mythbyte/updater.env}"
REPOSITORY="MythByteDevelopment/MythByte"
IMAGE_PREFIX="ghcr.io/mythbytedevelopment/mythbyte-"
DATABASE="mythbyte"
DATABASE_USER="postgres"
VERSION_PATTERN='^[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.-]+)?$'

log() {
  printf '%s\n' "$*"
}

fail() {
  printf 'Error: %s\n' "$*" >&2
  exit 1
}

usage() {
  cat <<'USAGE'
Usage:
  update.sh           install the latest release if there is a new one (used by the timer)
  update.sh latest    unpin, and also retry a latest release that failed before
  update.sh vX.Y.Z    install this version and stay on it
USAGE
}

read_setting() {
  local file="$1" key="$2" value=""
  if [[ -r "$file" ]]; then
    value="$(sed -n "s/^${key}=//p" "$file" | tail -n 1 | tr -d '\r"')"
  fi
  printf '%s' "$value"
}

is_version() {
  [[ "$1" =~ $VERSION_PATTERN ]]
}

is_newer() {
  local candidate="$1" current="$2" newest
  [[ "$candidate" != "$current" ]] || return 1
  newest="$(printf '%s\n%s\n' "${candidate/-/\~}" "${current/-/\~}" | sort -V | tail -n 1)"
  [[ "$newest" == "${candidate/-/\~}" ]]
}

set_app_version() {
  if grep -q '^APP_VERSION=' .env; then
    sed -i "s/^APP_VERSION=.*/APP_VERSION=$1/" .env
  else
    printf '\nAPP_VERSION=%s\n' "$1" >> .env
  fi
}

has_failed() {
  [[ -f state/failed-versions ]] && grep -qxF "$1" state/failed-versions
}

mark_failed() {
  has_failed "$1" || printf '%s\n' "$1" >> state/failed-versions
}

clear_failed() {
  local remaining
  [[ -f state/failed-versions ]] || return 0
  remaining="$(grep -vxF "$1" state/failed-versions || true)"
  if [[ -n "$remaining" ]]; then
    printf '%s\n' "$remaining" > state/failed-versions
  else
    rm -f state/failed-versions
  fi
}

compose() {
  docker compose "$@" < /dev/null
}

load_services() {
  local services
  services="$(compose config --services)" || return 1
  mapfile -t APP_SERVICES < <(grep -vx 'db' <<< "$services")
  [[ ${#APP_SERVICES[@]} -gt 0 ]]
}

is_installed() {
  [[ -n "$(compose ps --all --quiet api)" ]]
}

running_version() {
  curl -fsS --max-time 5 "http://127.0.0.1:${API_PORT}/api/system/version" 2> /dev/null \
    | jq -r '.value.version // empty' 2> /dev/null || true
}

current_version() {
  local version
  version="$(read_setting .env APP_VERSION)"
  if ! is_version "$version"; then
    version="$(running_version)"
  fi
  if is_version "$version"; then
    printf '%s' "$version"
  fi
}

latest_release() {
  local response status tag
  response="$(
    {
      printf 'header = "Accept: application/vnd.github+json"\n'
      if [[ -n "$GITHUB_TOKEN" ]]; then
        printf 'header = "Authorization: Bearer %s"\n' "$GITHUB_TOKEN"
      fi
    } | curl -sS --max-time 30 --config - -w '\n%{http_code}' \
      "https://api.github.com/repos/${REPOSITORY}/releases/latest"
  )" || return 1
  status="${response##*$'\n'}"
  if [[ "$status" == "404" ]]; then
    return 0
  fi
  if [[ "$status" != "200" ]]; then
    log "GitHub answered with status $status." >&2
    return 1
  fi
  tag="$(jq -r '.tag_name // empty' <<< "${response%$'\n'*}")" || return 1
  if ! is_version "${tag#v}"; then
    log "The latest release has no version tag: $tag" >&2
    return 1
  fi
  printf '%s' "${tag#v}"
}

in_database() {
  docker compose exec -T db "$@"
}

backup_database() {
  local file="$1" exists
  exists="$(in_database psql -U "$DATABASE_USER" -d postgres -tAc "SELECT count(*) FROM pg_database WHERE datname = '${DATABASE}'" < /dev/null)" || return 1
  exists="$(tr -d '[:space:]' <<< "$exists")"
  if [[ "$exists" == "0" ]]; then
    BACKUP_FILE=""
    log "No database yet, skipping the backup."
    return 0
  fi
  [[ "$exists" == "1" ]] || return 1
  if ! in_database pg_dump -U "$DATABASE_USER" --format=custom "$DATABASE" < /dev/null > "backups/${file}.partial" \
    || [[ ! -s "backups/${file}.partial" ]]; then
    rm -f "backups/${file}.partial"
    return 1
  fi
  mv "backups/${file}.partial" "backups/${file}" || return 1
  BACKUP_FILE="$file"
  log "Database backed up to backups/${file}."
}

restore_database() {
  local file="backups/$1"
  [[ -s "$file" ]] || return 1
  in_database dropdb -U "$DATABASE_USER" --if-exists --force "$DATABASE" < /dev/null || return 1
  in_database createdb -U "$DATABASE_USER" "$DATABASE" < /dev/null || return 1
  in_database pg_restore -U "$DATABASE_USER" --exit-on-error --single-transaction -d "$DATABASE" < "$file" || return 1
  log "Database restored from $file."
}

remove_old_backups() {
  local name
  find backups -maxdepth 1 -type f -name '*.dump' -printf '%T@ %f\n' | sort -rn | tail -n "+$((BACKUPS_TO_KEEP + 1))" | cut -d' ' -f2- \
    | while IFS= read -r name; do
      rm -f "backups/$name"
    done
}

remove_old_images() {
  local target="$1" previous="$2" image
  docker image ls --format '{{.Repository}}:{{.Tag}}' | grep "^${IMAGE_PREFIX}" \
    | while IFS= read -r image; do
      case "${image##*:}" in
        "$target" | "$previous") ;;
        *) docker image rm "$image" > /dev/null 2>&1 || true ;;
      esac
    done || true
  docker image prune -f > /dev/null 2>&1 || true
}

wait_for_version() {
  local expected="$1" deadline=$((SECONDS + HEALTH_TIMEOUT_SECONDS))
  while [[ "$(running_version)" != "$expected" ]]; do
    if ((SECONDS >= deadline)); then
      log "The API did not report v$expected within $HEALTH_TIMEOUT_SECONDS seconds."
      return 1
    fi
    sleep 5
  done
}

gameserver_state() {
  local container
  container="$(compose ps --all --quiet gameserver)" || return 1
  [[ -n "$container" ]] || return 1
  docker inspect --format '{{.State.Status}} {{.RestartCount}}' "$container"
}

is_gameserver_stable() {
  local before after
  before="$(gameserver_state)" || return 1
  sleep 10
  after="$(gameserver_state)" || return 1
  if [[ "$before" != running* || "$before" != "$after" ]]; then
    log "The game server does not keep running."
    return 1
  fi
}

start_version() {
  set_app_version "$1" || return 1
  compose up -d || return 1
  wait_for_version "$1" || return 1
  is_gameserver_stable || return 1
}

write_progress() {
  printf 'TARGET=%s\nPREVIOUS=%s\nBACKUP=%s\nPIN=%s\n' "$1" "$2" "$3" "$4" > state/updating.tmp \
    && mv state/updating.tmp state/updating
}

roll_back() {
  local target="$1" previous="$2" backup="$3"
  compose stop "${APP_SERVICES[@]}" || return 1
  if [[ -n "$backup" ]]; then
    compose up -d --wait db || return 1
    restore_database "$backup" || return 1
  fi
  if [[ -z "$previous" ]]; then
    set_app_version latest || return 1
    rm -f state/updating
    log "There is no earlier version to go back to. The API and game server are stopped until the next release."
    return 0
  fi
  if ! start_version "$previous"; then
    log "v$previous does not start either, check: docker compose logs api gameserver"
    return 1
  fi
  rm -f state/updating
  log "Rolled back to v$previous. v$target is skipped from now on."
}

finish_update() {
  local target previous backup pin
  target="$(read_setting state/updating TARGET)"
  previous="$(read_setting state/updating PREVIOUS)"
  backup="$(read_setting state/updating BACKUP)"
  pin="$(read_setting state/updating PIN)"

  if ! has_failed "$target" && start_version "$target"; then
    if [[ "$pin" == "yes" ]]; then
      printf '%s\n' "$target" > state/pinned
    fi
    rm -f state/updating
    remove_old_backups
    remove_old_images "$target" "$previous"
    log "MythByte v$target is running."
    return 0
  fi

  mark_failed "$target"
  log "v$target failed, rolling back."
  roll_back "$target" "$previous" "$backup" || log "The rollback is not finished, the next run tries again."
  return 1
}

install_version() {
  local target="$1" previous="$2" pin="$3" file
  log "Installing v$target (now: ${previous:+v}${previous:-nothing})."

  compose up -d --wait db || return 1
  compose stop "${APP_SERVICES[@]}" || {
    compose start "${APP_SERVICES[@]}" || true
    return 1
  }

  file="${DATABASE}-${previous:-first}-$(date -u +%Y%m%dT%H%M%SZ).dump"
  if ! backup_database "$file" || ! write_progress "$target" "$previous" "$BACKUP_FILE" "$pin"; then
    log "The backup failed, v$target is not installed."
    if [[ -n "$previous" ]]; then
      compose start "${APP_SERVICES[@]}" || true
    fi
    return 1
  fi

  finish_update
}

pull_version() {
  APP_VERSION="$1" compose pull --quiet "${APP_SERVICES[@]}"
}

main() {
  local request="${1:-}" command target previous current pin="no"

  case "$request" in
    "" | latest) ;;
    -h | --help)
      usage
      exit 0
      ;;
    *)
      if [[ $# -ne 1 ]] || ! is_version "${request#v}"; then
        usage >&2
        exit 2
      fi
      pin="yes"
      ;;
  esac

  for command in docker curl jq flock; do
    command -v "$command" > /dev/null || fail "$command is not installed."
  done

  cd "$APP_DIR"
  [[ -f .env && -f docker-compose.yml ]] || fail "$APP_DIR needs a .env and a docker-compose.yml."

  mkdir -p state backups
  exec 9> state/update.lock
  if ! flock -n 9; then
    [[ -z "$request" ]] && exit 0
    fail "Another update is running, try again in a few minutes."
  fi
  chmod 700 backups

  API_PORT="$(read_setting .env API_PORT)"
  API_PORT="${API_PORT:-5390}"
  GITHUB_TOKEN="$(read_setting "$UPDATER_ENV" GITHUB_TOKEN)"
  BACKUPS_TO_KEEP="$(read_setting "$UPDATER_ENV" BACKUPS_TO_KEEP)"
  BACKUPS_TO_KEEP="${BACKUPS_TO_KEEP:-10}"
  HEALTH_TIMEOUT_SECONDS="$(read_setting "$UPDATER_ENV" HEALTH_TIMEOUT_SECONDS)"
  HEALTH_TIMEOUT_SECONDS="${HEALTH_TIMEOUT_SECONDS:-300}"
  [[ "$BACKUPS_TO_KEEP" =~ ^[1-9][0-9]*$ ]] || fail "BACKUPS_TO_KEEP must be 1 or more."
  [[ "$HEALTH_TIMEOUT_SECONDS" =~ ^[1-9][0-9]*$ ]] || fail "HEALTH_TIMEOUT_SECONDS must be 1 or more."
  BACKUP_FILE=""
  load_services || fail "docker compose cannot read docker-compose.yml and .env."

  if [[ -f state/updating ]]; then
    log "Finishing the update that was interrupted."
    finish_update || exit 1
  fi

  current="$(current_version)"

  if [[ "$pin" == "yes" ]]; then
    target="${request#v}"
  else
    if [[ "$request" == "latest" ]]; then
      rm -f state/pinned
    elif [[ -f state/pinned ]]; then
      exit 0
    fi
    target="$(latest_release)" || fail "Could not get the latest release from GitHub."
    if [[ -z "$target" ]]; then
      log "There is no published release yet."
      exit 0
    fi
  fi

  if [[ "$current" == "$target" ]] && is_installed; then
    set_app_version "$target"
    if [[ "$pin" == "yes" ]]; then
      printf '%s\n' "$target" > state/pinned
      log "v$target is already running and is now pinned."
    elif [[ "$request" == "latest" ]]; then
      log "v$target is already running."
    fi
    exit 0
  fi

  if [[ "$pin" == "no" && -n "$current" ]] && is_newer "$current" "$target"; then
    if [[ "$request" == "latest" ]]; then
      log "v$current is newer than the latest release v$target, so it stays until a newer release."
    fi
    exit 0
  fi

  if [[ -z "$request" ]] && has_failed "$target"; then
    exit 0
  fi

  if ! pull_version "$target"; then
    [[ -z "$request" ]] || fail "The images of v$target cannot be downloaded."
    log "The images of v$target cannot be downloaded yet, trying again on the next run."
    exit 0
  fi

  clear_failed "$target"
  if [[ "$pin" == "yes" && -n "$current" ]] && is_newer "$current" "$target"; then
    log "v$target is older than v$current: the database is not changed back."
  fi

  previous="$current"
  if [[ "$previous" == "$target" ]]; then
    previous=""
  fi
  install_version "$target" "$previous" "$pin" || exit 1
}

if [[ "${BASH_SOURCE[0]}" == "$0" ]]; then
  main "$@"
fi
