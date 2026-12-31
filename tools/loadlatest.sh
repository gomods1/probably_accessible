#!/bin/sh
# English only: launch the game and load the latest save from the main menu (Load Game, first save, Load Latest).
# Waits for what the mod says, never for a fixed time: keys sent too early walk the main menu.
. "$(dirname "$0")/env.sh"
cd "$(dirname "$0")/.."
L="$PLUG/ProbablyAccessible-speech.log"
powershell -NoProfile -File tools/kill.ps1; i=0; while ! rm -f "$L" 2>/dev/null && [ $i -lt 10 ]; do sleep 0.5; i=$((i+1)); done
until_said() { i=0; while [ $i -lt $2 ]; do grep -q "$1" "$L" 2>/dev/null && return 0; sleep 0.5; i=$((i+1)); done; echo "loadlatest: '$1' not heard"; exit 1; }
powershell -NoProfile -ExecutionPolicy Bypass -File tools/launch.ps1
until_said "focus: Menu" 80
# A key sent during the menu's fade is lost: press Down until Load Game has the focus, only then Enter.
i=0; while [ $i -lt 6 ] && ! tail -1 "$L" | grep -q "focus: Load Game"; do sleep 1; python tools/keys.py down wait:300 > /dev/null; i=$((i+1)); done
tail -1 "$L" | grep -q "focus: Load Game" || { echo "loadlatest: Load Game not reached"; exit 1; }
python tools/keys.py enter wait:500 > /dev/null
until_said "focus: Saves" 20; sleep 1
python tools/keys.py enter wait:900 enter > /dev/null
# Anything else on screen and the next keys would walk the save list (they deleted test saves once): stop here.
until_said "event: Store\." 60; sleep 1.5
sh tools/say.sh 2
