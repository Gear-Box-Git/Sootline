#!/usr/bin/env bash
# Usage: tools/shot.sh out.png [game switches]. Set RES=1920x1080 to change size.
set -euo pipefail
cd "$(dirname "$0")/.."; out=$(realpath -m "$1"); shift; mkdir -p "$(dirname "$out")"
built=$(dotnet build game/Sootline.csproj -v q --nologo 2>&1) || { grep -E "error" <<<"$built" | sort -u; exit 1; }
[ -d game/.godot/imported ] || godot --headless --path game --import >/dev/null 2>&1 || true
timeout "${LIMIT:-240}" xvfb-run -a -s "-screen 0 1920x1080x24" godot --audio-driver Dummy --path game --resolution "${RES:-1280x720}" -- --shot "$out" "$@" 2>&1 | grep -E "STATS|ERROR|WARNING|xception|   at " | head -40 || true
ls -la "${out%.png}"*
