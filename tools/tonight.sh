#!/bin/sh
# From the morning save: open the store, rush every customer through with the bell, close the store.
cd "$(dirname "$0")/.."
sh tools/loadlatest.sh > /dev/null
python tools/keys.py backspace wait:800 > /dev/null
sh tools/tabto.sh "Store, " > /dev/null
python tools/keys.py home wait:300 enter wait:8000 > /dev/null
for round in 1 2 3; do
  i=0; while [ $i -lt 8 ]; do python tools/keys.py b wait:5000 > /dev/null; i=$((i+1)); done
  sh tools/tabto.sh "Store, " > /dev/null
  python tools/keys.py home wait:500 enter wait:3000 > /dev/null
  if sh tools/say.sh 3 | grep -q "Store closed"; then echo "closed"; exit 0; fi
done
echo "not closed"
