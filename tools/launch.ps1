# Start Probably Stolen directly (not through Steam), windowed 1600x900, and print its PID. Kills a running instance first.
# steam_appid.txt (4348910) in the game folder lets the exe initialise the Steam API without Steam's launcher (dev only, never shipped).
Get-Process "Probably Stolen" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep 1
$g = "S:\steam\steamapps\common\Probably Stolen"
$p = Start-Process -FilePath "$g\Probably Stolen.exe" -WorkingDirectory $g -ArgumentList "-screen-fullscreen 0 -screen-width 1600 -screen-height 900" -PassThru
$p.Id
