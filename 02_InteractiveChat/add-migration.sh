#!/usr/bin/env bash
set -euo pipefail

MIGRATION_NAME="${1:?Usage: ./add-migration.sh <MigrationName>}"
PROJECT_DIR="$(cd "$(dirname "$0")" && pwd)"

dotnet ef migrations add "$MIGRATION_NAME" \
  --project "$PROJECT_DIR" \
  --output-dir Infrastructure/Persistence/Migrations
