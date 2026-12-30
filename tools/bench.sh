#!/usr/bin/env bash
# Prints what each part of a frame costs with software rendering. Usage: RES=960x540 tools/bench.sh --race works1 --at 20 [--players 4 --quality 1]
set -euo pipefail
cd "$(dirname "$0")/.."; [ -n "${NOBUILD:-}" ] || dotnet build game/Sootline.csproj -v q --nologo 2>&1 | grep -E "error" | sort -u || true
tools/import.sh
timeout "${LIMIT:-900}" xvfb-run -a -s "-screen 0 1920x1080x24" godot --audio-driver Dummy --path game --resolution "${RES:-960x540}" -- --bench "$@" 2>&1 | grep --line-buffered -E "STATS|ERROR|xception|   at " | grep --line-buffered -v "leaked"
