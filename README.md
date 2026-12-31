# Probably Accessible

A screen reader mod for Probably Stolen (Steam, build 1.0.2.2, "102-Rev2"). It reads the whole game through your screen reader
(NVDA, JAWS and others, through Prism; Windows speech when no screen reader runs) and gives every screen a keyboard
navigation. It only reads and moves focus: it does not change how the game plays.

## Install

### With the installer (recommended)
Download `ProbablyStolenAccessibilityInstaller.exe` from the
[latest release](https://github.com/gomods1/probably_accessible/releases/latest) and run it. It finds the game through
Steam (or lets you browse to the folder), downloads the newest version of the mod and puts it in the game folder
together with BepInEx, the loader it needs. Run it again later to update or uninstall. It works with your screen
reader; `--cli` gives a terminal version.

### By hand
Download `ProbablyAccessible-v<version>.zip` from the same page and unzip it into the game folder, the one that holds
`Probably Stolen.exe` (in Steam: Manage, Browse local files), so that `winhttp.dll` sits next to the exe. BepInEx
5.4.23.5 x64 is already inside.

### Starting
Start the game from Steam. You hear "Probably Accessible", its version and "loaded", then the main menu. Press F1 on
any screen for its keys.

If you hear nothing, look in `BepInEx\LogOutput.log` inside the game folder for lines with "Probably Accessible". If
that file does not exist, BepInEx did not start: check that `winhttp.dll` is next to `Probably Stolen.exe`.

To remove the mod, run the installer and choose Uninstall, or delete `BepInEx\plugins\ProbablyAccessible`. Your saves
do not depend on it.

## Keys
Every screen uses the same keys:

| Key | Does |
|---|---|
| Tab, Shift+Tab | Next or previous section (a panel, a counter, a list) |
| Up, Down, Home, End | Items in the section |
| Left, Right | Change a slider or a choice |
| Enter | Use the item; on an item of the store, open its actions |
| Backspace | Back, or close the panel |
| Escape | The game's pause menu; puts back an item you are holding |
| Ctrl+Up, Ctrl+Down | Read the focused thing's details line by line (prices, risks, descriptions, tooltips) |
| Ctrl+Left, Ctrl+Right | Switch between the Details, Events, Dialogue, Status and Help lists |
| F1 | Help for the screen you are on |

In the store:

| Key | Does |
|---|---|
| M | Your money |
| T | Day, rent due, whether the store is open |
| C | Who is at the counter, and what they look like |
| Ctrl+Enter, Shift+Enter, Ctrl+Shift+Enter | The game's quick moves: to the inventory, the display case, the negotiation counter |
| Digits | Dial, while the telephone has focus |

The game's own keys keep working: B bell (hold it to send the customer away), Space advance dialogue, O hint overlay,
K options, F5 save (while nobody is at the counter or in line). The item keys act on the focused item instead of the one under the mouse: S sort, Delete trash, P pin,
1 to 9 the tool in that toolbox slot. Items turn by themselves when that makes them fit. Do not press Alt+Enter: it
switches the game's fullscreen mode.

Some items work on what they touch (a PowerBloc charges the batteries next to it). "Choose its exact position", in an
item's actions, lists every position where it fits, turned every way, with everything it would touch there.

## What it reads
- Menus, new game, load game (every save and its earlier days), options with key rebinding.
- The Mods page: each game mod with its author, versions and warnings, what can be done with it, and its settings.
  To activate a mod that asks for permissions, and to turn developer mode on, the game accepts only a real mouse click,
  so that no mod can answer for you. Enter puts the mouse pointer on that button; then press the left mouse button, or
  your screen reader's left click key.
- The credits, and a description of the picture behind the main menu.
- The store: every object, the counters, the display case, the inventory, the fixtures, open panels and windows.
- Items: name, price and estimated worth on focus; details hold the game's whole tooltip (stolen heat, contraband,
  condition, features, what you paid).
- Customers: who comes and leaves, what they look like and how they move, what they say, the choices you have. Every
  customer is described with the same kind of details (face, eyes, mouth, clothes, anything at the side of the head,
  movement). The mod does not tell you when something is unusual: spotting it is your part, as in the game.
- What each item's picture shows ("Looks:", in its details).
- Where each item lies in its storage, what it touches, and its shape when it is not a plain rectangle.
- Negotiation: each item's price, what you paid, the total against the budget or your funds.
- The store's looks: the poster on the wall, and the decorations (chosen on the calendar's Decoration tab), each described.
- End of day services, the morning report, the calendar, reputation, the clientele board, the recorder, the phone.
- Going out at night: the transit map, places, scavenging and what you found, pockets and backpack.
- Counterfeit checks: under the magnifying glass each part of the item (lettering spelled letter by letter, logo,
  seal, colours, chip...) is described in the same words as the example pictures of the game's handbooks, so you can
  compare them yourself. The mod never says whether an item is genuine; the issue boxes and Confront work as in the
  game, and the result is read.
- Risk: each item says when it is stolen or contraband. Security arrivals, the alarm, items taken by an inspection,
  the shotgun, and the morning report's bad news ("Bad:", "Warning:", "Good:") are spoken. A list of all your risky
  goods is optional: see Extra help below.
- Documents and tools: handbooks and guides (pages turn with Left and Right), the newspaper with each article's price
  effects, the notebook, the wanted list (each poster described from the poster), the computer's requests, Wild's
  network, the commissary, the exchange, the labeler, the scanners, scratch tickets, machines.
- Ruined machines: what each part touches, which way each wire runs, and what your tools take off.
- Animals, fish and plants: age, health, hunger, marks, and with a gene scanner the colour of each gene or trait.
- The end of a run: the game-over screen and the run summary with every figure and chart.

## Languages
The mod speaks the game's language: English, French, German, Spanish, Polish, Russian, Japanese and Simplified
Chinese. In Italian, Korean and Brazilian Portuguese, which the game itself only partly translates, it speaks English.

## Settings
In the game's Options, the last group, "Probably Accessible": whether new focus cuts off speech, the position in lists,
reading dialogue, announcing customers, describing customers, notifications, tutorial hints, money changes, machine
readings as they change, and what items are worth. Changes apply at once.

### Extra help
The last item of that group opens a page of aids that do some of the searching for you. They make the game easier, so
they are all off unless you turn them on:
- List stolen and contraband goods: a store section with every risky item you own and where it is.
- Count stolen and contraband goods: each counter, the inventory and the display case say how many they hold.
- List goods the customer buys: a store section with the goods you own that the customer at the counter accepts. The
  game itself shows this only once an item is on the counter.

None of them names or counts what is inside a box you have not opened.

## Tips
- The Report button and the shotgun ask for a second Enter within three seconds, like the game's short hold.

## State of this version
The whole game has been tested with the mod. If something is silent, wrong or hard to reach, please open an
[issue](https://github.com/gomods1/probably_accessible/issues) and say which screen you were on.

## Building
You need the game, the .NET SDK, `vendor\prism\prism.dll` (from the Windows x64 release of
[Prism](https://github.com/ethindp/prism) 0.18.4, `dynamic\release\bin`) and BepInEx in the game folder. Set `PS_GAME`
if the game is not in the default folder of the csproj. `dotnet build ProbablyAccessible -c Release` builds and copies
the mod into the game; `package.ps1` makes the release zip (see `installer/README.md`). The zip carries BepInEx with
[HarmonyX](https://github.com/BepInEx/HarmonyX) 2.10.2 in place of its own 2.9, because the game (since 1.0.2) calls a
function that 2.9 lacks when a game mod is activated.
