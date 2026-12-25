# EduQuest Internal Operations Platform (`v1.0.0`)

Audited, zero-trust administrative control plane replacing legacy Google Sheets operational workflows with a Clean Architecture `.NET 10` / PostgreSQL 17 backend, Next.js 15 BFF frontend, and schema-contract-gated Google Apps Script migration pipeline.

## Architecture Overview
- **Backend (`apps/api`):** Clean Architecture + CQRS (`ApplicationDispatcher`), EF Core 10 + PostgreSQL 17, partitioned `governance.audit_events` & `outbox.outbox_messages`, append-only `billing.payments` & `notifications.notification_deliveries`, OpenAPI 3.x contract export (`--export-openapi`).
- **Frontend (`apps/web`):** Next.js 15 App Router, fail-closed `middleware.ts` + server BFF proxy (`/api/[...path]`), deterministic OpenAPI TypeScript codegen (`pnpm run check:openapi`), accessible native `<dialog>` & container-queried responsive tables.
- **Legacy Migration (`apps/sheets-legacy`):** V8 Google Apps Script Phases 0–8 (`EQ0_*`–`EQ8_*`) with permanent `ThirdPartyLegacyV1` hard-block and count-equation staging reconciliation.

## Production Cutover Runbook (`v1.0.0`)
1. **Verify Baseline & Zero-Drift:**
   - `dotnet build apps/api/src/EduQuest.Api/EduQuest.Api.csproj -c Release -p:CI=true`
   - `dotnet test apps/api/tests/EduQuest.Architecture.Tests/EduQuest.Architecture.Tests.csproj -c Release`
   - `pnpm --dir apps/web run check:openapi && pnpm --dir apps/web run typecheck && pnpm --dir apps/web run test && pnpm --dir apps/web run build`
   - `bash security/scanners/dotenvx-precommit-guard.sh --ci`
2. **Pre-Cutover Database Backup & Migration:**
   - `EDUQUEST_DB_ADMIN_CONNECTION_STRING=... bash database/05-operations/backup-and-pitr-restore.sh backup`
   - `EDUQUEST_DB_ADMIN_CONNECTION_STRING=... bash database/05-operations/backup-and-pitr-restore.sh verify-pitr`
   - `dotnet ef migrations has-pending-model-changes --project apps/api/src/EduQuest.Migrations/EduQuest.Migrations.csproj --startup-project apps/api/src/EduQuest.Api/EduQuest.Api.csproj --configuration Release`
3. **Final Migration Rehearsal Gate:**
   - Execute `EQ8_01`–`EQ8_05` rehearsal against `ThirdPartyCompactV2`; require `verdict === "PASS"` and `isCountEquationBalanced === true` with zero unresolved blocking exceptions.
4. **Immutable Digest Deploy & Health Parity:**
   - Deploy `eduquest-api` and `eduquest-web` (`infrastructure/docker/Dockerfile.web`) behind Nginx (`infrastructure/nginx/conf.d/eduquest.tunnel.server.conf`).
   - Verify `/health/live`, `/health/ready`, and `/api/health` report `version: "1.0.0"` and the exact deployed 7-char `commitSha`.
