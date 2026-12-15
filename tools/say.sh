#!/bin/sh
# Tail of the mod's spoken-line log.
tail -n ${1:-20} "/s/steam/steamapps/common/Probably Stolen/BepInEx/plugins/ProbablyAccessible/ProbablyAccessible-speech.log"
