#!/usr/bin/env bash
# Usage: tools/art/craft_shot.sh out.png [stage switches]. See game/src/Craft/CraftStage.cs. BUILD=1 rebuilds and reimports first.
set -euo pipefail
cd "$(dirname "$0")/../.."; out=$(realpath -m "$1"); shift; mkdir -p "$(dirname "$out")"
if [ -n "${BUILD:-}" ]; then dotnet build game/Sootline.csproj -v q --nologo | grep -E "error|warn" | sort -u | head -20 || true; tools/import.sh --force; fi
tools/import.sh
timeout 240 xvfb-run -a -s "-screen 0 1920x1080x24" godot --audio-driver Dummy --path game --resolution "${RES:-1280x720}" res://scenes/craft_stage.tscn -- --shot "$out" "$@" 2>&1 | grep -E "ERROR|WARNING|xception|error|   at " | head -30 || true
ls -la "$out"
