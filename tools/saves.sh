#!/bin/sh
# The live save folder belongs to the player (since the reset of 2026-12-15). Test saves go in and out only with this:
#   saves.sh use <library folder prefix>   set the live saves aside, then put a library folder's saves in (07, 08...)
#   saves.sh back                          remove the test saves and put back what was set aside
#   saves.sh list                          what is live, what is set aside, what the library holds
# LIVE and LIB can be overridden (to try the script on a dummy folder).
LIVE="${LIVE:-$(cygpath "$LOCALAPPDATA")/../LocalLow/Questing Goose Studio/Probably Stolen}"
LIB="${LIB:-$(cd "$(dirname "$0")/../.." && pwd)/probably_inaccessible-saves}" # beside the project
HELD="$LIB/_player_set_aside"
if [ "$1" != list ] && tasklist 2>/dev/null | grep -qi "probably stolen"; then echo "close the game first"; exit 1; fi
files() { find "$1" -maxdepth 1 \( -name 'save_*.es3' -o -name 'saves_index.es3' -o -name 'SaveFile.es3' \); }
copy() { # copy <from> <to>, verified
  files "$1" | while IFS= read -r f; do cp -p "$f" "$2/" && cmp -s "$f" "$2/$(basename "$f")" || { echo "copy failed: $f"; exit 1; }; done
}
case "$1" in
  use)
    src=$(ls -d "$LIB/$2"* 2>/dev/null | head -1); [ -n "$2" ] && [ -d "$src" ] || { echo "no library folder $2"; exit 1; }
    [ -e "$HELD" ] && { echo "test saves are already in (the player's are set aside): run 'saves.sh back' first"; exit 1; }
    mkdir "$HELD" && copy "$LIVE" "$HELD" || exit 1
    cp -rp "$HELD" "$LIB/player_$(date +%Y-%m-%d_%H%M%S)" # a second copy, never removed by this script
    files "$LIVE" | while IFS= read -r f; do rm -f "$f"; done
    copy "$src" "$LIVE" && echo "in: $(basename "$src")";;
  back)
    [ -d "$HELD" ] || { echo "nothing set aside"; exit 1; }
    files "$LIVE" | while IFS= read -r f; do rm -f "$f"; done
    copy "$HELD" "$LIVE" && rm -r "$HELD" && echo "the player's saves are back";;
  list)
    echo "live:"; files "$LIVE" | sed 's|.*/|  |'; [ -d "$HELD" ] && { echo "set aside:"; files "$HELD" | sed 's|.*/|  |'; }; echo "library:"; ls "$LIB" | sed 's/^/  /';;
  *) sed -n 2,7p "$0";;
esac
