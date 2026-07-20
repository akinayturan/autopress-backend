#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "$SCRIPT_DIR/script_paths.sh"

PROMPT_TEMPLATE_RUNTIME_PATH="$PROMPT_TEMPLATE_PATH"
DB_PROMPT_TEMPLATE_PATH="$(mktemp)"
trap 'rm -f "$DB_PROMPT_TEMPLATE_PATH"' EXIT

if PGPASSWORD="${AUTOPRESS_DB_PASSWORD:-autopress}" psql \
  -h "${AUTOPRESS_DB_HOST:-127.0.0.1}" \
  -p "${AUTOPRESS_DB_PORT:-5432}" \
  -U "${AUTOPRESS_DB_USER:-autopress}" \
  -d "${AUTOPRESS_DB_NAME:-autopress}" \
  -t -A \
  -c 'select "Content" from prompts where "IsActive" = true order by "Id" limit 1;' \
  > "$DB_PROMPT_TEMPLATE_PATH" 2>/dev/null && [[ -s "$DB_PROMPT_TEMPLATE_PATH" ]]; then
  PROMPT_TEMPLATE_RUNTIME_PATH="$DB_PROMPT_TEMPLATE_PATH"
fi

dotnet run --project src/iprompt-backend/iprompt-backend.csproj -- \
  "$SOURCE_CSV_PATH" \
  "$FILES_DIR" \
  "$PUBLISH_LIST_PATH" \
  "$PROMPT_TEMPLATE_RUNTIME_PATH" \
  "$@"
