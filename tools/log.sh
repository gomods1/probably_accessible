#!/bin/sh
# Mod lines and errors from the BepInEx log.
grep -E "Probably Accessible|Error|Exception|FAILED|Warning" "/s/steam/steamapps/common/Probably Stolen/BepInEx/LogOutput.log" | tail -n ${1:-40}
