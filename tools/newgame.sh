#!/bin/sh
# From the main menu (focus on New Game): start a new game with defaults (Apprentice, no perks, Mark Up).
cd "$(dirname "$0")/.."
python tools/keys.py enter wait:2500 tab enter wait:2500 tab down enter wait:2500 tab tab enter wait:12000
sh tools/say.sh 4
