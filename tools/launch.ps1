# Start Probably Stolen directly (not through Steam), windowed 1600x900, and print its PID. Kills a running instance first.
# SteamAppId (4348910) in the environment lets the exe initialise the Steam API without Steam's launcher (no steam_appid.txt needed).
$env:SteamAppId = "4348910"; $env:SteamGameId = "4348910"
Get-Process "Probably Stolen" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep 1
$g = if ($env:PS_GAME) { $env:PS_GAME } else { "S:\steam\steamapps\common\Probably Stolen" }
if (-not (Test-Path $g)) { $g = "C:\Program Files (x86)\Steam\steamapps\common\Probably Stolen" }
$p = Start-Process -FilePath "$g\Probably Stolen.exe" -WorkingDirectory $g -ArgumentList "-screen-fullscreen 0 -screen-width 1600 -screen-height 900" -PassThru
$p.Id
