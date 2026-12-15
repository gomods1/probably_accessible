#!/bin/sh
cd "$(dirname "$0")/.."
# openit.sh "<section>" "<item prefix>" [lines]: focus the item, open its menu, Open, then walk the window
sh tools/tabto.sh "$1" >/dev/null; python tools/keys.py home wait:400 >/dev/null; sh tools/say.sh 1 | grep -q "$2" || sh tools/findto.sh "$2" 60 || exit 1
python tools/keys.py enter wait:900 home wait:300 enter wait:1500 >/dev/null; sh tools/say.sh 1 | cut -c14-
sh "tools/walk.sh" ${3:-8} | cut -c14- | uniq
