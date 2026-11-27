#!/usr/bin/env bash
# Packs the Diagrid Aspire integration from a local clone into ./local-packages.
# Usage: scripts/pack-integration.sh [path-to-diagrid-aspire-clone]
# Path falls back to $DIAGRID_ASPIRE_PATH, then ../diagrid-aspire.
set -euo pipefail

cd "$(dirname "$0")/.."

SRC="${1:-${DIAGRID_ASPIRE_PATH:-../diagrid-aspire}}"
PROJECT="$SRC/Hosting.Diagrid/Hosting.Diagrid.csproj"

if [ ! -f "$PROJECT" ]; then
  echo "error: no Hosting.Diagrid/Hosting.Diagrid.csproj under '$SRC'. Pass the clone path, or set DIAGRID_ASPIRE_PATH." >&2
  exit 1
fi

echo "Integration clone: $SRC"
echo "Branch: $(git -C "$SRC" rev-parse --abbrev-ref HEAD)"
echo "Commit: $(git -C "$SRC" rev-parse --short HEAD)"

SUFFIX="local.$(date +%Y%m%d%H%M)"
dotnet pack "$PROJECT" -c Release -o ./local-packages -p:VersionSuffix="$SUFFIX"

PKG="$(ls -t local-packages/Diagrid.Aspire.Hosting.*-"$SUFFIX".nupkg | head -n 1)"
VERSION="$(basename "$PKG" .nupkg)"
VERSION="${VERSION#Diagrid.Aspire.Hosting.}"
echo "Version: $VERSION"
