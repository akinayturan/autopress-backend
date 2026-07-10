#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "$SCRIPT_DIR/script_paths.sh"

DATE_ARGS=()
if [[ $# -gt 0 && "$1" != --* ]]; then
  DATE_ARGS=(--date "$1")
  shift
fi

dotnet run --project src/iprompt-backend/iprompt-backend.csproj -- \
  generate-articles \
  "$PUBLISH_LIST_PATH" \
  "$FILES_DIR" \
  ${DATE_ARGS[@]+"${DATE_ARGS[@]}"} \
  "$@"
