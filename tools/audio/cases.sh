#!/usr/bin/env bash
# Records the cases we judge the mix by, several at once, in real time. Usage: tools/audio/cases.sh folder [case ...]   JOBS=5
set -euo pipefail
cd "$(dirname "$0")/../.."; export OUT=$(realpath -m "$1"); shift; mkdir -p "$OUT"
dotnet build game/Sootline.csproj -v q --nologo | grep -E "error" && exit 1
one() {
  case $1 in
    stacks2|stacks3|works2|sump2|haul) a="--mode race --race $1 --nointro --seconds 420" ;;
    duel) a="--mode duel --race stacks2 --seconds 200" ;;
    seasonduel) a="--mode seasonduel 6 --seconds 200" ;;
    partyduel) a="--mode partyduel --race works1 --players 4 --seconds 120" ;;
    elimination) a="--mode elimination --race stacks1 --nointro --seconds 420" ;;
    party) a="--mode party --race stacks1 --players 4 --brawl --nointro --seconds 150" ;;
    partyworks) a="--mode party --race works1 --players 4 --brawl --nointro --seconds 150" ;;
    season[0-9]*) a="--mode season ${1#season} --nointro --seconds 420" ;;
    title|part|hub) a="--screen $1 --seconds 100" ;;
    partdone) a="--screen partdone --seconds 25" ;;
    results|duelresult) a="--screen $1 --seconds 45" ;;
    feuds|allies|balanced) a="--screen $1 --seconds 85" ;;
    *) echo "no case $1"; exit 1 ;;
  esac
  XDG_DATA_HOME="$OUT/home-$1" NOBUILD=1 tools/audio/ingame.sh "$OUT/$1.wav" $a >"$OUT/$1.log" 2>&1; tail -n 1 "$OUT/$1.log" | cut -c1-200 | sed "s/^/$1: /"
}
export -f one
[ $# -gt 0 ] || set -- stacks2 stacks3 works2 sump2 haul duel seasonduel partyduel elimination party partyworks title part partdone results duelresult feuds allies balanced
printf '%s\n' "$@" | xargs -P "${JOBS:-5}" -I{} bash -c 'one {}'
