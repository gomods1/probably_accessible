#!/bin/sh
# Launch the game and load the latest save from the main menu (Load Game, first save, Load Latest).
cd "$(dirname "$0")/.."
powershell -File tools/launch.ps1
sleep 18
python tools/keys.py down wait:300 enter wait:2500 enter wait:800 enter wait:17000 > /dev/null
sh tools/say.sh 2
