#!/usr/bin/env bash
# Films every take into artifacts/takes/<name>/film.mp4. The apps are the real samples, run through the real
# pipeline; what is scripted is the person: keys and mouse come from the scripts below. Needs Docker for the SSH take.
#   ./takes.sh            all of them          ./takes.sh code ssh     only these
set -euo pipefail
cd "$(dirname "$0")/../.."; root=$PWD; takes=$root/artifacts/takes; SIZE=120x34
[ $# -gt 0 ] || set -- agent code gallery paint places ssh
for s in Agent Code Gallery; do dotnet build samples/Unico.$s -c Release -v q --nologo | grep -E " error " || true; done

record() { # name, seconds, app, arguments...
  local name=$1 seconds=$2 app=$3; shift 3
  rm -rf "${takes:?}/${name:?}"; mkdir -p "$takes/$name"
  dotnet "samples/Unico.$app/bin/Release/net10.0/Unico.$app.dll" --dump --size $SIZE --seconds "$seconds" --record "$takes/$name/frames" "$@" >/dev/null 2>&1 || true
  python3 marketing/film/film.py "$takes/$name/frames" "$takes/$name/film.mp4"
}

for take in "$@"; do case $take in
  agent)   record agent 17 Agent --keys '{wait:1500}add a run button to the settings page\n' ;;
  paint)   record paint 12 Agent --paint ;;
  places)  record places 38 Agent --places ;;
  gallery) record gallery 13 Gallery --keys '{wait:1200}{click:5,4}{wait:500}{click:5,4}{wait:700}{click:3,6}{wait:700}{click:14,9}{wait:700}{click:4,11}{wait:700}{click:8,13}{wait:300}Ada Lovelace{wait:700}{click:24,19}{wait:1500}' ;;
  code)    # a folder of its own, so the tree does not change when the repository does
    demo=$HOME/unico-demo; rm -rf "${HOME:?}/unico-demo"; mkdir -p "$demo/samples"; cp README.md LICENSE "$demo/"; cp -R samples/Unico.Code samples/Unico.Gallery "$demo/samples/"; rm -rf "${demo:?}"/samples/*/bin "${demo:?}"/samples/*/obj
    record code 15 Code --dir "$demo" --keys '{wait:1200}{click:4,3}{wait:700}{click:6,4}{wait:700}{click:10,5}{wait:900}{wheel:60,10,3}{wait:500}{wheel:60,10,3}{wait:800}{click:34,12}{wait:400}{End}{wait:300}\n// typed in a terminal, over a WinUI visual tree{wait:1500}{click:31,1}{wait:1500}' ;;
  ssh)
    work=$root/artifacts/ssh-take; rm -rf "${root:?}/artifacts/ssh-take" "${takes:?}/ssh"; mkdir -p "$work/work/samples" "$takes/ssh"
    dotnet publish samples/Unico.Code -c Release -o "$work/code" -v q --nologo >/dev/null
    cp -R samples/Unico.Code "$work/work/samples/"; rm -rf "${work:?}/work/samples/Unico.Code/bin" "${work:?}/work/samples/Unico.Code/obj"; cp README.md LICENSE "$work/work/"
    ssh-keygen -q -t ed25519 -N "" -f "$work/id" -C unico-film; cp tools/ssh/Dockerfile "$work/"   # throwaway key
    docker build -q -t unico-ssh "$work" >/dev/null; docker rm -f unico-film >/dev/null 2>&1 || true
    docker run -d --name unico-film --hostname server -p 127.0.0.1:2223:22 -v "$work/code":/code:ro -v "$work/work":/work unico-ssh >/dev/null
    sleep 3; python3 marketing/film/ssh_take.py "$work/id" 2223 "$takes/ssh" || true; docker rm -f unico-film >/dev/null
    python3 marketing/film/term.py "$takes/ssh/session.log" "$takes/ssh/frames" >/dev/null; cp "$takes/ssh/marks.txt" "$takes/ssh/frames/"
    python3 marketing/film/film.py "$takes/ssh/frames" "$takes/ssh/film.mp4" ;;
  *) echo "no take called $take"; exit 1 ;;
esac; done
