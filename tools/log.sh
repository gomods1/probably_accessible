#!/bin/sh
# Mod lines and errors from the BepInEx log.
. "$(dirname "$0")/env.sh"
grep -E "Probably Accessible|Error|Exception|FAILED|Warning" "$G/BepInEx/LogOutput.log" | tail -n ${1:-40}
