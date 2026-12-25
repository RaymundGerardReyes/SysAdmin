#!/usr/bin/env bash
set -euo pipefail

PROJECT="apps/api/tests/EduQuest.Integration.Tests/EduQuest.Integration.Tests.csproj"

# Auto-load encrypted .env via dotenvx when no admin test connection is exported yet.
if [[ -z "${EDUQUEST_TEST_POSTGRES_ADMIN_CONNECTION_STRING:-}" ]] \
   && [[ -z "${EDUQUEST_IT_DOTENVX_LOADED:-}" ]] \
   && [[ -f ".env" ]] \
   && command -v dotenvx >/dev/null 2>&1; then
  exec env EDUQUEST_IT_DOTENVX_LOADED=1 dotenvx run -f .env -- bash "$0" "$@"
fi

if [[ -n "${EDUQUEST_TEST_POSTGRES_ADMIN_CONNECTION_STRING:-}" ]]; then
  if printf '%s' "$EDUQUEST_TEST_POSTGRES_ADMIN_CONNECTION_STRING" | grep -qiE '(^|;)[[:space:]]*(Username|User Id|User)[[:space:]]*=[[:space:]]*eduquest_app([[:space:]]*;|$)'; then
    cat >&2 <<'EOF'
[ERROR] EDUQUEST_TEST_POSTGRES_ADMIN_CONNECTION_STRING is configured with the least-privilege role 'eduquest_app'.
        'eduquest_app' intentionally lacks CREATEDB/superuser privileges (42501) and cannot create ephemeral eduquest_it_* test databases.

Fix (keep ConnectionStrings__EduQuestDb on 'eduquest_app', and set the test admin var to 'postgres'):
  dotenvx set EDUQUEST_TEST_POSTGRES_ADMIN_CONNECTION_STRING "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=<your_postgres_password>" -f .env
  bash scripts/run-integration-tests.sh
EOF
    exit 1
  fi
  echo "[INFO] Using EDUQUEST_TEST_POSTGRES_ADMIN_CONNECTION_STRING (no-Docker ephemeral eduquest_it_* DB)."
elif command -v docker >/dev/null 2>&1 && docker info >/dev/null 2>&1; then
  echo "[INFO] Docker daemon is running; using Testcontainers (postgres:17-alpine)."
else
  cat >&2 <<'EOF'
[ERROR] Cannot run PostgreSQL integration tests: EDUQUEST_TEST_POSTGRES_ADMIN_CONNECTION_STRING is not set (in shell or .env) and Docker Desktop is not running.

Recommended (No-Docker, one-time encrypted .env setup):
  dotenvx set EDUQUEST_TEST_POSTGRES_ADMIN_CONNECTION_STRING "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=<your_postgres_password>" -f .env
  bash scripts/run-integration-tests.sh

Or run no-Docker unit tests only:
  dotnet test apps/api/tests/EduQuest.Integration.Tests/EduQuest.Integration.Tests.csproj -c Release \
    --filter "FullyQualifiedName~UnitTests|FullyQualifiedName~NoticeSenderTests|FullyQualifiedName~RetentionOptionsTests"
EOF
  exit 1
fi

dotnet build "$PROJECT" -c Release --verbosity minimal
dotnet test "$PROJECT" -c Release --no-build --verbosity minimal "$@"
