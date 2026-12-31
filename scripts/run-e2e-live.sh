#!/usr/bin/env bash
# Runs the live browser cases against a temporary database, a separate API and web app, and a fake Zoho.
# It never uses the normal database or ports, and never contacts Zoho.
#
#   bash scripts/run-e2e-live.sh                 build, then run every case
#   E2E_SKIP_BUILD=1 bash scripts/run-e2e-live.sh -g E17    reuse the last build, run one case
#   E2E_REPEAT=3 bash scripts/run-e2e-live.sh    run every case three times
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/.."

ROOT="$(pwd)"
API_DIR="$ROOT/apps/api/src/EduQuest.Api"
API_DLL="$API_DIR/bin/Release/net10.0/EduQuest.Api.dll"
WEB_DIR="$ROOT/apps/web"
API_PORT="${E2E_API_PORT:-18085}"
WEB_PORT="${E2E_WEB_PORT:-13000}"
ZOHO_PORT="${E2E_ZOHO_PORT:-19100}"
DB="eduquest_e2e_$(date +%s)_$$"
LOGS="$WEB_DIR/test-results/live-logs"
PIDS=()
DB_CREATED=0

native() { if command -v cygpath >/dev/null 2>&1; then cygpath -w "$1"; else printf '%s' "$1"; fi; }
fail() { echo "[ERROR] $1" >&2; exit 1; }
port_in_use() { (exec 3<>"/dev/tcp/127.0.0.1/$1") 2>/dev/null; }

# Read only this one value. The other settings in .env must not reach the test programs.
ADMIN="${EDUQUEST_TEST_POSTGRES_ADMIN_CONNECTION_STRING:-}"
if [[ -z "$ADMIN" && -f .env ]] && command -v dotenvx >/dev/null 2>&1; then
  ADMIN="$(dotenvx get EDUQUEST_TEST_POSTGRES_ADMIN_CONNECTION_STRING -f .env 2>/dev/null || true)"
fi
[[ -n "$ADMIN" ]] || fail "EDUQUEST_TEST_POSTGRES_ADMIN_CONNECTION_STRING is not set. See scripts/run-integration-tests.sh."
command -v psql >/dev/null 2>&1 || fail "psql is required."

part() { printf '%s' "$ADMIN" | tr ';' '\n' | grep -iE "^[[:space:]]*($1)[[:space:]]*=" | head -1 | cut -d= -f2- || true; }
PG_HOST="$(part 'Host|Server')"; PG_PORT="$(part 'Port')"; PG_USER="$(part 'Username|User Id|User')"; PG_PASSWORD="$(part 'Password')"
sql() {
  PGHOST="${PG_HOST:-localhost}" PGPORT="${PG_PORT:-5432}" PGUSER="$PG_USER" PGPASSWORD="$PG_PASSWORD" \
    psql -X -q -v ON_ERROR_STOP=1 -d "$1" "${@:2}"
}

for port in "$API_PORT" "$WEB_PORT" "$ZOHO_PORT"; do
  if port_in_use "$port"; then fail "Port $port is already in use. Nothing was started."; fi
done

mkdir -p "$LOGS/empty-profile"
cp "$WEB_DIR/next-env.d.ts" "$LOGS/next-env.d.ts.before"
cleanup() {
  local status=$?
  trap - EXIT INT TERM
  for pid in "${PIDS[@]}"; do kill "$pid" 2>/dev/null || true; done
  for pid in "${PIDS[@]}"; do wait "$pid" 2>/dev/null || true; done
  # Next.js rewrites this tracked file when it builds.
  cmp -s "$LOGS/next-env.d.ts.before" "$WEB_DIR/next-env.d.ts" || cp "$LOGS/next-env.d.ts.before" "$WEB_DIR/next-env.d.ts"
  if [[ "$DB_CREATED" == 1 ]]; then
    sql postgres -c "DROP DATABASE IF EXISTS \"$DB\" WITH (FORCE);" || echo "[WARN] Could not drop $DB." >&2
  fi
  for port in "$API_PORT" "$WEB_PORT" "$ZOHO_PORT"; do
    if port_in_use "$port"; then echo "[WARN] Port $port is still in use." >&2; fi
  done
  exit "$status"
}
trap cleanup EXIT INT TERM

if [[ "${E2E_SKIP_BUILD:-}" != 1 ]]; then
  echo "[1/4] Building"
  dotnet build "$ROOT/apps/api/src/EduQuest.Migrations/EduQuest.Migrations.csproj" -c Release -v quiet --nologo
  dotnet build "$API_DIR/EduQuest.Api.csproj" -c Release -v quiet --nologo
  (cd "$WEB_DIR" && EDUQUEST_E2E_BUILD=true NODE_ENV=production node node_modules/next/dist/bin/next build --no-lint >"$LOGS/web-build.log" 2>&1) \
    || { tail -40 "$LOGS/web-build.log"; fail "The web build failed."; }
fi

echo "[2/4] Creating the temporary database"
sql postgres -c "CREATE DATABASE \"$DB\";"
DB_CREATED=1
sql "$DB" <<'SQL'
DO $$ BEGIN
  IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'eduquest_app') THEN CREATE ROLE eduquest_app NOLOGIN; END IF;
END $$;
CREATE SCHEMA outbox; CREATE SCHEMA governance; CREATE SCHEMA identity; CREATE SCHEMA core;
CREATE SCHEMA access; CREATE SCHEMA billing; CREATE SCHEMA notifications; CREATE SCHEMA migration;
GRANT USAGE ON SCHEMA outbox, governance, identity, core, access, billing, notifications, migration TO eduquest_app;
SQL
CONNECTION="Host=${PG_HOST:-localhost};Port=${PG_PORT:-5432};Database=$DB;Username=$PG_USER;Password=$PG_PASSWORD"
# .NET user secrets are stored under APPDATA and can hold the normal database connection.
# An empty profile folder keeps them, and any real integration keys, out of every program started here.
APPDATA="$(native "$LOGS/empty-profile")"
export APPDATA DOTNET_USER_SECRETS_FALLBACK_DIR="$APPDATA"
EDUQUEST_DB_CONNECTION_STRING="$CONNECTION" ConnectionStrings__EduQuestDb="$CONNECTION" dotnet ef database update --configuration Release --no-build \
  --project apps/api/src/EduQuest.Migrations/EduQuest.Migrations.csproj \
  --startup-project apps/api/src/EduQuest.Api/EduQuest.Api.csproj >"$LOGS/migrate.log" 2>&1 || { tail -20 "$LOGS/migrate.log"; fail "The migrations failed."; }
[[ "$(sql "$DB" -At -c "SELECT to_regclass('billing.purchase_requests') IS NOT NULL")" == t ]] \
  || fail "The migrations did not reach the temporary database. Nothing else was started."

uuid() { node -p 'crypto.randomUUID()'; }
ADMIN_SESSION="$(uuid)"; READER_SESSION="$(uuid)"; OUTSIDER_SESSION="$(uuid)"
sql "$DB" -v admin="$ADMIN_SESSION" -v reader="$READER_SESSION" -v outsider="$OUTSIDER_SESSION" <<'SQL'
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA outbox, identity, core, access, notifications, migration TO eduquest_app;
GRANT SELECT, INSERT, UPDATE ON billing.subscriptions TO eduquest_app;
GRANT SELECT, INSERT ON billing.payments TO eduquest_app;
GRANT SELECT, INSERT ON ALL TABLES IN SCHEMA governance TO eduquest_app;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA core, identity, access TO eduquest_app;
GRANT USAGE, SELECT ON SEQUENCE billing.subscription_business_id_seq, billing.payment_business_id_seq TO eduquest_app;

CREATE TEMP TABLE people (who text, session uuid, codes text[]);
INSERT INTO people VALUES
  ('admin', :'admin', ARRAY['*']),
  ('reader', :'reader', ARRAY['Reporting.GetWorkspaceOverview', 'Billing.GetSubscriptionDueSummary', 'Billing.GetSubscriptionById', 'Billing.ListPaymentHistory',
    'Billing.GetPurchaseRequestDetails', 'Billing.ListPaymentsDue', 'Billing.ListPurchaseRequests']),
  ('outsider', :'outsider', ARRAY['Reporting.GetWorkspaceOverview', 'Core.ListEmployees']);
INSERT INTO identity.permissions (id, code, module, description)
  SELECT gen_random_uuid(), code, 'Test', 'End-to-end test' FROM (SELECT DISTINCT unnest(codes) AS code FROM people) c;
INSERT INTO identity.roles (id, code, name, description, created_at_utc, created_by_actor_id, row_version)
  SELECT gen_random_uuid(), 'E2E_' || upper(who), 'E2E ' || who, 'End-to-end test', now(), 'e2e', 1 FROM people;
INSERT INTO identity.role_permissions (role_id, permission_id)
  SELECT r.id, p.id FROM people JOIN identity.roles r ON r.code = 'E2E_' || upper(who) JOIN identity.permissions p ON p.code = ANY(codes);
INSERT INTO identity.application_users
  (id, user_business_id, normalized_email, display_name, status, registry_desired_status, employment_standing, created_at_utc, created_by_actor_id, row_version)
  SELECT gen_random_uuid(), 'USR-E2E' || upper(who), who || '@e2e.test', 'E2E ' || who, 2, 1, 1, now(), 'e2e', 1 FROM people;
INSERT INTO identity.user_roles (application_user_id, role_id, assigned_at_utc)
  SELECT u.id, r.id, now() FROM people JOIN identity.application_users u ON u.normalized_email = who || '@e2e.test' JOIN identity.roles r ON r.code = 'E2E_' || upper(who);
INSERT INTO identity.application_sessions (id, application_user_id, issued_at_utc, expires_at_utc)
  SELECT session, u.id, now(), now() + interval '6 hours' FROM people JOIN identity.application_users u ON u.normalized_email = who || '@e2e.test';
SQL

echo "[3/4] Starting the fake Zoho, API and web app"
FAKE_ZOHO_PORT="$ZOHO_PORT" node "$(native "$WEB_DIR/tests/e2e/live/fake-zoho.mjs")" >"$LOGS/zoho.log" 2>&1 &
PIDS+=($!)

export ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS="http://127.0.0.1:$API_PORT"
(
  cd "$API_DIR"
  export ConnectionStrings__EduQuestDb="$CONNECTION;Options=-c role=eduquest_app"
  export Security__CloudflareAccess__RequireCloudflareJwt=false
  export Security__RateLimiting__IsEnabled=false
  export Integrations__ZohoExpense__Enabled=true
  export Integrations__ZohoExpense__BaseUrl="http://127.0.0.1:$ZOHO_PORT/expense/v1"
  export Integrations__ZohoExpense__OrganizationId=e2e-org
  exec dotnet "$(native "$API_DLL")" \
    "--Integrations:ZohoExpense:CategoryIds:SP-001=category-1" "--Integrations:ZohoExpense:CurrencyIds:PHP=currency-1" \
    --Integrations:ZohoExpense:SweepIntervalSeconds=1 --Integrations:ZohoExpense:RetryDelaySeconds=1 \
    --Integrations:ZohoExpense:RequestTimeoutSeconds=3 --Integrations:ZohoExpense:LeaseSeconds=10 \
    --Integrations:ZohoExpense:MaxAttempts=3
) >"$LOGS/api.log" 2>&1 &
PIDS+=($!)

(
  cd "$WEB_DIR"
  export EDUQUEST_E2E_BUILD=true NODE_ENV=production EDUQUEST_API_BASE_URL="http://127.0.0.1:$API_PORT"
  exec node node_modules/next/dist/bin/next start -H 127.0.0.1 -p "$WEB_PORT"
) >"$LOGS/web.log" 2>&1 &
PIDS+=($!)

for target in "http://127.0.0.1:$API_PORT/health/ready" "http://127.0.0.1:$WEB_PORT/api/health"; do
  for _ in $(seq 1 60); do
    if curl -sf "$target" >/dev/null; then break; fi
    sleep 0.5
  done
  curl -sf "$target" >/dev/null || { tail -25 "$LOGS/api.log" "$LOGS/web.log"; fail "$target did not answer."; }
done

echo "[4/4] Running the browser cases"
cd "$WEB_DIR"
export E2E_API_URL="http://127.0.0.1:$API_PORT" E2E_WEB_URL="http://127.0.0.1:$WEB_PORT" E2E_ZOHO_URL="http://127.0.0.1:$ZOHO_PORT"
export E2E_ADMIN_SESSION="$ADMIN_SESSION" E2E_READER_SESSION="$READER_SESSION" E2E_OUTSIDER_SESSION="$OUTSIDER_SESSION"
node node_modules/@playwright/test/cli.js test -c playwright.live.config.ts --repeat-each "${E2E_REPEAT:-1}" "$@"
