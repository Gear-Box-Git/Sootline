#!/usr/bin/env bash
# Imports the game's assets once, however many tools ask at the same time. Every tool calls this before it starts the game.
# The lock keeps a second caller waiting until the first is done. The stamp is written only after a complete import, so a broken one is never trusted.
# --force imports again. Fails if Godot reports an error or an imported file is missing.
set -euo pipefail
cd "$(dirname "$0")/.."; mkdir -p game/.godot; stamp=game/.godot/import.stamp; log=$(mktemp /tmp/import.XXXXXX); trap 'rm -f "$log"' EXIT
# Everything Godot turns into something else, and the settings beside it.
newer() { find game/assets game/scenes game/shaders game/project.godot game/icon* -type f -newer "$stamp" -print -quit 2>/dev/null; }
fresh() { [ -f "$stamp" ] && [ -d game/.godot/imported ] && [ "$(cat "$stamp")" = "$(godot --version 2>/dev/null)" ] && [ -z "$(newer)" ]; }
[ "${1:-}" = --force ] || ! fresh || exit 0
exec 9>game/.godot/import.lock; flock 9
[ "${1:-}" = --force ] || ! fresh || exit 0
rm -f "$stamp"; ok=0
godot --headless --path game --import >"$log" 2>&1 || ok=$?
bad=$(grep -E "ERROR" "$log" || true)
python3 -I tools/ci/imports.py game || ok=1
if [ $ok != 0 ] || [ -n "$bad" ]; then cat "$log" >&2; echo "import failed" >&2; exit 1; fi
godot --version >"$stamp" 2>/dev/null
