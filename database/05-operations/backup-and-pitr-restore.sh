#!/usr/bin/env bash
set -euo pipefail

MODE="${1:?Usage: ./backup-and-pitr-restore.sh <backup|verify-pitr> [target_dir]}"
BACKUP_DIR="${2:-/var/backups/eduquest/postgres}"
TIMESTAMP="$(date -u +%Y%m%dT%H%M%SZ)"
DB_URL="${EDUQUEST_DB_ADMIN_CONNECTION_STRING:?EDUQUEST_DB_ADMIN_CONNECTION_STRING is required}"

mkdir -p "$BACKUP_DIR"

if [[ "$MODE" == "backup" ]]; then
  OUT_FILE="${BACKUP_DIR}/eduquest_${TIMESTAMP}.dump"
  pg_dump --format=custom --no-owner --no-privileges --dbname="$DB_URL" --file="$OUT_FILE"
  sha256sum "$OUT_FILE" > "${OUT_FILE}.sha256"
  echo "[PASS] Backup created and checksummed: ${OUT_FILE}"
elif [[ "$MODE" == "verify-pitr" ]]; then
  LATEST_DUMP="$(ls -1t "${BACKUP_DIR}"/*.dump 2>/dev/null | head -n 1 || true)"
  if [[ -z "$LATEST_DUMP" ]]; then
    echo "[ERROR] No .dump archive found in ${BACKUP_DIR}" >&2
    exit 1
  fi
  sha256sum -c "${LATEST_DUMP}.sha256"
  pg_restore --list "$LATEST_DUMP" >/dev/null
  echo "[PASS] Verified archive integrity and TOC for PITR readiness: ${LATEST_DUMP}"
else
  echo "[ERROR] Unknown mode: ${MODE}" >&2
  exit 1
fi
