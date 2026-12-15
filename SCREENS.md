# Screens and modes of Probably Stolen

How each is built in the game and which mod code reads it. See PLAYTEST.md for verification status.

| Screen | Game code | Mod code |
|---|---|---|
| Main menu, welcome panel, playtest end | `MainMenuUIController` | Screens/MenuScreens.cs |
| Mods page, a mod's settings | `ModUIManager`, `ModConfigWindow` (CustomUI "mod_config:<id>") | Screens/ModsScreen.cs |
| Boxes outside the window system: mod warning, approval question, refusal, beta notice | `ModWarningUI`, `ModEnablePromptUI`, `ModRefusalUI`, `BetaNotice` | Screens/ModsScreen.cs MenuDialogScreen |
| Credits | `CreditsUI` (CustomUI "credits") | Screens/CreditsScreen.cs |
| New game: scenario, perks, difficulty | CustomUI windows, `PerkUIController` | Screens/NewGameScreens.cs |
| Load game | `LoadGameUI` (CustomUI "load_game", virtual list of plates) | Screens/LoadGameScreen.cs |
| Generic CustomUI windows (confirmations) | `CustomUIManager` (layers menu/meta/overlay = modal) | CustomWindowScreen |
| Store | `StoreUIManager`, `EmporiumEntry` (pixel windows), world `Interactable`s | Screens/StoreScreen.cs |
| Panels over the store | uGUI panels on `CustomUICanvasAnchor` canvases, docked paper panels, pixel windows | Game/Panels.cs |
| Negotiation tablet | `NegociationUIManager` (CustomUI "negotiation_tablet") | Game/Tablet.cs |
| Bargain panel | `BargainUIManager` | Game/Tablet.cs |
| End of day | `EndOfDayUIManager` | Game/Tablet.cs |
| Calendar / nightly report / status | `AdvCalendarUIManager` | Game/CalendarPanel.cs |
| Reputation | `ReputationUIManager` | Game/ReputationPanel.cs |
| Recorder | `RecorderUIManager` | Game/RecorderPanel.cs |
| Telephone, phone book, phone dialogue | `PhoneUIManager`, `PhoneBookUIManager`, `DialoguePhoneUIManager` | Game/PhonePanel.cs, StoreScreen dialogue |
| Wanted list | `WantedUIManager` paper | Game/Faces.cs |
| Choice windows | `EmporiumEntry.ShowResponseWindow` (`StoreResponse`) | Game/Panels.cs ResponseChoices |
| Transit map | `TransitUI` (CustomUI "transit_system") | Screens/TransitScreen.cs |
| Places outside | `MapUIManager`, `AfterhourLocation` panels (CustomUI "afterhour_location") | Game/Panels.cs, Game/OutsidePanels.cs, Items.StorePlaces |
| Pause menu | `EscapeUIManager.menuPanel` | Registry PanelScreen "escape" |
| Options | `GameOptionUIManager` (CustomUI "game_options") | Screens/OptionsScreen.cs |
| Extra help (the mod's own page) | CustomUI "probably_accessible_help" | Screens/ExtraHelpScreen.cs |
| Tutorial hints, control-hints overlay | `TutorialUIManager`, `StoreUIManager.controlHintOverlay` | Game/Hints.cs |
| Not yet covered | `PCUIManager`, `WildUIManager`, `CommissaryUIManager`, `LabelerUIManager`, `LabelerBlueUIManager`, `ExchangeUIManager`, `LoanPanelUIManager`, `InspectionUIManager`, `RecordUIManager` (security record), `WaterScannerUIManager`, `ChemFinisherUIManager`, `MultiPageUIManager`, shooting mode | generic Panels only |
