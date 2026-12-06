#!/usr/bin/env bash
# Tests E2E Playwright contre une application démarrée.
# Usage : E2E_BASE_URL=https://localhost:5082 ./07-dev/e2e.sh
set -euo pipefail
cd "$(dirname "$0")/.."

if [[ -z "${E2E_BASE_URL:-}" ]]; then
  echo "E2E_BASE_URL est requise (ex. https://localhost:5082)." >&2
  exit 2
fi

export E2E_MOT_DE_PASSE="${E2E_MOT_DE_PASSE:-MediaLib2026!}"

dotnet test tests/MediaLib.E2E -c Release --filter "Categorie=E2E"
