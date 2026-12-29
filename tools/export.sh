#!/usr/bin/env bash
# Builds the Windows download into build/.
set -euo pipefail
cd "$(dirname "$0")/.."; rm -rf build/windows; mkdir -p build/windows
dotnet build game/Sootline.csproj -v q --nologo
godot --headless --path game --import >/dev/null 2>&1 || true
godot --headless --path game --export-release Windows ../build/windows/Sootline.exe 2>&1 | grep -E "ERROR" || true
test -s build/windows/Sootline.pck; test -s build/windows/data_Sootline_windows_x86_64/Sootline.dll
cp README.md CREDITS.md CHANGELOG.md build/windows/
v=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' Directory.Build.props)
(cd build && rm -f Sootline-*.zip && mv windows Sootline && zip -qr "Sootline-$v-windows.zip" Sootline && mv Sootline windows && sha256sum "Sootline-$v-windows.zip" > "Sootline-$v-windows.zip.sha256")
ls -la build
