#!/usr/bin/env bash
# Refresh the vendored NoorLevel library from a BadLevel checkout.
#   tools/sync_noorlevel.sh ../BadLevel
# We vendor only NoorLevel/src/NoorLevel (~1 MB) instead of a submodule of the whole
# BadLevel repo (~560 MB of devlogs and showcases).
set -euo pipefail
SRC="${1:?usage: tools/sync_noorlevel.sh <path to BadLevel checkout>}"
DST="$(cd "$(dirname "$0")/.." && pwd)/libs/NoorLevel"
[ -f "$SRC/NoorLevel/src/NoorLevel/NoorLevel.csproj" ] || { echo "not a BadLevel checkout: $SRC" >&2; exit 1; }
rm -rf "$DST"
mkdir -p "$DST"
cp -r "$SRC/NoorLevel/src/NoorLevel/." "$DST/"
rm -rf "$DST/bin" "$DST/obj"
git -C "$SRC" rev-parse --short HEAD > "$DST/VENDORED_FROM.txt"
echo "NoorLevel synced from BadLevel @ $(cat "$DST/VENDORED_FROM.txt")"
