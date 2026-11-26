#!/usr/bin/env bash
set -euo pipefail

COMPOSE_FILE="${1:?Usage: deploy-api.sh <compose-file> <api-digest-ref> <migrator-digest-ref> <state-dir> [expected-short-sha]}"
NEW_API_REF="${2:?Missing API_IMAGE_REF}"
NEW_MIGRATOR_REF="${3:?Missing MIGRATOR_IMAGE_REF}"
STATE_DIR="${4:-/var/lib/eduquest/deploy}"
EXPECTED_SHORT_SHA="${5:-}"

mkdir -p "$STATE_DIR/backups"
PREV_REF_FILE="$STATE_DIR/current_api_ref"
PREV_API_REF=""
if [[ -f "$PREV_REF_FILE" ]]; then
  PREV_API_REF="$(cat "$PREV_REF_FILE")"
fi

echo "[1/5] Pulling immutable digests..."
docker pull "$NEW_MIGRATOR_REF"
docker pull "$NEW_API_REF"

echo "[2/5] Capturing pre-deploy PostgreSQL snapshot..."
BACKUP_FILE="$STATE_DIR/backups/eduquest_$(date -u +%Y%m%dT%H%M%SZ).dump"
docker compose -f "$COMPOSE_FILE" exec -T postgres \
  sh -c 'pg_dump -U "$POSTGRES_USER" -d "$POSTGRES_DB" -Fc' > "$BACKUP_FILE"
ls -lh "$BACKUP_FILE"

echo "[3/5] Running immutable EF Core migration bundle..."
API_IMAGE_REF="$NEW_API_REF" MIGRATOR_IMAGE_REF="$NEW_MIGRATOR_REF" \
  docker compose -f "$COMPOSE_FILE" --profile migrate run --rm migrator

echo "[4/5] Deploying EduQuest.Api -> $NEW_API_REF"
API_IMAGE_REF="$NEW_API_REF" MIGRATOR_IMAGE_REF="$NEW_MIGRATOR_REF" \
  docker compose -f "$COMPOSE_FILE" up -d --no-deps --remove-orphans api

echo "[5/5] Verifying /health/live (version + SHA), /health/ready, and Zero-Trust edge guard..."
READY=0
LIVE_PAYLOAD=""
for attempt in $(seq 1 15); do
  if LIVE_PAYLOAD="$(curl -fsS --max-time 3 http://127.0.0.1:8080/health/live 2>/dev/null)" \
     && curl -fsS --max-time 3 http://127.0.0.1:8080/health/ready >/dev/null 2>&1; then
    READY=1
    break
  fi
  echo "Waiting for API readiness ($attempt/15)..."
  sleep 2
done

# Optional strict commit SHA parity assertion
if [[ "$READY" -eq 1 && -n "$EXPECTED_SHORT_SHA" ]]; then
  if ! printf '%s' "$LIVE_PAYLOAD" | grep -qi "\"commitSha\":\"${EXPECTED_SHORT_SHA}\""; then
    echo "[ERROR] Deployed /health/live commitSha mismatch! Expected '${EXPECTED_SHORT_SHA}', got: ${LIVE_PAYLOAD}" >&2
    READY=0
  fi
fi

if [[ "$READY" -ne 1 ]]; then
  echo "[ERROR] New API digest failed readiness or version verification!" >&2
  docker compose -f "$COMPOSE_FILE" logs --tail=80 api >&2 || true

  if [[ -n "$PREV_API_REF" ]]; then
    echo "[ROLLBACK] Reverting api container to previous verified digest: $PREV_API_REF" >&2
    API_IMAGE_REF="$PREV_API_REF" MIGRATOR_IMAGE_REF="$NEW_MIGRATOR_REF" \
      docker compose -f "$COMPOSE_FILE" up -d --no-deps api
    sleep 3
    curl -fsS --max-time 5 http://127.0.0.1:8080/health/ready >/dev/null \
      && echo "[ROLLBACK] Previous digest verified Ready." >&2 \
      || echo "[CRITICAL] Rollback readiness probe failed — investigate immediately!" >&2
  fi
  exit 1
fi

echo "[VERIFIED] Live health metadata: ${LIVE_PAYLOAD}"

# Verify unauthenticated request to non-health route is blocked by CloudflareRealIpAndJwtMiddleware (401)
HTTP_CODE="$(curl -s -o /dev/null -w "%{http_code}" http://127.0.0.1:8080/api/v1/sessions/current || true)"
if [[ "$HTTP_CODE" != "401" ]]; then
  echo "[WARNING] Expected 401 on unauthenticated probe, received HTTP $HTTP_CODE (check Cloudflare JWT config)." >&2
fi

printf '%s\n' "$NEW_API_REF" > "$PREV_REF_FILE"
echo "[SUCCESS] Deployed and verified $NEW_API_REF (backup: $BACKUP_FILE)"
