#!/bin/sh
cd "$(dirname "$0")/.."
# goout.sh "<place>": from the closed store: Door, Yes, the backpack, the place, Travel
sh tools/tabto.sh "Store, " >/dev/null; sh tools/findto.sh "Door: Leave" 20; python tools/keys.py enter wait:2500 >/dev/null
sh tools/say.sh 2 | grep -q "Yes" || sh tools/findto.sh "Yes" 3; python tools/keys.py enter wait:3000 >/dev/null
sh tools/findto.sh "Select Backpack: Backpack" 4; python tools/keys.py enter wait:5000 >/dev/null
sh tools/say.sh 1 | grep -q "$1" || sh tools/findto.sh "$1" 5; python tools/keys.py enter wait:2500 >/dev/null; sh tools/say.sh 1; python tools/keys.py enter wait:${2:-10000} >/dev/null; sh tools/say.sh 6
