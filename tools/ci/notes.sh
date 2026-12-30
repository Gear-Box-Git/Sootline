#!/usr/bin/env bash
# Prints the notes for a release from CHANGELOG.md. Usage: tools/ci/notes.sh v1.0.0-rc.1. A candidate uses the section of the version it leads to.
# Fails if the tag is not the version in Directory.Build.props, or if the changelog has nothing to say.
set -euo pipefail
cd "$(dirname "$0")/../.."; want=${1#v}; have=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' Directory.Build.props)
[ "$want" = "$have" ] || { echo "the tag says $want, the project says $have" >&2; exit 1; }
text=$(awk -v v="${want%%-*}" '/^## /{on = ($2 == v)} on && !/^## /' CHANGELOG.md | sed -e '/./,$!d')
[ -n "$text" ] || { echo "CHANGELOG.md has no section ${want%%-*}" >&2; exit 1; }
[ "$want" = "${want%%-*}" ] || printf 'A candidate for %s, for testing.\n\n' "${want%%-*}"
printf '%s\n' "$text"
