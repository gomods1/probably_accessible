#!/bin/sh
# From the store (or the main menu with "menu"): open the options, the mod's group, the Extra help page.
cd "$(dirname "$0")/.."
[ "$1" = menu ] || python tools/keys.py esc wait:1500 >/dev/null
sh tools/findto.sh "Options" 8; python tools/keys.py enter wait:2500 >/dev/null
sh tools/tabto.sh "Probably Accessible" >/dev/null; python tools/keys.py end wait:400 enter wait:1800 >/dev/null; sh tools/say.sh 1
