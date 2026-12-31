# Builds the release zip: BepInEx 5 (x64) + the Release plugin + prism.dll with its licences + README, laid out as
# the game folder. No game code or art is included, and the game folder is not touched (the build deploys to the stage).
# The payload is staged in release\ and zipped into dist\. Neither is committed: the plugin is built against the
# game's own DLLs, so it is built here rather than in CI.
# Needs vendor\BepInEx_win_x64_5.4.23.5.zip, vendor\prism\prism.dll (Prism 0.18.4) and the Prism release folder.
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$proj = Join-Path $root "ProbablyAccessible\ProbablyAccessible.csproj"

# One version everywhere: the csproj's must match the one the mod speaks.
$version = ([xml](Get-Content $proj -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if ((Get-Content (Join-Path $root "ProbablyAccessible\Plugin.cs") -Raw) -notmatch ('Version = "' + [regex]::Escape($version) + '"')) {
    throw "Plugin.cs and the csproj ($version) do not agree on the version"
}

$stage = Join-Path $root "release"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force $stage | Out-Null

# 1. BepInEx, checked against the digest of the official release.
$bepinex = Join-Path $root "vendor\BepInEx_win_x64_5.4.23.5.zip"
if (-not (Test-Path $bepinex)) { throw "Put BepInEx_win_x64_5.4.23.5.zip into vendor\ (https://github.com/BepInEx/BepInEx/releases)" }
if ((Get-FileHash $bepinex -Algorithm SHA256).Hash -ne "82f9878551030f54657792c0740d9d51a09500eeae1fba21106b0c441e6732c4") { throw "BepInEx zip: wrong SHA-256" }
Expand-Archive -Path $bepinex -DestinationPath $stage
Remove-Item (Join-Path $stage "changelog.txt") -Force # BepInEx's own
# Since game 1.0.2 the game calls Harmony.GetOriginalMethodFromStackframe when a game mod is activated. BepInEx's own HarmonyX 2.9 takes
# the place of the game's Harmony and lacks it: nobody could activate a mod that asks for capabilities. HarmonyX 2.10.2 has it and
# fits BepInEx's other libraries (every reference checked).
$harmony = Join-Path $root "vendor\HarmonyX.2.10.2.nupkg"
if (-not (Test-Path $harmony)) { throw "Put HarmonyX.2.10.2.nupkg into vendor\ (https://www.nuget.org/packages/HarmonyX/2.10.2)" }
if ((Get-FileHash $harmony -Algorithm SHA256).Hash -ne "a0982001346412f8088475c15895b0c651bf7d04cdb14f4be4ea7112c2164eb7") { throw "HarmonyX package: wrong SHA-256" }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$pkg = [IO.Compression.ZipFile]::OpenRead($harmony)
try { [IO.Compression.ZipFileExtensions]::ExtractToFile($pkg.GetEntry("lib/net35/0Harmony.dll"), (Join-Path $stage "BepInEx\core\0Harmony.dll"), $true) } finally { $pkg.Dispose() }

# 2. The plugin and prism.dll, deployed by the build into the stage.
$plugin = Join-Path $stage "BepInEx\plugins\ProbablyAccessible"
dotnet build $proj -c Release --no-incremental -nologo -v minimal "-p:PluginDir=$plugin"
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
foreach ($f in "ProbablyAccessible.dll", "prism.dll") { if (-not (Test-Path (Join-Path $plugin $f))) { throw "Missing in the stage: $f" } }
$bytes = [IO.File]::ReadAllBytes((Join-Path $plugin "ProbablyAccessible.dll"))
if ([Text.Encoding]::ASCII.GetString($bytes).Contains("ModDev")) { throw "The plugin holds DEV code" }

# 3. Prism's licences and notice travel with its binary.
$prism = if ($env:PRISM_PATH) { $env:PRISM_PATH } else { "C:\Users\Nitropc\code\libs\prism\prism-windows-x64" }
if (-not (Test-Path $prism)) { $prism = "P:\code\libs\prism\prism-windows-x64" }
Copy-Item (Join-Path $prism "NOTICE") (Join-Path $plugin "prism-NOTICE.txt")
Copy-Item (Join-Path $prism "LICENSES") (Join-Path $plugin "prism-LICENSES") -Recurse

Copy-Item (Join-Path $root "vendor\HarmonyX-LICENSE.txt") $plugin

# 4. The README, next to the plugin.
Copy-Item (Join-Path $root "README.md") $plugin

$dist = Join-Path $root "dist"
New-Item -ItemType Directory -Force $dist | Out-Null
$zip = Join-Path $dist "ProbablyAccessible-v$version.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Get-ChildItem $stage -Force | Compress-Archive -DestinationPath $zip
Write-Output "Created $zip"
Get-ChildItem $stage -Recurse -File -Force | ForEach-Object { $_.FullName.Substring($stage.Length + 1) }
