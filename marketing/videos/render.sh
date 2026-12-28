#!/usr/bin/env bash
# Render every film (or the ones named) into artifacts/films. Needs the takes in artifacts/takes; see ../README.md.
# FILM_LANG=es ./render.sh renders the Spanish films into artifacts/films/es (the opening has no words, so it has no Spanish one).
set -euo pipefail
cd "$(dirname "$0")"; root="$(cd ../.. && pwd)"; lang="${FILM_LANG:-en}"; out="$root/artifacts/films"; say=narration; [ "$lang" = en ] || { out="$out/$lang"; say="narration-$lang"; }
mkdir -p "$out"; box="$(mktemp -d)"; trap 'rm -rf "${box:?}"; FILM_LANG= node timeline.mjs >/dev/null' EXIT   # timeline.json in git is the English one
node timeline.mjs
# Only the films and the sound go into the bundle, not the thousands of recorded frames next to them.
mkdir "$box/public"; cp -R "$root/artifacts/takes/$say" "$box/public/narration"; cp "$root"/artifacts/takes/music-*.wav "$box/public/"
mkdir "$box/public/chefs"; cp "$root"/marketing/presentation/assets/chefs-*.png "$box/public/chefs/" 2>/dev/null || true   # the opening's screenshots, see ../README.md
for film in "$root"/artifacts/takes/*/film.mp4; do take="$(basename "$(dirname "$film")")"; mkdir "$box/public/$take"; cp "$film" "$box/public/$take/"; done
npx remotion bundle src/index.ts --public-dir="$box/public" --out-dir="$box/b" >/dev/null
if [ "${1:-}" = stills ]; then shift; for spec in "$@"; do npx remotion still "$box/b" "${spec%@*}" "$out/still-${spec%@*}-${spec#*@}.png" --frame="${spec#*@}" --log=error; done; exit; fi   # ./render.sh stills movie@300
[ $# -gt 0 ] || { [ "$lang" = en ] && set -- movie opening opening-reel short-{ssh,code,line,agent,paint} || set -- movie short-{ssh,code,line,agent,paint}; }
for film in "$@"; do npx remotion render "$box/b" "$film" "$out/$film.mp4" --crf=20 --log=error; echo "$film $(ffprobe -v error -show_entries format=duration,size -of csv=p=0 "$out/$film.mp4")"; done
