---
name: eduquest-slice-release
description: >-
  Use this skill when closing an EduQuest full-stack slice, exporting OpenAPI
  specs and TypeScript types, checking EF Core model drift, verifying
  .NET/Next.js/GAS gates, bumping SemVer 2.0.0 in VERSION/CHANGELOG.md/package.json,
  or cutting an annotated vX.Y.Z release tag.
---

# EduQuest Full-Stack Slice Release Runbook

## 1. Script Permissions & LF Hygiene (MINGW64 Bash)
```bash
set -euo pipefail
git ls-files '*.sh' '.githooks/*' | xargs -r git update-index --chmod=+x
```

## 2. .NET Release Build, Absolute-Path OpenAPI Export, Architecture Tests & EF Drift (MINGW64 Bash)
```bash
set -euo pipefail
SHA="$(git rev-parse --short=7 HEAD)"
OPENAPI_OUT="$(cygpath -w "$(pwd)/apps/api/openapi/eduquest-api.v1.json")"
dotnet build apps/api/src/EduQuest.Api/EduQuest.Api.csproj -c Release -p:CI=true -p:SourceRevisionId="$SHA"
dotnet build apps/api/src/EduQuest.Migrations/EduQuest.Migrations.csproj -c Release -p:CI=true -p:SourceRevisionId="$SHA"
dotnet build apps/api/tests/EduQuest.Architecture.Tests/EduQuest.Architecture.Tests.csproj -c Release -p:CI=true -p:SourceRevisionId="$SHA"
dotnet run --project apps/api/src/EduQuest.Api/EduQuest.Api.csproj -c Release --no-build -- --export-openapi "$OPENAPI_OUT"
dotnet test apps/api/tests/EduQuest.Architecture.Tests/EduQuest.Architecture.Tests.csproj -c Release --no-build
dotnet ef migrations has-pending-model-changes --project apps/api/src/EduQuest.Migrations/EduQuest.Migrations.csproj --startup-project apps/api/src/EduQuest.Api/EduQuest.Api.csproj --configuration Release --no-build
```

## 3. Web Parity, TypeScript, Vitest, Playwright Discovery & Next.js Build (MINGW64 Bash)
```bash
set -euo pipefail
pnpm --dir apps/web install --frozen-lockfile
pnpm --dir apps/web run generate:openapi
pnpm --dir apps/web run check:openapi
pnpm --dir apps/web run typecheck
pnpm --dir apps/web run test
pnpm --dir apps/web exec playwright test --list
pnpm --dir apps/web run build
git checkout -- apps/web/tsconfig.tsbuildinfo 2>/dev/null || true
```

## 4. Secret Guard, Integration Tests, SemVer Sync & Tagging
Before bumping `VERSION`, inspect live remote tags (`git ls-remote --tags origin`) and remote history (`git log origin/SystemAdmin-Internal -n 20 --oneline --decorate`) to determine the exact SemVer 2.0.0 increment, and review `git status` so unrelated local launcher files (`scripts/local-stack.ps1`, `.vscode/`, `eq`, `eq.cmd`) are intentionally excluded or explicitly scoped before staging.

```bash
set -euo pipefail
bash scripts/enforce-max-lines-guard.sh
bash security/scanners/dotenvx-precommit-guard.sh --ci
bash infra/scripts/run-integration-tests.sh
git ls-files --error-unmatch Runtime.md >/dev/null 2>&1 || rm -f Runtime.md
```
Sync VERSION (`./infra/scripts/bump-version.sh <X.Y.Z>`), `apps/web/package.json`, and `CHANGELOG.md`, verify the target tag does not exist on `origin` (`git ls-remote --tags origin "refs/tags/v<X.Y.Z>"`), commit `chore(release): prepare v<X.Y.Z>` on `SystemAdmin-Internal`, and cut annotated tag `v<X.Y.Z>`.

Push branch first, then tags explicitly (pushing multiple `v*` tags via `--follow-tags` triggers `api-release-prod.yml` once per tag; push only `v<X.Y.Z>` for a single prod release run, or `--follow-tags` to publish every local release tag in sequence):
```bash
git push origin SystemAdmin-Internal
git push origin v<X.Y.Z>
# or: git push origin --follow-tags
```
