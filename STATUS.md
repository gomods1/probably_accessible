# Status

## Current state (2026-12-31, session 6)
- Game build 1.0.2.2 (102-Rev2); BepInEx 5.4.23.5 with HarmonyX 2.10.2; mod 0.3.0; Prism 0.18.4 with NVDA. 29 hooks, 0 failed.
- Published as v0.1.0 (2026-12-15), v0.2.0 (2026-12-16), v0.2.1 (2026-12-18) and v0.3.0 (2026-12-31): https://github.com/gomods1/probably_accessible (the zip and
  `ProbablyStolenAccessibilityInstaller.exe`, built from `../installer`, entry 18). How to release: `installer/README.md`.
  The release build was checked in a clean copy of the game (installer, start, 28 hooks, main menu, credits); a save
  was not loaded with it.
- Verified in game (sessions 1-5): menus, new game, load game, the store loop on days 1-23, trading of every kind,
  end of day, morning report, going out at night (dumping ground, Commissary, Dr. Jackson, a place added by a game mod), Lou's visits,
  the operative chain, gun modding, the shootout, inspections, loans, endings and the run summary; scenario starts
  Gunsmith, Chemist, Junker, Rat Wrangler, Aquafarmer. Details per screen: PLAYTEST.md.
- Customer descriptions are NEUTRAL by design (user's rule, 2026-12-15): every customer gets the same kind of facts
  (eyes, mouth, side of the head, movement), nothing says who is ordinary and who is not. 18 augmented portraits reuse
  the sentence of their ordinary twin (`Game/FaceTable.cs`). After touching portraits run `tools/facecheck.py`.
- Extra help (opt-in, user's rule 2026-12-15): `Screens/ExtraHelpScreen.cs`, a real game window opened from the last item
  of the mod's options group. Three aids, all off by default: flagged goods list, counts per place, goods the customer
  buys. New aids go there. The mod's group also has switches for position, hints, money, live readings and worth.
- Translations: all 8 tables complete (2001 keys, tools/langdiff.py clean). it, ko, pt-BR fall back to English like
  the game.
- Main menu pages reworked on 2026-12-15: `Screens/ModsScreen.cs` (Mods page, a mod's settings, the boxes the game draws
  outside its window system), `Screens/CreditsScreen.cs`, `WelcomeScreen`, the picture behind the menu. See PLAYTEST.md.
- **The live saves are the user's** (reset to no saves on 2026-12-15; the user turned Steam Cloud off for the game). Test only with
  `tools/saves.sh use <NN>` before and `tools/saves.sh back` after, game closed. `loadlatest.sh`, `newgame.sh`,
  `scenario.sh` and `skipday.sh` act on whatever is live.
- Save library: `C:\Users\Nitropc\code\mods\probably_inaccessible-saves\` (README.md there lists every folder):
  01 to 07 = one run on days 2, 3, 19, 20, 21 (mortgage due), 22, 23; 08 = the scenario starts; 09 = all of it at the reset.
- DEV commands (`tools/cmd.sh`, one at a time: a second one sent within a second replaces the first): dump, state,
  eval, sprites, give <id> [n], flag, givestack, fill, cash, favor, wild, commissary, shotgun, toybox <id> (an unopened
  box like Lou's with that item), modcfg <mod id> (settings for an installed game mod), modloc (adds a night
  place the way a game mod does), gameover <ending> (screen only), next <StoreClient factory> [args] (also finds the
  *Helper classes' factories), waiting <mob|sec|hitman|cartel|lou>, bomb [ending], lottery <matches>,
  hint <bargain|bargain2|nightly> [off] (the tutorial hints that sit on a tablet).
- New tools: `walk.sh`, `mv.sh`, `openit.sh`, `useon.sh`, `goout.sh`, `visit.sh`, `scenario.sh`, `facecheck.py`,
  `extrahelp.sh [menu]` (opens the Extra help page).
- Notebook: not reachable in this build (only the StoreNotebook store object opens it, and no game code activates it).
  Mod paper books: no base-game content uses them; not looked at.

- **Heard in the game on 2026-12-15 (evening), details in PLAYTEST.md:** item pictures ("Looks: ...", 704 pictures), tutorial
  hints and notes with keys instead of mouse wording (8 languages), bargain and night service hints, scratch tickets, the
  one-list item menu, S, Delete, P and 1-9 on the focused item, bell and shutter lines, part of a stack. The Transfer
  button now clears the "Items move one at a time" hint.
- Built, not heard: the hints for the display case, closing the store and sleeping; the display case and inspection notes.
- **Exact positions, 2026-12-16** (asked for by the user): "Choose its exact position" in the item menu and "Choose the exact position
  here" while holding. Heard in the game: PowerBloc, Repackager, recycler modules, eel tank, reactor, ruined machine, ammo press,
  toolbox slots, battery slots, pockets, backpack and ground outside, part of a stack, Backspace and Escape, all 8 languages.
  Effects after a night: a battery touching the PowerBloc charged 1 to 3, two others stayed at 1; heat fell 18 points for an item
  touching nothing and 34 for one with two sides on a powered Repackager. `postest`: every item, up to 2030 item-grid pairs, 0 faults.
- **Tester's feedback, fixed 2026-12-16**: the trade tablet took the focus after the first quick move, so the next press acted on the
  item just placed. Focus now stays in the list; heard with a buyer and with a seller, down to an empty list.
- All of this is in v0.2.0. Its zip has the same layout as 0.1.0, so the installer exe is the same one. The 0.2.0 release build was
  only started in a clean copy of the game (loaded, main menu, save list); no save was loaded with it. `package.ps1` needs pwsh 7.
- More DEV commands: postest [tries] [id], shapes, drain (batteries to 1), giveeffect <module> <effect>, givestolen <id> <heat>,
  clearstore (empties the inventory and your counter: test saves only).

- **Tester's feedback, 2026-12-18, in v0.2.1** (wanted sheet said less than the counter, so a wanted visitor went unnoticed):
  the nine poster texts now give all the sheet draws (mouth, skin, hair parting, scar, earpiece, collar) in the counter's words, with a
  note that the pictures are grey. All 221 portraits compared with the art again: 5 mouths and one hidden eye corrected in `FaceTable.cs`
  (an officer had "slight smile" while drawn with a straight mouth), scars or marks added to 7 ordinary portraits, 8 wanted ones reworded.
  Someone already waiting at opening also gets the bubble colour. Heard in English: the whole sheet, wanted 2, 4 and 5 arriving. Not
  heard: the other languages, the waiting line.

- **Picture texts reviewed against the art, 2026-12-31** (asked for by the user; in v0.3.0): all 221 portraits, the 9
  posters, 730 item pictures, the inspection tray, handbooks, scratch tickets, bubbles, menu and ending pictures. 243 English lines
  changed, all 7 translations follow. Give-aways removed: the side-of-the-head line only the augmented had, "Bald man" only for wanted people,
  "lighter / paler / darker" on the tinted cigarette boxes, "staring". Wrong facts fixed: the Davre badge is a spoon (no fork and knife), the
  "D D" badge has nothing over it, damaged hands have three broken fingertips, 50 eye rows and 19 mouths. Skin words follow one scale.
  Blind test on the texts alone: 9 of 9 wanted people matched, 18 of 18 augmented found. New tool `itemsheets.py`; `facecheck.py` checks more.
- This was done on another machine: game in `C:\Program Files (x86)\Steam\steamapps\common\Probably Stolen` (portraits identical to the ones
  described). The tools find the game on both machines (`tools/env.sh`, or set `PS_GAME`). `tools/drive.py` runs a whole test in one go and
  stops by itself when another window is in front; `loadlatest.sh` waits for what the mod says.
- **Game 1.0.2.2 covered, 2026-12-31** (asked for by the user: "fix everything in this update"). Heard in the game, in English: Santa's visit with
  donations (total said) and his gift left on the counter, gifts opened, posters hung and described, the calendar's Decoration tab with
  every choice described, Wild's Decoration tab, saving from the pause menu and with F5, autosave options, Georgio in the spacesuit, the
  customer's counter kept by a save, the wanted list, an augmented customer, John Smith, a food stamp on the tray, a game mod activated and developer
  mode turned on with the player's own click. Not heard: the "leave without saving" question, an autosave happening by itself, the
  Christmas Eve gift, a save loaded with the store open, the other languages. Armour plates have texts in the game but no items yet.

## Next steps
0. Hear the few lines named as not heard above (test saves: `tools/saves.sh`), the update's lines named as not heard, and the picture texts in the other languages.
1. Full blindfold pass: a new run played only from the speech log, to an ending. Then a sighted pass of the same run.
   Neither has been done; everything so far was tested screen by screen.
2. Seen only in part: a finished 3D print (Gunsmith), the aug guide's new picture text, gene colours on an animal whose
   genes differ from its species (the test rat's were all at base; a seed's traits were heard in green and red).
   Mods page: "Review and enable" and anything that needs a Workshop mod.
3. After any English string change: translate the new or changed keys in all 7 tables (tools/langdiff.py).
4. Next release: bump the version in the csproj and Plugin.cs, then `installer/README.md`. Publishing is the user's call.
