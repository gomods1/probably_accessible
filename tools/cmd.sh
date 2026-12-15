#!/bin/sh
# Send dev commands to the running mod (DEV build): tools/cmd.sh dump | state | eval
printf "%s\n" "$*" > "/s/steam/steamapps/common/Probably Stolen/BepInEx/plugins/ProbablyAccessible/dev-cmd.txt"
