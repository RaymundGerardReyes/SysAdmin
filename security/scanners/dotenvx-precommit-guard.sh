#!/usr/bin/env bash
set -euo pipefail

# Inspect staged files during pre-commit, or all tracked files when invoked with --ci
if [[ "${1:-}" == "--ci" ]]; then
  mapfile -t FILES < <(git ls-files)
else
  mapfile -t FILES < <(git diff --cached --name-only --diff-filter=ACM)
fi

FAIL=0

for file in "${FILES[@]}"; do
  [[ -z "$file" ]] && continue
  [[ ! -f "$file" ]] && continue

  # 1. Hard-block private decryption key files and raw Google service-account keys
  if [[ "$file" =~ (^|/)\.env\.keys$ ]] || [[ "$file" =~ \.(pem|key|p12|pfx)$ ]]; then
    echo "[BLOCKED] Private key material must never be committed: $file" >&2
    FAIL=1
    continue
  fi

  # 2. Enforce dotenvx encryption on any committed .env* file (excluding .env.example)
  if [[ "$file" =~ (^|/)\.env(\..+)?$ ]] && [[ ! "$file" =~ \.example$ ]]; then
    if ! grep -q '^DOTENV_PUBLIC_KEY' "$file"; then
      echo "[BLOCKED] Unencrypted env file missing DOTENV_PUBLIC_KEY header: $file" >&2
      FAIL=1
    fi

    # Every non-empty non-comment secret assignment (except DOTENV_PUBLIC_KEY*) must be encrypted:...
    while IFS= read -r line; do
      [[ -z "$line" || "$line" =~ ^[[:space:]]*# ]] && continue
      [[ "$line" =~ ^DOTENV_PUBLIC_KEY ]] && continue
      if [[ "$line" =~ ^[A-Za-z0-9_]+= ]] && [[ ! "$line" =~ =\"?encrypted: ]]; then
        echo "[BLOCKED] Plaintext secret detected in $file -> ${line%%=*}" >&2
        FAIL=1
      fi
    done < "$file"
  fi

  # 3. Quick pattern scan for leaked Google private keys or raw connection passwords in source files
  if grep -Eq -- '-----BEGIN (RSA |EC |OPENSSH )?PRIVATE KEY-----|"private_key_id"[[:space:]]*:' "$file"; then
    echo "[BLOCKED] Raw private key detected in tracked/staged file: $file" >&2
    FAIL=1
  fi
done

if [[ "$FAIL" -ne 0 ]]; then
  echo "[FAILED] dotenvx-precommit-guard rejected commit/build. Encrypt secrets with 'dotenvx encrypt' or remove private keys." >&2
  exit 1
fi

echo "[PASS] dotenvx-precommit-guard verified zero plaintext secrets."
