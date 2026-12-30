#!/usr/bin/env bash
# Installs the Linux toolchain used to build Sootline. Safe to run again. Pass --art to add Blender for asset scripts.
set -euo pipefail
V=4.7.2; T=${SOOT_TOOLS:-/opt/tools}; SUDO=$([ "$(id -u)" = 0 ] || echo sudo)
$SUDO mkdir -p "$T"; $SUDO chown "$(id -u)" "$T"
# Published beside the files as SHA512-SUMS.txt. A changed download stops here.
sum() { echo "$1  $2" | sha512sum -c --quiet -; }
editor=1855960b27ee3ef5e66e5e228cced69d55637b24334a7411162687dcd077d8f9f645348cdb8eae984bec8135d49ed855a1e3a16476786b8bce60774fd8402d13
templates=bb5c41d72370ed743660361f6228006f808ab04ca33abdc545d740b044f3fe057f32ae8cb7873a1bc86ddcd82ae683b9f6dfdfe4179852f2c0f1acde2ff6bd5a
base=https://github.com/godotengine/godot/releases/download/$V-stable
if ! command -v dotnet >/dev/null || ! dotnet --list-sdks | grep -q '^10\.'; then $SUDO apt-get update -q; $SUDO apt-get install -yq dotnet-sdk-10.0; fi
bin=$T/Godot_v$V-stable_mono_linux_x86_64
if [ ! -d "$bin" ]; then curl -fsSL -o "$T/g.zip" "$base/Godot_v$V-stable_mono_linux_x86_64.zip"; sum $editor "$T/g.zip"; unzip -q "$T/g.zip" -d "$T"; rm "$T/g.zip"; fi
$SUDO ln -sf "$bin/Godot_v$V-stable_mono_linux.x86_64" /usr/local/bin/godot
tpl=$HOME/.local/share/godot/export_templates/$V.stable.mono
if [ ! -f "$tpl/windows_release_x86_64.exe" ]; then
  mkdir -p "$tpl"; curl -fsSL -o "$T/t.tpz" "$base/Godot_v$V-stable_mono_export_templates.tpz"; sum $templates "$T/t.tpz"
  unzip -qjo "$T/t.tpz" templates/version.txt 'templates/windows_*_x86_64*.exe' 'templates/linux_*.x86_64' templates/icudt_godot.dat -d "$tpl"; rm "$T/t.tpz"
fi
if [ "${1:-}" = --art ]; then
  $SUDO apt-get install -yq xvfb mesa-vulkan-drivers
  [ -d "$T/bvenv" ] || { python3.13 -m venv "$T/bvenv"; "$T/bvenv/bin/pip" -q install bpy==5.3.1 numpy scipy pillow; }
fi
godot --headless --version
