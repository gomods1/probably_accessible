# Probably Accessible: a screen reader mod for Probably Stolen

Playbook: the game-mod-* skills (game-mod-core first). Genre: none (trading/management sim): base skills plus
game-mod-gameplay. Tier: [managed], Unity 2021.3.45 Mono x64, navigation tier C (the game has no keyboard focus
anywhere; the mod owns navigation).

Read `STATUS.md` first in every session.

## Game and build
- Game: `S:\steam\steamapps\common\Probably Stolen` (another machine since 2026-12-31: `C:\Program Files (x86)\Steam\steamapps\common\Probably Stolen`, set `PS_GAME`), Steam AppID 4348910, build 1.0.2.2 ("VERSION 102-Rev2") since 2026-12-31.
- Launch the exe directly (`tools/launch.ps1`, uses `steam_appid.txt`), never through Steam.
- Saves: `%LOCALAPPDATA%\..\LocalLow\Questing Goose Studio\Probably Stolen\` (`save_N.es3`, `saves_index.es3`,
  `SaveFile.es3`, history files `save_N_dayD_*.es3`). Autosave after sleeping only. Save library:
  `C:\Users\Nitropc\code\mods\probably_inaccessible-saves\` (01_day2_morning, 02_day3_morning).
- The game's own mod loader refuses native code: the mod uses BepInEx 5.4.23.5 x64 + HarmonyX.
- Decompiled source (gitignored, never shipped): `game/Assembly-CSharp/`. Map of the game: `docs/GAME_MAP.md`.

## Build and deploy
- `dotnet build ProbablyAccessible/ProbablyAccessible.csproj -c Debug` (DEV build: dev commands, `ModDev.cs`) deploys
  to `BepInEx/plugins/ProbablyAccessible/`. Release: `-c Release` (no DEV code).
- Release zip: `package.ps1` (does not touch the game folder); steps in `installer/README.md`. Repo: gomods1/probably_accessible.
- The csproj compiles against the publicized game assembly (private members are accessible).
- Speech: Prism 0.18.4 (`vendor/prism`, PrismConfig v4), NVDA backend on this machine.
- Logs: BepInEx `LogOutput.log`; mod speech log `plugins/ProbablyAccessible/ProbablyAccessible-speech.log`
  (`tools/say.sh N` prints the last N lines); events log beside it.

## Dev tools (`tools/`)
- `launch.ps1` (prints PID), `kill.ps1`, `keys.py` (scancodes; `lctrl+lshift+enter`, `wait:ms`, `click:x,y`),
  `shot.py out.png half|full`, `say.sh N`, `tabto.sh <section prefix>`, `obj.sh N` (activate the store object N up
  from the sleeping bag), `loadlatest.sh` (launch + load latest save), `tonight.sh` (load, open store, rush customers,
  close), `newgame.sh`, `skipday.sh` (play a day through and sleep), `findto.sh <label prefix>` (Down until the focused item
  matches: positions shift as the rats breed), `cmd.sh dump|state|eval|sprites <dir>|next|waiting|bomb...` (DEV commands;
  output in the plugin folder; list in STATUS.md),
  `extract_sprites.py` (UnityPy export of sprites by name).

## Architecture (ProbablyAccessible/)
- `Plugin.cs` / `Controller.cs`: startup, per-frame update (Navigator, hints, status ticks, phone, Later).
- `Core/`: Log, Loc (Lang/<code>.txt tables, follows the game's locale), Keys, InputGate (hides claimed keys from
  `Input.GetKey*`/`anyKeyDown`), Settings (BepInEx config, edited only from the options screen), TextClean, Buffers,
  Later, ModDev (DEV only).
- `Speech/`: Prism P/Invoke + SpeechOut (Focus / Event / Story; never interrupts unless the player's setting says so).
- `Nav/`: NavItem/NavSection/NavScreen, Navigator (one key grammar for every screen), UiWalk (uGUI walker),
  PixelWalk (the game's pixel windows), ItemNav (items, item menu, holding = drag and drop), PositionScreen (an item's exact position), OverlayMenu.
- `Game/`: readers over game state: Items, StoreObjects (world interactables), Panels (every open panel/window,
  with Titlers/Readers extension points), Tablet (negotiation, bargain, end of day), Hints, StatusReport (HUD keys,
  cash/state events), Faces (portrait descriptions), CalendarPanel, ReputationPanel, RecorderPanel, PhonePanel,
  OutsidePanels, Windows.
- `Screens/`: Registry (order matters), menus, new game, load game, store, transit, options.
- `Patches/`: StorePatches (dialogue lines, toasts, arrivals/departures, tooltip no-wrap). Hooks: PATCH_TARGETS.md.

## Keys (see Lang help_store)
Tab/Shift+Tab sections, Up/Down items, Left/Right adjust, Home/End, Enter activate, Backspace back/close,
Escape (game's pause menu; cancels holding). Ctrl+Enter / Shift+Enter / Ctrl+Shift+Enter quick-move to inventory /
display case / negotiation counter (Alt+Enter is Unity's fullscreen toggle: never use Alt). Ctrl+arrows review
buffers. M money, T day and store state, C customer. Digits dial while the phone has focus.
Game keys left alone: B bell (held: dismiss), Space advance dialogue, O hint overlay, K options. Game keys taken over for the
focused item, because the game applies them under the mouse (`Nav/ItemKeys.cs`, read from the game's bindings): S sort,
Delete trash, P pin, 1-9 toolbox. E/Q/F/R rotate/flip work only in a mouse drag; moves by keyboard turn items to fit, and
"Choose its exact position" lists every turn.

## Pitfalls learned here
- Alt+Enter toggles Unity fullscreen and breaks the window: no Alt chords.
- Keys sent right after a scene load are dropped while the screen announcement is pending; scripts wait ~17 s.
- Response windows, the night backpack window, vending machines are "innate" pixel windows (`IsInnateWindow`) but
  pop up: `Items.IsPopupWindow` lists them. The always-shown innate ones are places or fixtures.
- Store fixtures (dossier, trash can, drain, faucet, cassette player, vending) are items in slot inventories.
- Panels' section key is `"panel:" + go.name + instanceID` for plain panels, `"panel:" + cw.id` for CustomUI windows.
- Tutorial hints live under TutorialUIManager; the control-hints overlay advances the tutorial when closed.
- `GetRefusalLabel` applies only in Buying mode (the client buys); Selling = the client sells to you.
- Officer Lun and every security officer share one sprite (`sec`).
- Since 1.0.2 the game saves the customer's counter too (frontInvJSON), autosaves in quiet moments, and saves by hand (pause menu, F5).
- The mod's BepInEx folder must hold HarmonyX 2.10.2 (`package.ps1` puts it there): with BepInEx's own 2.9 the game crashes inside
  `ModLoader.ConfirmPlayerClick`. That check wants the player's own left click: never work around it (`Nav/RealClick.cs` only puts the
  pointer on the button). After a game update run `ilspycmd -p` on the new Assembly-CSharp and compare with `game/Assembly-CSharp`,
  and look for new pictures with `tools/itemsheets.py` and DEV `sprites`.
- Store grids hold one unit per slot unless an inventory sets maxSlotAmountItemFunc: real stacks are rare.
- Business cards draw the phone number into the picture; the numbers are in StorePhoneClient.InitPhoneClientDict.
- Client portraits: read the sprite actually shown (Faces.ShownKey); morning visitors draw their own random faces.
- DEV `give` adds one unit at a time (TryAddToPlayerInv); `givestack id n` makes one stack. "peat" is not an item id
  (Peat is processed_meat): an unknown id makes junk items, so reload without saving.
- Translations: after any English change run tools/langdiff.py for each language and translate the gaps.
- The startup locale follows the system language until MainMenuUIController.Start applies the saved one: say nothing
  localized before the first screen announcement.
- StoreScreen refocuses a panel whose title changes (meant for papers reused in place); the tablet's title changes
  with every customer. Navigator.HoldAnnouncements / NavScreen.Busy keep such focus moves quiet during a customer
  changeover and during night travel (MapUIManager.IsInTransit), then the screen speaks once.
- Machine windows list their small slots first (the vending machine's battery): never take a window's first inventory
  as the place to put things.
- Wild's network spends favor before credits even though the button says "N Credits".
- Rare visitors on demand: DEV `next <StoreClient factory> [args]` (CreateInspectionClient 0, CreateLoanSharkIntro).
  `bomb` ends the run for real: back up the saves first.
- Ctrl+Up reads further into the focused thing's details (Ctrl+Down comes back): keys.py chord `lctrl+up`.
- Lou's toy box notices being opened (TRACK_OPENED_TAG): never reveal a container's inside before the player opens it.
- A NavItem whose Adjust speaks its own result sets `AdjustSpeaks`, or the navigator repeats the (stale) label.
- Missing the mortgage payment ends the run at once (Repossession): back up the save before testing it.
- Other sessions on this machine (other game mods) may drive their own games with synthetic keys and take the
  foreground. tools/keys.py brings the game forward only at the start of a call and stops (exit 1) if it loses
  focus mid-sequence, never sending a key to another window; check for "lost focus" and retry when the screen is free.
- Descriptions are neutral (user's rule): the same kinds of facts for every customer and item, never a word that says
  "this one is unusual", and no line that only odd customers get. Aug portraits share their twin's sentence
  (`Game/FaceTable.cs` Twin); eyes, mouth and side of the head come from its table. Check with tools/facecheck.py.
- The side of the head is said for EVERY portrait ("nothing" and "hidden" too): said only when something is there, the line itself gave
  the augmented away. One word per colour of the drawing, for skin, eyes and coats alike (the scale is in the FaceTable header); same
  word order for everybody ("Man with ... skin, a bald head": only wanted people were "Bald man"); no comparing words ("lighter",
  "extra", "no hat"): they imply the genuine or the ordinary one. After a big change repeat the blind test: an agent that gets only
  the spoken texts, without names or pictures, must match the nine posters and say who sounds singled out.
- Item pictures: `tools/itemsheets.py <out> [game folder]` exports every sprite and builds labelled sheets with our words, and lists drawn
  pictures without words. Many wordless ones are unused or blank in the game (military backpacks, armour lining): check the code first.
- Outside, never close a panel `MapUIManager.IsAfterhourPanel` claims: it holds the only Return button.
- The wanted sheet shows the counter portraits cropped to head and collar in greys: change `look_wantedN`, `poster_wantedN` and the
  `poster_` row in FaceTable together. A detail visible in both must be in both, in the same words.
- Text bars have ten steps: `Items.TooltipLines` takes the percentage from the numbers printed on the line.
- TextClean keeps a leading minus sign, turns "*wink*" into "(wink)" and "..." into one ellipsis character.
- `NavItem.Live` marks a reading that changes by itself (temperature): the navigator speaks new values while focused.
- A machine's Move entries exist only while its window is open, one per captioned place.
- The live save folder holds the USER's saves since 2026-12-15: `tools/saves.sh use <NN>` before any test in the game,
  `tools/saves.sh back` after. `loadlatest.sh` loads the newest live slot. Steam Cloud drops a deleted save when the
  game next closes, so a wrong deletion is not recoverable from there.
- Coroutine scenes (the crate opening) are hooked per step with `PatchAll.HookSteps`.
- Aids that search for the player are opt-in (user's rule): `ExtraHelpScreen.Aids`, default false. Anything that gathers
  owned items goes through `Items.RootPlace(it, out hidden)`: `GetAllOwnedItems` also returns what is inside locked or
  never-opened boxes (Lou's), which must not be named or counted.
- Text fields: the EventSystem runs before the mod, so a field has already let go when its closing Enter is seen
  (`Navigator.TypingJustEnded`). Nothing may stay selected in the EventSystem: Unity's own navigation would walk the
  game's buttons with the same arrows and Enter (it changed the game's language once). Navigator clears the selection.
- Some boxes are not CustomUI windows (ModWarningUI, ModEnablePromptUI, ModRefusalUI, BetaNotice): a new one goes into
  `MenuDialogScreen`. To see a first start, remove SaveFile.es3 with test saves in. A game mod for testing needs a
  manifest.xml and a DLL with a class implementing IMod; its state lives in SaveFile.es3.
- Mouse wording (user's rule, 2026-12-15): speech gives the KEYS, the screen keeps the game's text; replace, never append.
  `Core/MouseWording.cs` lists the game's keys, Lang has the words: `tut_<tuto_ key>` for tutorial hints, `kbd_<key>`, and
  `kbd_<key>_<line>` for one line of a long text. Read window texts with `UiWalk.Read` or `MouseWording.Lines`, never
  `TextClean.Lines` alone.
- The bargain and night service hints are re-parented onto their tablet: `Hints.Active` adds them by field.
- Item pictures: `Game/ItemLooks.cs`, Lang `pic_<sheet>_<picture>` and `pic_over_<overlay>`; neutral like the portraits.
- `NavItem.ActivateSpeaks`: the outcome is said elsewhere, so the navigator does not read the changed label after Enter
  (the bell said "You can't call the next customer" while one walked in).
- The item menu is ONE list (a second section behind Tab went unnoticed by the user). It is rebuilt twice a second: keep
  its state in static fields, not in locals of Build.
- Exact positions: `Game/Spots.cs` finds them (the game's own slot check decides), `Nav/PositionScreen.cs` is the menu: place,
  what to touch, positions. Position matters to the PowerBloc, reactor, eel tank, Repackager (sides in contact), modules (top and
  left edge, neighbours), ruined machines, the ammo press (grid order) and toolbox slots. After touching either file run DEV
  `postest 3` on a test save (every item, every grid of the store and of the open windows, against the game; 0 faults).
- The trade tablet does not take focus when the player's own move opens it (`Tablet.NoteMove`, `Navigator.StayPut`): a
  tester kept sending goods back, because the same key pressed again acted on the item just placed. Every player move calls NoteMove.
- A mod menu that opens another keeps the screen below (`overToOver` in Navigator.SwitchScreen); a menu that changes step
  inside one screen gives each step a new section key with a prefix listed in `Navigator.AutoFocus`.
- A save started in another language asks for confirmation when loaded (Confirm, Cancel): `loadlatest.sh` is for English only and
  stops if the store did not open. Keys sent blindly into the save list deleted copies of test saves once. The language can
  only be changed in the main menu: changing it in the store (as a DEV command did) breaks the game's texts.
- A morning item missing from the store may be a burglary: read the Nightly Report before looking for a bug.
- A screen that handles Escape in HandleKeys returns true: the navigator then claims the key, so the game does not also
  act on it that frame.
