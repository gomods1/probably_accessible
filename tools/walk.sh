#!/bin/sh
# walk.sh <n> [key]: press a key n times (default down) and print what was said
cd "$(dirname "$0")/.."
# walk.sh N key: press key N times and print every new line
N0=$(wc -l < "/s/steam/steamapps/common/Probably Stolen/BepInEx/plugins/ProbablyAccessible/ProbablyAccessible-speech.log")
i=0; while [ $i -lt $1 ]; do python tools/keys.py ${2:-down} wait:${3:-200} >/dev/null || break; i=$((i+1)); done
tail -n +$((N0+1)) "/s/steam/steamapps/common/Probably Stolen/BepInEx/plugins/ProbablyAccessible/ProbablyAccessible-speech.log"
