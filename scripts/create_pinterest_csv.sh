#!/usr/bin/env bash
set -euo pipefail

if [[ $# -lt 1 ]]; then
  echo "Usage: $0 YYYY-MM-DD"
  exit 1
fi

DATE_FILTER="$1"

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "$SCRIPT_DIR/script_paths.sh"

dotnet run --project src/iprompt-backend/iprompt-backend.csproj -- \
  publish-pinterest-manual \
  "$PUBLISH_LIST_PATH" \
  "$FILES_DIR" \
  --date "$DATE_FILTER"

RESOLVED_OUTPUT_DIR="$(cd "$FILES_DIR" && pwd)"
echo "Done: $RESOLVED_OUTPUT_DIR/$DATE_FILTER/pinterest.csv"
