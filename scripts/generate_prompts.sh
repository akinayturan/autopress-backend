#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "$SCRIPT_DIR/script_paths.sh"

dotnet run --project src/iprompt-backend/iprompt-backend.csproj -- \
  "$SOURCE_CSV_PATH" \
  "$FILES_DIR" \
  "$PUBLISH_LIST_PATH" \
  "$PROMPT_TEMPLATE_PATH" \
  "$@"
