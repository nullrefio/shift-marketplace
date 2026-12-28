#!/usr/bin/env bash
# Runs on the server, from the deploy folder. deploy.ps1 calls it; you can also run it by hand.
set -euo pipefail
cd "$(dirname "$0")"

docker compose version >/dev/null 2>&1 || { echo "Docker with the compose plugin is required (and this user must be allowed to run it)."; exit 1; }

# Secrets are generated on the first run and stay on the server.
if [ ! -f .env ]; then
  (umask 077; printf 'POSTGRES_PASSWORD=%s\nJWT_SIGNING_KEY=%s\n' "$(openssl rand -hex 24)" "$(openssl rand -hex 32)" > .env)
  echo "Created .env with new secrets."
fi

dc() { docker compose --env-file .env --env-file site.env "$@"; }
up() { dc up -d --build --force-recreate --remove-orphans; }
seed() { dc --profile demo run --rm --build seed; }
# Removes the database only; the HTTPS certificates are kept.
drop_database() {
  dc --profile demo down --remove-orphans
  docker volume ls -q --filter "label=com.docker.compose.project=${PROJECT_NAME:-shiftmarketplace}" \
    --filter "label=com.docker.compose.volume=pgdata" | xargs -r docker volume rm
}

case "${1:-up}" in
  up)     up; dc ps ;;
  seed)   seed ;;
  reset)  drop_database; up; seed ;;
  status) dc ps ;;
  logs)   dc logs --tail 100 ;;
  *)      echo "Unknown action: $1"; exit 1 ;;
esac
