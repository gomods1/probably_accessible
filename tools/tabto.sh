#!/bin/sh
# Press Tab until the spoken section starts with $1 (max 12 presses).
cd "$(dirname "$0")/.."
for i in 1 2 3 4 5 6 7 8 9 10 11 12; do
  python tools/keys.py tab wait:350 >/dev/null
  sh tools/say.sh 1 | grep -q "focus: $1" && { sh tools/say.sh 1; exit 0; }
done
echo "tabto: '$1' not found"; exit 1
