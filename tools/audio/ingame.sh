#!/usr/bin/env bash
# Real races and pages: --mode race --race works2 --laps 3 --seconds 400, --mode partyduel, --screen feuds. Add --brawl for constant hits. Read the result with listen.py.
# Records the game's own mix with no display or sound card. Usage: tools/audio/ingame.sh out.wav [--place Works] [--players 2] [--seconds 60] | --menu
set -euo pipefail
cd "$(dirname "$0")/../.."; out=$(realpath -m "$1"); shift
[ -n "${NOBUILD:-}" ] || errs=$(dotnet build game/Sootline.csproj -v q --nologo | grep -E "error" || true); [ -z "${errs:-}" ] || { echo "$errs"; exit 1; }
[ -d game/.godot/imported ] || godot --headless --path game --import >/dev/null 2>&1 || true
timeout "${LIMIT:-560}" godot --headless --audio-driver Dummy --path game res://scenes/sound_check.tscn -- --out "$out" "$@" 2>&1 | tee "${out%.wav}.raw" | grep -E "^(preload|recorded|events|worst|STATS|WARNING|ERROR)|xception|^[0-9.]+ " | cut -c1-600 | head -${LINES_MAX:-40} || true
