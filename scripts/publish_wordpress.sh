#!/usr/bin/env bash
set -euo pipefail

if [[ $# -lt 1 ]]; then
  echo "Usage: $0 YYYY-MM-DD [status] [extra publish-wordpress options...]"
  echo "Example: $0 2026-04-21 future --dry-run"
  exit 1
fi

DATE_FILTER="$1"
STATUS="future"

if [[ $# -ge 2 && "$2" != --* ]]; then
  STATUS="$2"
  shift 2
else
  shift
fi

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "$SCRIPT_DIR/script_paths.sh"

dotnet run --project src/iprompt-backend/iprompt-backend.csproj -- \
  publish-wordpress \
  "$PUBLISH_LIST_PATH" \
  "$FILES_DIR" \
  --status "$STATUS" \
  --date "$DATE_FILTER" \
  "$@"
