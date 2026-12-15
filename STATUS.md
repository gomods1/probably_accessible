# Status

## Current state (2026-12-15, session 5)
- Game build 1.0.1.5 (101-REV5); BepInEx 5.4.23.5; mod 0.1.0 DEV deployed; Prism 0.18.4 with NVDA. 28 hooks, 0 failed.
- Published on 2026-12-15 as v0.1.0: https://github.com/gomods1/probably_accessible (the zip and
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
- Translations: all 8 tables complete (1237 keys, tools/langdiff.py clean). it, ko, pt-BR fall back to English like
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
  *Helper classes' factories), waiting <mob|sec|hitman|cartel|lou>, bomb [ending], lottery <matches>.
- New tools: `walk.sh`, `mv.sh`, `openit.sh`, `useon.sh`, `goout.sh`, `visit.sh`, `scenario.sh`, `facecheck.py`,
  `extrahelp.sh [menu]` (opens the Extra help page).
- Notebook: not reachable in this build (only the StoreNotebook store object opens it, and no game code activates it).
  Mod paper books: no base-game content uses them; not looked at.

## Next steps
1. Full blindfold pass: a new run played only from the speech log, to an ending. Then a sighted pass of the same run.
   Neither has been done; everything so far was tested screen by screen.
2. Seen only in part: a finished 3D print (Gunsmith), the aug guide's new picture text, gene colours on an animal whose
   genes differ from its species (the test rat's were all at base; a seed's traits were heard in green and red).
   Mods page: "Review and enable" and anything that needs a Workshop mod.
3. After any English string change: translate the new or changed keys in all 7 tables (tools/langdiff.py).
4. Next release: bump the version in the csproj and Plugin.cs, then `installer/README.md`. Publishing is the user's call.
