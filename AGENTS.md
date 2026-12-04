# EduQuest Workspace Engineering Rules

## 1. DI Lifetime, Hosted Workers & External I/O Boundary
- `Program.cs` enforces `ValidateScopes = true` and `ValidateOnBuild = true`.
- Singleton services and `BackgroundService` workers (`OutboxProcessor`) must never inject scoped services (`DbContext`, repositories) in constructors; resolve them via `IServiceScopeFactory.CreateScope()`.
- `UnitOfWork.ExecuteInTransactionAsync` opens a PostgreSQL transaction eagerly before handlers run. Never execute external HTTP/Google Sheets I/O inside an open `UnitOfWork` transaction: pre-fetch read-only snapshots before Stage 8 (only after verifying `IServerAuthorizationService`) or dispatch external writes asynchronously via an `IOutboxEventHandler`.

## 2. EF Core Tooling, Role-Guarded SQL, RBAC Catalog & Append-Only Ledgers
- `EduQuest.Api.csproj` (`--startup-project` for `dotnet ef`) must keep `<PackageReference Include="Microsoft.EntityFrameworkCore.Design" PrivateAssets="all" />` directly.
- Custom `GRANT` / `REVOKE` statements in EF Core migrations targeting `eduquest_app` must be wrapped in `IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'eduquest_app')`.
- Every `CommandName` and `QueryName` evaluated by `ServerAuthorizationService` must exist in `PermissionCatalog` (`--seed-permissions`), and every `IControlledCommand` must have a matching FluentValidation `AbstractValidator<T>`.
- Never wire `ISafeRestoreTargetApplier` for append-only tables (`Payment`, `NotificationDelivery`, `AuditEvent`).

## 3. Monorepo Environment (`dotenvx`), OpenAPI Zero-Drift & Next.js Hygiene
- Root `.env` (encrypted with `dotenvx`) is the single source of truth for API and Web env vars. Start Next.js dev via `dotenvx run -f .env -- pnpm --dir apps/web dev`.
- Always pass an absolute path to `--export-openapi` (`cygpath -w "$(pwd)/apps/api/openapi/eduquest-api.v1.json"` in Git Bash; `Join-Path (Resolve-Path .).Path 'apps\api\openapi\eduquest-api.v1.json'` in PowerShell) and export **before** running `EduQuest.Architecture.Tests`.
- Keep `eduquest-api.v1.json` and `openapi.generated.ts` in zero-drift parity (`pnpm --dir apps/web run check:openapi`), keep `node-linker=hoisted` in `apps/web/.npmrc`, stay within `scripts/enforce-max-lines-guard.sh`, and keep `*.tsbuildinfo` and `Runtime.md` untracked.

## 4. Single-Source SemVer, Shell & Release Hygiene
- Root `Directory.Build.props` reads root `VERSION` and configures `net10.0` + `TreatWarningsAsErrors`. Never create a nested `apps/api/Directory.Build.props`.
- Use MINGW64 Bash (`set -euo pipefail`) or Windows PowerShell 5.1 (`$ErrorActionPreference = 'Stop'` and `;`, never `&&`); never mix syntax across shells. Build `EduQuest.Api`, `EduQuest.Migrations`, and `EduQuest.Architecture.Tests` before any `--no-build` step.
- Keep `core.hooksPath` at `.githooks`, `.sh`/hooks at LF + `100755`, `ThirdPartyLegacyV1` permanently blocked, and `VERSION`, `apps/web/package.json`, `CHANGELOG.md`, and annotated `vX.Y.Z` tags synchronized on `SystemAdmin-Internal`.
