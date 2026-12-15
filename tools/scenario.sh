#!/bin/sh
# From nothing: launch, New Game, the given specialization (name prefix), no perks, Mark Up, and start. scenario.sh Gunsmith
cd "$(dirname "$0")/.."
powershell -File tools/launch.ps1 > /dev/null
sleep 25
python tools/keys.py enter wait:2500 > /dev/null
[ "$1" = Apprentice ] || sh tools/findto.sh "$1" 12 || exit 1
python tools/keys.py enter wait:1200 enter wait:2500 tab wait:300 down wait:300 enter wait:2500 tab wait:300 tab wait:300 enter wait:${2:-16000} > /dev/null
sh tools/say.sh 8
