#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
STORAGE_PROJECT="src/AutoPress.Storage/AutoPress.Storage.csproj"
STARTUP_PROJECT="src/AutoPress.Api.Server/AutoPress.Api.Server.csproj"

cd "$PROJECT_ROOT"

usage() {
  echo "Usage: $0 add <MigrationName> | check | script [output.sql] | update"
}

command="${1:-}"

case "$command" in
  add)
    migration_name="${2:-}"
    if [[ -z "$migration_name" ]]; then
      usage
      exit 1
    fi

    dotnet tool restore
    dotnet build "$STARTUP_PROJECT" --no-restore --disable-build-servers -m:1
    dotnet tool run dotnet-ef migrations add "$migration_name" \
      --no-build \
      --project "$STORAGE_PROJECT" \
      --startup-project "$STARTUP_PROJECT" \
      --output-dir Migrations
    ;;
  check)
    dotnet tool restore
    dotnet build "$STARTUP_PROJECT" --no-restore --disable-build-servers -m:1
    dotnet tool run dotnet-ef migrations has-pending-model-changes \
      --no-build \
      --project "$STORAGE_PROJECT" \
      --startup-project "$STARTUP_PROJECT"
    ;;
  script)
    output="${2:-artifacts/migrations.sql}"
    mkdir -p "$(dirname "$output")"
    dotnet tool restore
    dotnet build "$STARTUP_PROJECT" --no-restore --disable-build-servers -m:1
    dotnet tool run dotnet-ef migrations script \
      --idempotent \
      --no-build \
      --project "$STORAGE_PROJECT" \
      --startup-project "$STARTUP_PROJECT" \
      --output "$output"
    echo "Migration script written to $output"
    ;;
  update)
    dotnet tool restore
    dotnet build "$STARTUP_PROJECT" --no-restore --disable-build-servers -m:1
    dotnet tool run dotnet-ef database update \
      --no-build \
      --project "$STORAGE_PROJECT" \
      --startup-project "$STARTUP_PROJECT"
    ;;
  *)
    usage
    exit 1
    ;;
esac
