---
name: zoho-bigin-gateway-qa
description: Verification runbook and 200-scenario QA test suite (50 Unit, 50 Integration, 50 Regression, 50 Playwright E2E) plus 5-step live Pre-Flight checklist for EduQuest's Zoho Bigin GET-Only API Gateway.
---

# Zoho Bigin GET-Only API Gateway QA Runbook

Use this skill whenever modifying `EduQuest.Infrastructure/ZohoBigin`, `ZohoBiginEndpoints`, `ZohoBiginCrmDataSource`, or `apps/web/src/features/integrations/zoho-bigin`.

## 1. Backend Build, Unit, PostgreSQL Integration & Regression Suites

```powershell
$ErrorActionPreference = 'Stop'
dotnet build apps/api/src/EduQuest.Api/EduQuest.Api.csproj -c Release --no-restore -p:UseSharedCompilation=false -m:1 -v minimal
dotnet build apps/api/tests/EduQuest.Architecture.Tests/EduQuest.Architecture.Tests.csproj -c Release --no-restore -p:UseSharedCompilation=false -m:1 -v minimal
dotnet build apps/api/tests/EduQuest.Integration.Tests/EduQuest.Integration.Tests.csproj -c Release --no-restore -p:UseSharedCompilation=false -m:1 -v minimal

dotnet test apps/api/tests/EduQuest.Architecture.Tests/EduQuest.Architecture.Tests.csproj -c Release --no-build
dotenvx run -f .env '--' dotnet test apps/api/tests/EduQuest.Integration.Tests/EduQuest.Integration.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~ZohoBigin"
```

## 2. Frontend Typecheck, Vitest Unit/Integration & Playwright E2E (50 Chromium Tests)

```powershell
Set-Location apps/web
node ./scripts/generate-openapi-types.mjs --check
node ./node_modules/typescript/bin/tsc --noEmit
node ./node_modules/vitest/vitest.mjs run tests/unit/integrations/zoho-bigin-components.unit.test.tsx tests/unit/integrations/zoho-bigin-regressions.unit.test.tsx tests/integration/integrations/zoho-bigin-studio.integration.test.tsx
```

To run all 50 Playwright Chromium E2E tests deterministically (even if `next dev` is running in another terminal, which clears `.next/BUILD_ID` on file edits), run `next build` unconditionally right before starting `next start` against the session stub in one atomic PowerShell command with zero concurrent `.tsx` edits, and assert `http://127.0.0.1:3101/api/health` returns HTTP `200` before invoking Playwright (`PLAYWRIGHT_BASE_URL=http://127.0.0.1:3101`).

## 3. Live Org 5-Step Pre-Flight Verification Checklist

1. `GET /bigin/v2/org` — verify DC alignment, license tier, and `time_zone`.
2. `GET /bigin/v2/users?type=CurrentUser` — confirm `Administrator` profile at top of Role Hierarchy.
3. `GET /bigin/v2/settings/fields?module=Tasks|Events|Calls|Notes` — verify v2 `Contact_Name`/`Related_To` vs legacy `Who_Id`/`What_Id`.
4. `GET /bigin/v2/settings/layouts?module=Pipelines` — verify Team Pipelines cached.
5. `GET /bigin/v2/Tasks/deleted?type=all` (no `{record_id}`) & `If-Modified-Since` probe.
