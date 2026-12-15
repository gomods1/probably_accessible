#!/bin/sh
# useon.sh "<tool section>" "<tool prefix>" "<target section>" "<target prefix>": use one item on another
cd "$(dirname "$0")/.."
sh tools/tabto.sh "$1" >/dev/null; python tools/keys.py home wait:400 >/dev/null; sh tools/say.sh 1 | grep -q "$2" || sh tools/findto.sh "$2" 60 || exit 1
python tools/keys.py enter wait:900 >/dev/null; sh tools/say.sh 1 | grep -q " Use$" || sh tools/findto.sh "Use" 5; python tools/keys.py enter wait:900 >/dev/null
sh tools/tabto.sh "$3" >/dev/null; python tools/keys.py home wait:300 >/dev/null; sh tools/say.sh 1 | grep -q "$4" || sh tools/findto.sh "$4" 40
python tools/keys.py enter wait:2000 >/dev/null; sh tools/say.sh 5
