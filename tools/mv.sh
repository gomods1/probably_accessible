#!/bin/sh
cd "$(dirname "$0")/.."
# mv.sh "<section>" "<item prefix>" "<destination prefix>": open the item's menu and use a move entry
sh tools/tabto.sh "$1" >/dev/null || { echo "no section $1"; exit 1; }
sh tools/findto.sh "$2" 70 || exit 1
python tools/keys.py enter wait:600 >/dev/null
sh tools/say.sh 1 | grep -q "Move, " || python tools/keys.py tab wait:400 >/dev/null
sh tools/findto.sh "$3" 12 || { python tools/keys.py backspace wait:400 >/dev/null; exit 1; }
python tools/keys.py enter wait:1200 >/dev/null; sh tools/say.sh 2 | grep -v "focus: $3"
sh tools/say.sh 1 | grep -q " cannot go to \|no room" && python tools/keys.py backspace wait:400 >/dev/null
exit 0
