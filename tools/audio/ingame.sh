#!/usr/bin/env bash
# Records the game's own mix with no display or sound card. Usage: tools/audio/ingame.sh out.wav [--place Works] [--players 2] [--seconds 60] | --menu
set -euo pipefail
cd "$(dirname "$0")/../.."; out=$(realpath -m "$1"); shift
errs=$(dotnet build game/Sootline.csproj -v q --nologo | grep -E "error" || true); [ -z "$errs" ] || { echo "$errs"; exit 1; }
[ -d game/.godot/imported ] || godot --headless --path game --import >/dev/null 2>&1 || true
timeout "${LIMIT:-300}" godot --headless --audio-driver Dummy --path game res://scenes/sound_check.tscn -- --out "$out" "$@" 2>&1 | grep -vE "^$|^Godot Engine"
