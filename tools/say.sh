#!/bin/sh
# Tail of the mod's spoken-line log.
. "$(dirname "$0")/env.sh"
tail -n ${1:-20} "$PLUG/ProbablyAccessible-speech.log"
