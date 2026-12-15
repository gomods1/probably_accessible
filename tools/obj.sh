#!/bin/sh
# Focus the store object N steps up from the last one (the sleeping bag) and activate it.
cd "$(dirname "$0")/.."
sh tools/tabto.sh "Store, " > /dev/null
python tools/keys.py end wait:300 > /dev/null
i=0; while [ $i -lt $1 ]; do python tools/keys.py up wait:250 > /dev/null; i=$((i+1)); done
python tools/keys.py enter wait:${2:-1500} > /dev/null
