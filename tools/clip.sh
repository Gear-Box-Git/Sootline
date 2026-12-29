#!/usr/bin/env bash
# Films the game with a fixed clock, so the same command always gives the same pictures.
# Usage: tools/clip.sh out/name [game switches]      switches are listed in game/src/Race/ClipStage.cs
# Makes name.jpg (contact strip with times) and name.csv (camera and craft numbers), and name.mp4 with MP4=1.
# RES=640x360  FPS=30  COLS=6  EVERY=5 (one strip picture per so many frames)  KEEP=1 keeps the frames.
# TRACE=1 draws nothing and writes only the numbers, much faster. Read them with tools/clip_read.py.
set -euo pipefail
cd "$(dirname "$0")/.."; out=$(realpath -m "$1"); shift; mkdir -p "$(dirname "$out")"; fps=${FPS:-30}
[ -n "${NOBUILD:-}" ] || built=$(dotnet build game/Sootline.csproj -v q --nologo 2>&1) || { grep -E "error" <<<"$built" | sort -u; exit 1; }
[ -d game/.godot/imported ] || godot --headless --path game --import >/dev/null 2>&1 || true
say() { grep -E "STATS|ERROR|WARNING|xception|   at " | grep -v "leaked\|still in use" | head -${LINES_MAX:-20} || true; }
if [ -n "${TRACE:-}" ]; then timeout "${LIMIT:-240}" godot --headless --audio-driver Dummy --path game --resolution "${RES:-1280x720}" -- --trace "$out.csv" "$@" 2>&1 | say; exit 0; fi
dir=$(mktemp -d /tmp/clip.XXXXXX); [ -n "${KEEP:-}" ] || trap 'rm -rf "$dir"' EXIT
timeout "${LIMIT:-900}" xvfb-run -a -s "-screen 0 1920x1080x24" godot --audio-driver Dummy --path game --resolution "${RES:-640x360}" --fixed-fps "$fps" -- --clip "$dir" --trace "$out.csv" --fps "$fps" "$@" 2>&1 | say
n=$(find "$dir" -name 'f*.png' | wc -l); [ "$n" -gt 0 ] || { echo "no frames"; exit 1; }
every=${EVERY:-5}; cols=${COLS:-6}; shots=$(( (n + every - 1) / every )); rows=$(( (shots + cols - 1) / cols )); font=game/assets/fonts/BarlowCondensed-Bold.ttf
ffmpeg -v error -y -framerate "$fps" -i "$dir/f%04d.png" -vf "drawtext=fontfile=$font:text='%{pts\:flt}':fontsize=h/14:x=w*.45:y=4:fontcolor=white:box=1:boxcolor=black@.6,select=not(mod(n\,$every)),scale=${W:-330}:-2,tile=${cols}x${rows}:padding=2" -frames:v 1 -q:v 3 -fps_mode vfr "$out.jpg"
[ -z "${MP4:-}" ] || ffmpeg -v error -y -framerate "$fps" -i "$dir/f%04d.png" -c:v libx264 -preset slow -crf "${CRF:-19}" -pix_fmt yuv420p -movflags +faststart "$out.mp4"
[ -z "${KEEP:-}" ] || echo "frames in $dir"
ls -la "$out".*
