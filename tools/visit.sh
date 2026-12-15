#!/bin/sh
cd "$(dirname "$0")/.."
# visit.sh "<factory args>" <dialogue presses> : bring a visitor and advance the dialogue with Space
L="/s/steam/steamapps/common/Probably Stolen/BepInEx/plugins/ProbablyAccessible/ProbablyAccessible-speech.log"
N0=$(wc -l < "$L"); sh tools/cmd.sh "next $1"; sleep 1; python tools/keys.py b wait:5500 >/dev/null
i=0; while [ $i -lt $2 ]; do python tools/keys.py space wait:${3:-1500} >/dev/null; i=$((i+1)); done
tail -n +$((N0+1)) "$L"
