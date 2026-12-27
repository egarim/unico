#!/usr/bin/env bash
# Proves "SSH into your Uno app": builds a Linux box with no display (just .NET and sshd), logs in over a real
# SSH session with a terminal, runs the gallery there, tabs to a button and presses Space, then ticks a check box with a mouse click. Needs Docker.
set -euo pipefail
cd "$(dirname "$0")/../.."
work=artifacts/ssh; rm -rf $work; mkdir -p $work
dotnet publish samples/Unico.Gallery -c Release -o $work/gallery -v q
ssh-keygen -q -t ed25519 -N "" -f $work/id -C unico-ssh-test   # throwaway key, lives only in artifacts/
cp tools/ssh/Dockerfile $work/
docker build -q -t unico-ssh $work >/dev/null
docker rm -f unico-ssh >/dev/null 2>&1 || true
docker run -d --name unico-ssh -p 127.0.0.1:2222:22 -v "$PWD/$work/gallery":/gallery:ro unico-ssh >/dev/null
trap 'docker rm -f unico-ssh >/dev/null' EXIT
sleep 3
python3 tools/ssh/drive.py $work/id /gallery/Unico.Gallery.dll '\t| |\x1b[<0;5;7M|\x1b[<0;5;7m' "[x] Remember me" "Save pressed 1 time" | tee $work/result.txt
! grep -q "False$" $work/result.txt && grep -q "restored: True" $work/result.txt
