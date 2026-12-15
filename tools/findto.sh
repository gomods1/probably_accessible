#!/bin/sh
# In the current section, press Home then Down until the focused item starts with $1 (max ${2:-40} presses).
cd "$(dirname "$0")/.."
python tools/keys.py home wait:300 >/dev/null
sh tools/say.sh 1 | grep -q "focus: \(.*items\. \)\?$1" && { sh tools/say.sh 1; exit 0; }
i=0
while [ $i -lt ${2:-40} ]; do
  python tools/keys.py down wait:220 >/dev/null
  sh tools/say.sh 1 | grep -q "focus: $1" && { sh tools/say.sh 1; exit 0; }
  sh tools/say.sh 1 | grep -q "\. last$\|only item$" && break
  i=$((i+1))
done
echo "findto: '$1' not found"; exit 1
