#!/usr/bin/env bash
set -euo pipefail

if [[ -z "${EDUQUEST_TEST_POSTGRES_ADMIN_CONNECTION_STRING:-}" ]]; then
  printf "Enter PostgreSQL superuser (postgres) password and press Enter: " >/dev/tty
  IFS= read -r -s PG_ADMIN_PW </dev/tty
  printf "\n" >/dev/tty
  PG_ADMIN_PW="${PG_ADMIN_PW%$'\r'}"

  if ! PGPASSWORD="${PG_ADMIN_PW}" psql -h localhost -p 5432 -U postgres -d postgres -tAc "SELECT 1;" >/dev/null 2>&1; then
    echo "[ERROR] Authentication failed for PostgreSQL user postgres. Verify the password and retry." >&2
    unset PG_ADMIN_PW
    exit 1
  fi

  SQ="'"
  ESCAPED_PW="${PG_ADMIN_PW//$SQ/$SQ$SQ}"
  export EDUQUEST_TEST_POSTGRES_ADMIN_CONNECTION_STRING="Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=${SQ}${ESCAPED_PW}${SQ}"
  unset PG_ADMIN_PW ESCAPED_PW SQ
fi

set +e
dotnet test apps/api/tests/EduQuest.Integration.Tests/EduQuest.Integration.Tests.csproj -c Release -v minimal --logger "console;verbosity=normal" 2>&1 | tee Runtime.md
EXIT_CODE=${PIPESTATUS[0]}
set -e

unset EDUQUEST_TEST_POSTGRES_ADMIN_CONNECTION_STRING
exit "${EXIT_CODE}"
