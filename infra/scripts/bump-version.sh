#!/usr/bin/env bash
set -euo pipefail

NEW_VERSION="${1:?Usage: ./infra/scripts/bump-version.sh <semver> (e.g., 0.3.0 or 0.3.0-rc.1)}"

# 1. Strict SemVer 2.0.0 validation (no leading zeros, optional pre-release)
if [[ ! "$NEW_VERSION" =~ ^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(-[0-9A-Za-z-]+(\.[0-9A-Za-z-]+)*)?$ ]]; then
  echo "[ERROR] Invalid SemVer 2.0.0 string: '$NEW_VERSION'" >&2
  exit 1
fi

# 2. Prevent reusing an already published Git tag
if git rev-parse -q --verify "refs/tags/v${NEW_VERSION}" >/dev/null; then
  echo "[ERROR] Tag 'v${NEW_VERSION}' already exists. SemVer versions must never be reused." >&2
  exit 1
fi

CURRENT_VERSION="$(tr -d '[:space:]' < VERSION)"
echo "Bumping VERSION: ${CURRENT_VERSION} -> ${NEW_VERSION}"

# 3. Write VERSION with LF newline only
printf '%s\n' "$NEW_VERSION" > VERSION

# 4. Verify MSBuild evaluates the exact new version with 0 errors
EVAL_VERSION="$(dotnet msbuild apps/api/src/EduQuest.Api/EduQuest.Api.csproj -nologo -getProperty:Version | tr -d '[:space:]')"
if [[ "$EVAL_VERSION" != "$NEW_VERSION" ]]; then
  echo "[ERROR] Directory.Build.props evaluated '${EVAL_VERSION}', expected '${NEW_VERSION}'." >&2
  exit 1
fi

echo "[PASS] VERSION and MSBuild both evaluate to '${EVAL_VERSION}'."
echo ""
echo "Next steps:"
echo "  1. Move entries under [Unreleased] to [${NEW_VERSION}] - $(date -u +%Y-%m-%d) in CHANGELOG.md"
echo "  2. git add VERSION CHANGELOG.md"
echo "  3. git commit -m \"chore(release): prepare v${NEW_VERSION}\""
echo "  4. git tag -a v${NEW_VERSION} -m \"Release v${NEW_VERSION}\""
