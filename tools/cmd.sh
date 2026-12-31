#!/bin/sh
# Send dev commands to the running mod (DEV build): tools/cmd.sh dump | state | eval
. "$(dirname "$0")/env.sh"
printf "%s\n" "$*" > "$PLUG/dev-cmd.txt"
