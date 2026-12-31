# Sourced by the other tools: G is the game folder (PS_GAME, or the first of the known places), PLUG the mod's folder in it.
G="${PS_GAME:-/s/steam/steamapps/common/Probably Stolen}"
[ -d "$G" ] || G="/c/Program Files (x86)/Steam/steamapps/common/Probably Stolen"
PLUG="$G/BepInEx/plugins/ProbablyAccessible"
