#!/usr/bin/env bash
# Plays the game through its own menus, many short walks side by side, each with a user folder of its own.
# Usage: tools/walk.sh [names]. Without names it runs all of them. JOBS=3 sets how many run at once. Logs go to ${OUT:-/tmp/sootline-walk}.
set -uo pipefail
cd "$(dirname "$0")/.."; OUT=${OUT:-/tmp/sootline-walk}; JOBS=${JOBS:-3}; rm -rf "$OUT"; mkdir -p "$OUT"
dotnet build game/Sootline.csproj -v q --nologo | grep -E "error" && exit 1
tools/import.sh || exit 1
# play <folder> <log> [switches]: --fixed-fps lets time run as fast as the machine can.
play() { XDG_DATA_HOME="$OUT/$1" timeout "${LIMIT:-1500}" godot --headless --verbose --fixed-fps 60 --path game -- --quality 0 --walk "${@:3}" >"$OUT/$2.log" 2>&1; }
one() {
  case $1 in
    tour) play tour tour 1 --events 3 ;;
    rough|clean|average|reformed|poor) play "$1" "$1" season --events 16 --style "$1" ;;
    two) play two two season --events 16 --style good --seasons 2 --level 0 ;;
    settings) play settings settings-1 set --real && play settings settings-2 kept --real ;;
    leave) play leave leave-1 leave --real && play leave leave-2 back --real ;;
    party2|party3|party4) play "$1" "$1" party --party "${1#party}" ;;
    badkeys) mkdir -p "$OUT/badkeys/Sootline"; echo '{"Players":[null]}' >"$OUT/badkeys/Sootline/input.json"; play badkeys badkeys leave --real ;;
    # Custom controls held by another program: the game says so, plays on and leaves the file alone.
    held) mkdir -p "$OUT/held/Sootline"; echo '{"Players":[]}' >"$OUT/held/Sootline/input.json"; flock "$OUT/held/Sootline/input.json" bash -c 'play held held leave --real'
      grep -q "told: .*holding the controls file" "$OUT/held.log" && [ "$(cat "$OUT/held/Sootline/input.json")" = '{"Players":[]}' ] || echo "walk FAILED held: the controls file was not left alone" >>"$OUT/held.log" ;;
    # A second copy of the game must not reach the title.
    second) mkdir -p "$OUT/second/Sootline"; LIMIT=60 flock "$OUT/second/Sootline/running.lock" bash -c 'play second second leave --real'
      grep -q "told: Sootline is already running" "$OUT/second.log" && ! ls "$OUT/second/Sootline/saves/"*.json >/dev/null 2>&1 && echo "walk passed second: it closed itself" >>"$OUT/second.log" ;;
    # Three games on one machine find each other and race, in real time because the network does. All of them must have seen the same tables.
    net) live() { XDG_DATA_HOME="$OUT/net-$1" timeout 400 godot --headless --verbose --max-fps 60 --path game -- --quality 0 --walk net --people 3 --name "$1" "${@:2}" >"$OUT/net-$1.log" 2>&1; }
      live Ann --role host & live Bob --role join --pilot vex &
      # The third one comes in by the join code instead of the search.
      for _ in $(seq 60); do code=$(grep -oP "walk code \K\S+" "$OUT/net-Ann.log") && break; sleep 1; done; live Cy --role join --code "$code" & wait
      seen() { grep -E "walk (table|at the end|duel:)" "$OUT/net-$1.log" | grep -v " ticks, "; } # Each machine draws its own number of frames, so those lines may differ.
      for n in Bob Cy; do [ -n "$(seen Ann)" ] && diff <(seen Ann) <(seen $n) >/dev/null || echo "walk FAILED net: $n saw another table than Ann" >>"$OUT/net-$n.log"; done ;;
    controls) play controls controls party --party controls ;;
    *) play "$1" "$1" "$1" ;;
  esac
}
export -f play one; export OUT LIMIT
[ $# -gt 0 ] || set -- tour duels retry broken trial modes practice paint files badkeys settings leave rough clean average reformed poor two party2 party3 party4 controls join acts held second net
printf '%s\n' "$@" | xargs -P "$JOBS" -I{} bash -c 'one {}'
bad=0
for f in "$OUT"/*.log; do
  n=$(basename "$f" .log); end=$(grep -oE "walk (passed|FAILED).*" "$f" | tail -1)
  # A walk must pass, and the game must leave without a word: no error, no warning, nothing left behind.
  # The broken race and the held file are meant, and one line about each is what we want.
  noise=$(grep -E "^(ERROR|WARNING|SCRIPT ERROR|SHADER ERROR|Unhandled)|Leaked instance|xception" "$f" | { case $n in broken) grep -vE "A test asked for|could not be built" ;; held) grep -v "input.json cannot be read" ;; *) cat ;; esac; } | wc -l)
  [[ $end == *passed* && $noise == 0 ]] || bad=1
  printf '%-12s %-60s %s\n' "$n" "${end:-did not end}" "$([ "$noise" = 0 ] && echo quiet || echo "$noise lines of trouble")"
done
exit $bad
