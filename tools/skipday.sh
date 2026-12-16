#!/bin/sh
# From a morning in the store (game running): open the shutter, ring every customer through with the bell, close the
# store, sleep, and end the day with the default overnight services. Prints the morning's speech.
# Story visitors (day 1's officer) cannot be rung away: their lines are advanced with Space. Exit 1 if the day would not end.
cd "$(dirname "$0")/.."
python tools/keys.py backspace wait:800 > /dev/null
sh tools/tabto.sh "Store, " > /dev/null
python tools/keys.py home wait:300 enter wait:7000 > /dev/null
closed=0; round=0
while [ $round -lt 6 ]; do
  i=0
  while [ $i -lt 5 ]; do
    python tools/keys.py b wait:3500 space wait:1200 space wait:1200 > /dev/null
    if sh tools/say.sh 6 | grep -qi "Hint: Close the store\|Nobody else is waiting"; then break; fi
    i=$((i+1))
  done
  sh tools/tabto.sh "Store, " > /dev/null
  python tools/keys.py home wait:500 enter wait:3500 > /dev/null
  if sh tools/say.sh 6 | grep -q "Store closed"; then closed=1; break; fi
  round=$((round+1))
done
if [ $closed = 0 ]; then echo "skipday: the store would not close"; sh tools/say.sh 6; exit 1; fi
sh tools/tabto.sh "Store, " > /dev/null
python tools/keys.py end wait:400 enter wait:2500 > /dev/null
sh tools/tabto.sh "End of Day" > /dev/null
python tools/keys.py end wait:300 up wait:300 enter wait:14000 > /dev/null
sh tools/say.sh 8
