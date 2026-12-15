# Installer

`ProbablyStolenAccessibilityInstaller.exe` is the one-click installer attached to every GitHub release. It finds the
game through Steam (with a Browse fallback), downloads the latest release zip of this repository, extracts it into
the game folder, checks that every file landed, records the installed version, and uninstalls cleanly. It works with
a screen reader, and `--cli` gives a terminal flow.

It is built from the shared installer codebase of the accessibility mods (`mods\installer`: one `Game` entry per game
in `src/games.rs`, `src/bin/probablystolen.rs` as the entry point). It reads the release list at run time, so it only
needs rebuilding when the zip's layout or the uninstall list changes: run `build_installer.bat` there and copy the
new exe over this one.

## Making a release

1. Set the version in `ProbablyAccessible/ProbablyAccessible.csproj` and `ProbablyAccessible/Plugin.cs`, and commit.
2. `.\package.ps1` builds the Release plugin and writes `dist\ProbablyAccessible-vX.Y.Z.zip`, laid out as the game
   folder: BepInEx 5.4.23.5 x64, the plugin, `prism.dll` with its licences, the README.
3. `git tag vX.Y.Z`, `git push origin main vX.Y.Z`, then
   `gh release create vX.Y.Z dist\ProbablyAccessible-vX.Y.Z.zip installer\ProbablyStolenAccessibilityInstaller.exe`.

The plugin is built against the game's own DLLs, which are not redistributable, so releases are built locally rather
than in CI. The installer takes the first `.zip` of a release: attach exactly one.
