#!/usr/bin/env bash
# Installs the Linux toolchain used to build Sootline. Safe to run again. Pass --art to add Blender for asset scripts.
set -euo pipefail
V=4.7.2; T=${SOOT_TOOLS:-/opt/tools}; SUDO=$([ "$(id -u)" = 0 ] || echo sudo)
$SUDO mkdir -p "$T"; $SUDO chown "$(id -u)" "$T"
base=https://github.com/godotengine/godot/releases/download/$V-stable
if ! command -v dotnet >/dev/null || ! dotnet --list-sdks | grep -q '^10\.'; then $SUDO apt-get update -q; $SUDO apt-get install -yq dotnet-sdk-10.0; fi
bin=$T/Godot_v$V-stable_mono_linux_x86_64
if [ ! -d "$bin" ]; then curl -fsSL -o "$T/g.zip" "$base/Godot_v$V-stable_mono_linux_x86_64.zip"; unzip -q "$T/g.zip" -d "$T"; rm "$T/g.zip"; fi
$SUDO ln -sf "$bin/Godot_v$V-stable_mono_linux.x86_64" /usr/local/bin/godot
tpl=$HOME/.local/share/godot/export_templates/$V.stable.mono
if [ ! -f "$tpl/windows_release_x86_64.exe" ]; then
  mkdir -p "$tpl"; curl -fsSL -o "$T/t.tpz" "$base/Godot_v$V-stable_mono_export_templates.tpz"
  unzip -qjo "$T/t.tpz" templates/version.txt 'templates/windows_*_x86_64*.exe' 'templates/linux_*.x86_64' templates/icudt_godot.dat -d "$tpl"; rm "$T/t.tpz"
fi
if [ "${1:-}" = --art ]; then
  $SUDO apt-get install -yq xvfb mesa-vulkan-drivers
  [ -d "$T/bvenv" ] || { python3.13 -m venv "$T/bvenv"; "$T/bvenv/bin/pip" -q install bpy==5.3.1 numpy scipy pillow; }
fi
godot --headless --version
