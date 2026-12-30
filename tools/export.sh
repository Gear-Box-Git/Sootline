#!/usr/bin/env bash
# Builds the Windows download into build/. Fails on any error Godot reports, because Godot itself ends with 0 and ships a broken shader or a missing import.
set -euo pipefail
cd "$(dirname "$0")/.."; root=$PWD; rm -rf build/windows build/Sootline-*; mkdir -p build/windows; log=build/export.log; : >"$log"
v=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' Directory.Build.props); four=$(sed -n 's:.*<FileVersion>\(.*\)</FileVersion>.*:\1:p' Directory.Build.props)
say() { printf '\n== %s\n' "$1" | tee -a "$log"; }
# Runs Godot, keeps its words, and fails on its exit code or on any error line.
run() {
  local out rc=0; out=$(mktemp); "$@" >"$out" 2>&1 || rc=$?; cat "$out" >>"$log"; grep -aE "^(pack holds|STATS)" "$out" || true
  if [ $rc != 0 ] || grep -aqE "ERROR|Unhandled|[Ee]xception:" "$out"; then grep -aE -A3 "ERROR|Unhandled|[Ee]xception:" "$out" | head -40 >&2; rm -f "$out"; echo "FAILED (exit code $rc): $*. The whole log is in $log" >&2; exit 1; fi; rm -f "$out"
}
say "Build"; dotnet build game/Sootline.csproj -v q --nologo
say "Import"; tools/import.sh --force
say "Export"; run godot --headless --path game --export-release Windows ../build/windows/Sootline.exe
data=build/windows/data_Sootline_windows_x86_64
for f in build/windows/Sootline.exe build/windows/Sootline.pck $data/Sootline.dll $data/Sootline.Core.dll $data/coreclr.dll; do test -s "$f" || { echo "missing: $f" >&2; exit 1; }; done
say "Check the pack"; empty=$(mktemp -d); n=$(find game -name '*.import' -not -path '*/.godot/*' | wc -l)
run env -C "$empty" godot --headless --main-pack "$root/build/windows/Sootline.pck" -s "$root/tools/ci/check_pack.gd" -- "$n"; rm -rf "$empty"
say "Check the exe"; python3 -I tools/ci/exe_info.py build/windows/Sootline.exe game/icon.ico "$four"
say "Licences"; run godot --headless --path game -- --licences "$root/build/windows/licences"
# The .NET texts come from the very runtime that was packed. If a new one has new words, the copies the game shows need an update too.
net=$(sed -n 's/.*"version": "\(.*\)".*/\1/p' $data/Sootline.runtimeconfig.json | head -1); pack=${NUGET_PACKAGES:-$HOME/.nuget/packages}/microsoft.netcore.app.runtime.win-x64/$net; echo ".NET runtime $net"
for f in LICENSE THIRD-PARTY-NOTICES; do test -s "$pack/$f.TXT" || { echo "no $f for .NET $net in $pack" >&2; exit 1; }; cmp -s <(tr -d '\r' <"$pack/$f.TXT") licences/dotnet-$f.txt || echo "NOTE: licences/dotnet-$f.txt differs from .NET $net. The zip gets the right one. Update the copy."; cp "$pack/$f.TXT" "build/windows/licences/dotnet-$f.txt"; done
text() { sed -e "s/@VERSION@/$v/g" -e 's/\r$//' -e 's/$/\r/' "$1" >"$2"; }
text docs/player/README.txt build/windows/README.txt; text CHANGELOG.md build/windows/CHANGELOG.txt; text CREDITS.md build/windows/CREDITS.txt
for f in README CHANGELOG CREDITS licences/{godot-LICENSE,godot-THIRD-PARTY,dotnet-LICENSE,dotnet-THIRD-PARTY-NOTICES,OFL-BigShouldersStencil,OFL-BarlowCondensed}; do test -s "build/windows/$f.txt" || { echo "missing: $f.txt" >&2; exit 1; }; done
rm -f build/windows/licences/CREDITS.txt
say "Zip"; (cd build && rm -f Sootline-*.zip Sootline-*.zip.sha256 && mv windows "Sootline Test" && zip -qr "Sootline-$v-windows.zip" "Sootline Test" && mv "Sootline Test" windows && sha256sum "Sootline-$v-windows.zip" > "Sootline-$v-windows.zip.sha256")
(cd build && sha256sum -c "Sootline-$v-windows.zip.sha256"); ls -la build
