# Probably Stolen: map of the game (verified from decompiled source, build 1.0.1.5 / "101-REV5")

File:line refer to `game/Assembly-CSharp/` (gitignored decompile). Facts below were read in the code by mapping agents
and spot-checked; treat anything marked (hyp) as a hypothesis.

## Day structure
- `PlayerStore` (plain class, lazy singleton `PlayerStore.Instance`, `HasInstance`). Cash `int playerCash` (start 600).
  Rent: `rentValue`, `temporaryRent` (carried), `dayUntilRent`; `GetRentValue()`; `GetRentDayCounter()`.
  Mortgage: `isPayingMortgage`, `mortgageWeeklyPayment`, `mortgageWeekLeft`, `IsPropertyPaid`.
  `StoreState storeState` = CLOSED / OPEN / MORNING. `lockNextBellFlag`, `lockShutterButtonFlag`.
  Client: `currentClientInstance`, `currentNegociatedItem`, `storeClientManager`, `isClientArrived`,
  `isClientBeingArrested`, `isHandlingShootout`. Logs: `nightLogs`, `dialogHistory` (Queue, 100).
  Risk: `storeReputations`, `secData`, `wantedStatus`, `wrongfulReportCount`/`wrongfulReportMax=5`, `augPresence`.
- Day number: `StoreStation.Instance.dayCounter` / `StoreStation.GetDayCounter()`. `StoreCalendar.Update` writes
  `mech_calendar_day(day, weekday)` + rent due text.
- Phases: MORNING: `StartOfDayUIManager.OpenUI()` -> `InitPanel()` shows nightLogs ("-" + log), rent reminder
  (`rentReminderTMP`) when due within 2 days; button `OnStartDayButtonClicked()`.
  OPEN: `StoreShutterButton.OnClick` in MORNING -> `OpenShutter()` -> `PlayerStore.OnShutterOpened()` (GenerateClient),
  `OpenShutter()`, `OnShutterDoorOpenMorning()`, `OnLateShutterOpen()` (morning threats).
  CLOSED: shutter in OPEN -> `CloseShutter()`; needs `CanEndDay()`; if clients queued -> `closeShutterConfirmationPanel`;
  else `EndAndClose()` -> `PlayerStore.EndDay()`.
  NIGHT: `StoreBedroll.OnClick` or `MapUIManager.Sleep()` -> `EndOfDayUIManager.OpenUI()`; `InitUI()` header
  "ui_end_of_day"+day, info "ui_endofday_info", rows per unlocked `StoreService` (checkbox, displayName or
  "mech_service_cooldown", cost `TabletUI.Credits(cost)`), footer "ui_nego_your_funds"=cash, "ui_nego_total" (red if
  unaffordable), button "ui_end_day". `OnToggled(StoreService,bool)` private. `OnEndDayButtonClick()` -> EndNight
  (pays services, burglary, insurance, heat decay), OnDayEnd, BeginDay, game-over checks, SaveGame, StartOfDay.
- `NightLog` helpers -> `PlayerStore.AddNightLog(log[,hex])`.
- Rent day: `StoreClientManager.CheckRentDay()` queues landlord / loan-shark collector.

## Clients
- Current: `PlayerStore.Instance.currentClientInstance?.GetClientBlueprint()` (StoreClient). `GetCurrentClientIntent()`,
  `IsClientPresent()`. Queue `storeClientManager.clientStack`; `GetClientInQueueCount()`.
- `StoreClient.ClientIntent`: UNDEFINED, BUY (client buys from you), SELL (client sells to you), SELLNBUY, INSPECTION,
  DIALOGUE, BARTER, RENT, LOAN_SHARK, SPECIAL, INFORMATION_DEALER, PROCUREMENT_OFFER, PROCUREMENT_COLLECT, WHOLESALE,
  APPRAISAL_SERVICE, GUNSMITH, EXPEDITION. `IsClientBuying()` / `IsClientSelling()`.
- StoreClient fields: `displayName`, `identifier`, `realName`, `clientFaction`, `GetBudget()` (if `useClientBudget`),
  `clientBuyingTagList`/`clientBlackTagList`, `isRequireVariety`, `noAcceptingContraband`, `attractedItemId`/`attractedType`,
  `dismissable`, `arrestable`, `isSecurity`, `isWanted`, `reportReward`, `isAug`, `barterOffer`, `serviceCost`,
  `isOfferWholesale`/`wholesaleDiscount`, `isBargainAvailable`, `alwaysRejectBadBargain`, `staysAfterFailedBargain`,
  `isBusinessComplete`, `clientImpatience` (appraisal only). No mood/patience meter.
- Client items: `EmporiumEntry.Instance.frontInvinvElement` (not owned); negotiation on `backInvinvElement`;
  `GetBackInvItems()`; ownership `GeneralHelper.IsItemOwned`.
- Arrival: `PlayerStore.TryCallNextClient()` -> `GetNextClient()` -> `StoreUIManager.QueueClientArriveAnimation()` ->
  `StoreClientMono.OnArrived()` -> `StoreUIManager.OnNextClientArrived()` (postfix to announce) -> StartMainDialogue 0.25s.
- Bell `StoreBell.RingBell()` (key B): dismiss if present+dismissable, else call next. Blocked while `lockNextBellFlag>0`.
- Dismiss `StoreDismissButton.OnClick` -> `TryPlayerDismissCurrentClient(false)` -> `PlayerStore.DismissCurrentClient`.
- Click client `StoreClientMono.OnClick` toggles negotiation tablet (not DIALOGUE/INSPECTION/SPECIAL/RENT).
- `StoreRequest` = PC marketplace request (title, description, factionId, requestedItem, requesterName, duration,
  requiredItem, requiredItemCount, creditReward, reputationReward), list `PlayerStore.storeRequests`.
- `StoreResponse` = choice window (identifier, title, closable, choices List<(GameItem, Action)>).

## Dialogue (store)
- `DialogUIManager.Instance`. `Dialogue`: `title` (speaker: "PLAYER", "SEC", else client), `plainText`, `nextDialogue`,
  `choices` List<(GameItem, Dialogue nextLine, Action)>, `startAction`/`endAction`, `priority`, `isMainDialog`.
- `StartDialogue(Dialogue, bool forced=false)`; display via `DisplayClientText` / `DisplaySecText` / `DisplayerPlayerText`
  (each runs `LocGenderHelper.ResolveDialogueLine` first, then typewriter.ShowText(plainText)).
  Speaker: client `currentClientInstance.GetClientBlueprint().displayName`; SEC "name_security_officer"; player "Player".
  `UpdateDialogHistory("<color>Name:</color> text")` pushes to `PlayerStore.dialogHistory`.
  `PlayClientSingleText(string)` bypasses history: hook it too.
- Advance: Space ("advance_dialogue") -> `DialogUIManager.OnAdvancePressed()` (skip typewriter or ContinueConversation).
  `OnCurrentTextDisplayed()` wired from typewriter event; auto-advance if `EmporiumOption.Instance.autoNextDialog`.
  `EndConversation()`, `GetCurrentDialog()`, `IsChoice()`.
- Choices: `DisplayChoice()` sets bubbles' TMP to `choices[i].Item2.plainText`; enabled `currentDialog.IsChoiceEnabledAt(i)`.
  Pick: `DialogUIManager.Instance.SelectChoice(int)`.
- Phone conversations: `DialoguePhoneUIManager` (parallel).

## Haggling
- `NegociationUIManager.Instance` (`OpenUI`/`ToggleUI`, `IsOpen`); mode from `ResolveMode`: Buying (client buys),
  Selling (client sells), Barter, InfoDealer, GunOrder.
- Shown: header client displayName + "attracted by"; Buying: tags, rows per owned item on back counter with
  `TabletUI.Credits(item.GetNegociatedValue())` or "not interested", footer "ui_nego_client_budget", "ui_nego_total"
  (red over budget), button "ui_nego_sell_items". Selling: rows, "ui_nego_your_funds", total/wholesale, "ui_nego_buy_items",
  "ui_nego_accept_wholesale". Barter: `barterOffer.barterTextBody`, offer set selector, "ui_nego_accept_offer".
  InfoDealer price `serviceCost`. Selected row expands feature sections Condition/Market/Bargain.
- Actions: `OnSellAllClick()`, confirm panel `OnConfirmPanelYes/No`, `OnBuyAllClick()`, `OnWholesaleClick()`,
  `OnOfferAcceptClick()`, `OnStockPagePrev/NextClick`, `OnLeft/RightArrowButtonClick`, `OnRowClick` (private).
  `IsTradeLocked()` during arrest/shootout.
- Bargain: `BargainUIManager.Instance` (`ToggleUI`/`OpenUI`); available if `isBargainAvailable && isBargainIntroduced &&
  !StartingPerk.IsAwfulNegotiator()`. `BargainType` Discount, Markup, BuyingMarkup, BuyingDiscount, Blackmail, Threaten.
  Percents 10/25/50/75; Blackmail/Threaten fixed 20. `OfferDiscount(int)`, `OfferMarkup(int)`, `OfferBuyingMarkup(int)`,
  `DemandBuyingDiscount(int)`, `Blackmail()`, `ThreatenAug()`; once per client; `CanOfferDiscount()` etc.
  Odds: `GetBargainSuccessChance(type,pct)`, `GetBargainLeaveChance`, `GetBargainTooltip` (localized).
- Client counter-move: placing item -> `PlayerStore.PlacedItemForSelling` -> `StoreClient.OnItemPlaced` ->
  `ClientExposeFeature` (dialogue, -4 faction rep, value drops).

## Risk
- Stolen: StolenHelper `STOLEN_TAG`, heat `STOLEN_VALUE_INT` 25/50/75/100 by value (0 if <=17); -18/night; heat = %
  chance of being found; tooltip "mech_stolen_tooltip".
- Contraband: `CONTRABAND_ITEM_TAG` + `CONTRABAND_LEVEL` LOW/MID/HIGH/CRITICAL; `IsContraband`, `IsSeriousContraband`,
  `GetContrabandLevel` (0-4).
- Item tooltips built in `GameItemElement.GetTooltipBasic()`.
- SecData: `crimeTypes`/`crimeAmount`, `evidenceLevel` 0..100; selling stolen/contraband -> CommitCrime; at 100 ->
  SendOfficer. Officer: fine <300 crime (game over if can't pay), arrest <1500, execution above.
  Record UI: `RecordUIManager.Init()`, `GetEvidenceLevelDisplay`, `GetProjectedSentence`, `GetSuspectedCrimeDisplay`.
- Inspection (security clients `CompleteSecClient`): `ContrabandHelper.StartInspection` seizes, fines, game over at
  CRITICAL; bribe choice amount `ContrabandHelper.GetBribeAmount()`.
- Report client: `StoreSecButton.OnClick` -> `OnCustomerReported()` -> arrest sequence. Wrongful report -8 sec rep, 50 fine.
  `StoreClient.IsWanted()`. Wanted poster `wantedStatus`, `WantedUIManager.OnArrested`.
- Reputation: `StoreReputation.GetReputation()` (±200), `ModReputation(faction,int,notify)` ->
  `ReputationUIManager.NotifyReputation` toast; `Notify(msg)` generic toast; `GetReputationStatus(int)`.
- Game over: `PlayerStore.ExecuteGameOver(ending)` -> `GameOverUIManager.DisplayUI(title, desc, victory)`.
  Endings in GameEnding.cs (rent, arrest, execution, repo, mob, sec, hitman, sentinel, bombed, lou_bombed,
  lou_bombed_debt, cartel_retired, vendor_permit, aug, reactor; victories buyout, buyout_mortgage).

## Money
- `PlayerStore.BuyItem(item)`, `SellItem(item)`, `ModCash`, `PayMoney`, `CanPay`, `GetCash()`.
- Rent paid via landlord dialogue (`OnRentPaid`/`OnRentNotPaid`); mortgage via loan-shark (`TakeMortgage`,
  `PayWeeklyMortgage`, `PayOffMortgage`).
- Daily costs: `StoreService` (cost, isUsing, isMandatory), deducted in EndNight.

## UI systems (three)
(A) uGUI: Button/Toggle/TMP_Dropdown + `WildNetworkSlot` (IPointerClick, `id`, `Action<string> onClick`, `onHover`);
    windows via `CustomUIManager`. (B) Pixel engine: `PixelWindow`, `TreeNodeRender`, `SelectableElement`, drawn by
    `RenderHandler`. (C) Scene panels: GameObjects with `StoreUI` component, stacked with `PaperPanelFocusStamp`.
No keyboard focus anywhere (`TabletUI.NoKeyboardFocus` sets Navigation.None).

### Main menu / new game
- `MainMenuUIController.Instance`; scene Buttons with persistent listeners: OnNewGameClick, OnLoadGameClick,
  OnOptionClick (+ GameOptionUIManager.OpenUI), OpenCreditPanel, OpenModPanel, OnExitClick, DiscordLink,
  Open/CloseWelcomePanel. Panels: newGamePanel (legacy), creditPanel, welcomePanel, modPanel, confirmPanelUIManager.
  `localeDropdown` (TMP_Dropdown) -> OnLocaleChanged(int). `MenuScene`/`MenuManager` are legacy (ship prototype).
- New game: static UIs creating CustomUIWindow on layer "menu": `NewGameSpecializationUI` ("new_game_specialization",
  Open/Hide/Close/IsOpen/Selected) -> `NewGamePerksUI` ("new_game_perks") -> `NewGameDifficultyUI` ("new_game_difficulty")
  -> `NewGameCustomDifficultyUI` ("new_game_custom_difficulty"). `LoadGameUI` ("load_game"), `CreditsUI` ("credits").
  Frames derive `NewGamePanelFrame` (headerTitle, backButton, continueButton, continueLabel). Slots are WildNetworkSlot.
  `NewGameCommonButton` (button, label), `NewGameCheckbox` (root, button, mark (checked=mark.activeSelf), label, group;
  tooltip CustomUITooltipTrigger.tooltipText on root).
  Data: `StartingScenario.GetVisible()`, GetTitle/GetDescription/GetTag/GetStartWith/CanStart; perks
  `StartingPerk.GetLocalizedDisplayName/GetLocalizedDescription`, frame.pointsCounter/perksCounter;
  `Difficulty.GetAll()`, GetTitle/GetSubtitle, `Difficulty.GetEffectLines(d)`. Custom difficulty rows via CustomUIBuilder.
- LoadGameUI virtualized; data `SaveUIManager.GetOrderedSlotIds()`, `GetPreview(slot)` (GetDisplayName, dayCount,
  credit, lastSaveDateTime, version). Private OnLoadClicked(slot,file,version), OnDuplicateClicked, OnDeleteClicked,
  ToggleExpanded(Plate), BeginRename. In-window dialog frame.dialogRoot/dialogTitle/dialogText/dialogConfirm/dialogCancel.
- Options `GameOptionUIManager` ("game_options"; OpenUI/CloseUI/IsOpen/Instance), built from `GameOptionRegistry.Sections`;
  element ids "label_"+id, id, "value_"+id, "apply". Info icons `<link="gameopt:id">` -> `TMPIconHover.CustomLinks`.
- Mods `ModUIManager` (OpenPanel/ClosePanel, panel), BuildInto "mod_ui" not in windowOrder; rows ModElement.

### Windows
- `CustomUIManager.Instance`: private `windowsById`, `windowOrder` (creation order). CreateWindow(id,title,layer,prefab,style),
  GetWindow(id), IsOpen(id), CloseWindow(id), GetElement(win,el), HasEscapeTarget(), HandleEscape() (closes last alive,
  visible, closeOnEscape). Layers: front, paper, rear, meta, menu, overlay.
  Store windows: end_of_day_tablet, negotiation_tablet, bargain_panel, appraisal_items, storage_coordinator,
  mind_reprogrammer, intake_hopper/outlet_hopper, reactor_upgrades, out_of_stock_sign, programmable_printer_chip (paper);
  transit_system, afterhour_location (meta); wilds_network (rear); mod_config:ID.
- `CustomUIWindow`: id, layerId, root, frame (contentRoot, titleText, closeButton, dragHandle), closeOnEscape, onClose;
  private elements dict; IsAlive, IsVisible (root.activeSelf), Get(id), Show (SetAsLastSibling), Hide, Close.
- `CustomUIElement`: id, root, text, image, button, toggle, slider, input, dropdown; GetText, GetBool/SetBool(v,notify),
  GetFloat/SetFloat, GetString, GetIndex/SetIndex, SetInteractable.
- `PixelWindow`: canMove, titleString, isImportant, closeCallback, openCallback, focusStamp, handler (TreeNodeRender),
  childElement, parentItems, IsVisible(), Show, Hide, ToFront. Close X = closeCallback + Hide
  (`WindowsHandler.CloseWindow(w)`). `WindowsHandler.current.visibleWindows` (order != z-order; use focusStamp).
- `StoreUI` (isPaperUI, identifier); OnDisable -> StoreUIManager.CloseUI(identifier).
- `StoreUIManager.ResolveEscape()` chain: RunSummaryUI, options, EndOfDay, escape menu, WildNetworkUI, TransitUI/map,
  OverlayHandler.Cancel, ItemSelect/MultiSelect/MouseDrag cancel, CloseTopmostEscapeTarget, else OpenEscapeMenu.
  `CloseTopmostEscapeTarget()`: highest focusStamp movable PixelWindow vs active child of `paperUICanvasObject` (+ docked
  panels `UIDragHandler.GetActiveDockedPanels`) by `PaperPanelFocusStamp.GetStamp(go)`. = topmost window algorithm.
  `IsInnateWindow(PixelWindow)`: permanent EmporiumEntry windows + tooltip window.
- `EscapeUIManager`: menuPanel, OpenEscapeMenu, CloseEscapeMenu, OnResume, OnOption, OnMainMenu, OnExit, OnOverlay.
- Tablet: `TabletFrame` (closeButton, sectionHeader, infoHost, body, content, footer, buttonHost). `TabletButton`
  (label, button, Interactable), `TabletCheckbox` (Toggle(), IsOn, onChanged), `TabletListRow` (IPointerClick, onClick,
  selected, selectable; texts "Visuals/Name", "Visuals/Right").
- `PCUIManager` (panel, OpenUI/HideUI/ToggleUI), rows StoreRequestElement (acceptButton; OnClick -> FillRequest).

### Pixel controls
- `SelectableElement` (abstract; isSelected, isDisabled, isHidden, requiresHold; Select() -> OnSelect; HasTooltip/GetTooltip).
  Activate: `!isDisabled && !isHidden` then `Select()`.
- ButtonElement/AdvButtonElement/MachineryButton: `text`, `description`. MachineryRadioButton: isOn, SetOn(b,notify).
  PushButtonElement: Activate() (check IsLocked()), IsDown, IsToggle. MachinerySlider: min,max,step,value,isDisabled,
  SetValue(v,notify). MachineryTabs: count, selected, GetCaption(i), Select(i,notify). MachineryRangeSlider low/high.
- Listing: `w.handler.GetComponentsInChildren<TreeNodeRender>()` -> `.element`. TreeNodeRender: element, window,
  eventHandler.mouseClickFunc.
- Machines: GameItem.contentWindow is PixelWindow(Machinery); childElement = MachineryPanelRow (Panels, GetPanel);
  MachineryPanel (label MachineryLabel.GetText(), role, content, isHidden); containers MachineryIntake.content (inventory),
  MachineryStack.elements, MachineryTabs, MachineryRadioList; leaves MachineryText.GetText(), MachineryButton,
  MachinerySlider, MachineryRadioButton, MachineryProgressBar.value. `MachineryContainerUtils.Collect/IsHidden`.

### Tooltips
- Pixel/item: `TooltipListener` (HasTooltip, GetTooltip, GetTooltipAdvanced); `GameItemElement.GetTooltip()` builds full
  item tooltip on demand (GetTooltipBasic + tooltipRichTextFunc + ModSourceHelper). Shown via OverlayHandler.ShowTooltip.
- `TooltipManager._instance` (content, SetAndShowTooltip(msg, owner)). `TooltipContainer.content` or
  `TooltipInterface.GetTooltip()` ("*Unavailable*" prefix if !Interactable.isAvailable). `TabletTooltipTrigger.provider`.
  `TMPIconHover` link texts. `CustomUIManager.ShowTooltip(text, CustomUITooltipTrigger)`; trigger.tooltipText.
  `NewGamePerkTooltip.Show(perk, lockedBy)`.
- RichText: TMP tags, hard-wrapped "\n" at maxCharWidth; nakedText still tagged. Strip tags ourselves.

### Notifications / dialogs
- `StoreUIManager.Notify(msg,color)` -> `ReputationUIManager.Notify` (reputationNotifierTMP); `NotifyReputation(faction,v)`.
- `ConfirmPanelUIManager` (panel, bodyTMP, yesTMP, noTMP, OpenPanel(body,yes,no,hideNo), OnYesClick/OnNoClick);
  instances on MainMenuUIController and StoreUIManager.
- `GenericConfirmationUIManager.Instance` (panel, bodyTMP, confirmButtonTMP, cancelButtonTMP, confirmButton, cancelButton;
  OpenPanel(body, confirm, cancel, onConfirm, onCancel), OpenPanelSingleButton; ConfirmButtonPressed/CancelButtonPressed).
- `OverlayHandler.current`: ShowConfirmation (pixel window with ButtonElements), ShowChooseItem, Cancel, tooltip window.

## Store objects (Interactable + IClickable)
- `Interactable.HandleClick` (on pointer down): if `isPaused` return; if isControlable select only; else if isAvailable and
  no hold -> `OnClick()` = GetComponent<IClickable>().OnClick(). Holds: IHoldClickable (HoldDuration, ShouldRequireHold).
  Objects under `EmporiumEntry.storeInteractables` / `storePhysical`.
- Labels: `TooltipInterface.GetTooltip()/IsTooltipEnabled()`, else `TooltipContainer.content`.
- StoreBell (RingBell; tooltip inte_bell_*), StoreDismissButton, StorePC (PCUIManager.ToggleUI), StoreTablet
  (NegociationUIManager.ToggleUI), StoreNotebook (NotebookUIManager.Toggle), StorePhoneObject (PhoneUIManager.OpenUI),
  StoreCalendar (AdvCalendarUIManager.ToggleUI; dayTMP), StoreCreditDisplay (calendar status; creditDisplayText),
  StoreDoor (Clicked: go outside / afterhours; tooltip explains blocks), StoreLamp (toggle light; 4 quick clicks break),
  StoreScale (weigh single back-counter item; weightTMP), StoreMagnifyingGlass (EnterMagnifyingMode if CanEnterMode),
  StoreRecorder (RecorderUIManager.Toggle), StorePoster (PullUp/PullDown hidden stash `EmporiumEntry.hiddenWindow`),
  StoreBedroll (when CLOSED: EndOfDayUIManager.OpenUI), StoreShutterButton (open/close store; tooltips),
  StoreSecButton (report client, hold), StoreTransferButton (front->back counter or back->inventory),
  StoreVendingMachine/Fountain (open content windows), StoreClienteleDisplay (ClienteleUIManager.ToggleUI),
  NewsPaper (NewsUIManager.ToggleUI), FeedbackBox (ReputationUIManager.ToggleUI), Shotgun (shooting mode, hold),
  StoreClientMono (negotiation tablet).

## Apps
- Phone `PhoneUIManager` (OpenUI/CloseUI, PressNumber(int), -1 hang up, auto-call after 2.25s; statusDisplay,
  numberDisplay). Numbers: 8376 Wild, 8815 Red Imp, 56371 Mining, 4615 Pharma, 3319 Chem, 51189 Rev.
  `PhoneBookUIManager.OpenUI` ContactElement (titleTMP, statusTMP, number, OnQuickDial()).
  `DialoguePhoneUIManager` (clientBubble, playerBubble, clientNameTMP, dialogChoiceBubbles, OnAdvancePressed, IsChoice,
  DisplayChoice, SelectChoice(int), InterruptDialog).
- `NotebookUIManager` (features of currentNegociatedItem; itemName; NotebookElement.tmp; ElementClicked()).
- `MapUIManager` (OpenUI -> TransitUI.Open, Travel(loc), Return, Sleep, OpenGoOutsideConfirm/OnGoOutsideConfirm).
  `TransitUI` (static; AfterhourLocation.GetDiscovered(), 5/page; Select(loc)).
- `NewsUIManager` (storeEventManager.GetActiveEvents(); NewsUIElement title/textContent).
- `ReputationUIManager` (ReputationElement: reputationTitle, reputationStatus, reputationNumber, PerkElements).
- `ClienteleUIManager` (merchandiseCustomerTMP, normalCustomerTitleTMP, normalCustomerTMP).
- `CommissaryUIManager` (CommissaryElement productName/price/stock/buyButton; OnBuyClick; CanBuy).
- `LabelerUIManager` (LabelerElement featureName, currentFeatureDisplay, dropdown). `LabelerBlueUIManager` free text.
- `RecorderUIManager` (dialogHistory). `RecordUIManager` (secData).
- `AppraisalItemsWindow` ("appraisal_items"). `WildNetworkUI` (upgrades: PlayerStore.networkUpgrade[id]).
- `AdvCalendarUIManager` (calendar, nightly report, status). `PaperUIManager` (paper docs, books, many panels).
  `HandnoteUIManager`. Tutorial `TutorialUIManager` hints are GameObjects (text in prefab TMP); `StoreUIManager.controlHintOverlay`.
- Saving: autosave at end of night only (`PlayerStore.SaveGame()` from EndOfDay). No manual save.
- Magnifying mode: close-up view of client (no logic). Shooting mode: Shotgun -> shoot client (Aug = good).

## Items
- `GameItem` abstract; concrete `GameItemElement`, `GameCharacterItem`. `name` (localized), `GetDisplayName(bool)`,
  custom name `GeneralHelper.HasCustomName/GetCustomName`; `shortDescription`, `flavorText`, `longDescription` (not in tooltip).
  `identifier`, `GetUniqueID()`. `unitCount`, `MaxNumAdd()`, `MaxNumRemove()`, `MayStack`, `GetStackSlot`, `GetSplitItem`.
- Value: `GetValue()`, `GetCurrentValue(useRetailMarkup...)` (estimated), `GetBaseValue()`, `GetNegociatedValue()`
  (tablet price), BOUGHT_PRICE_TAG via `GetTagReadonly("BOUGHT_PRICE_TAG").GetInt()`; `PlayerStore.Instance.retailMarkup`.
- Flags: `IsTag`, `GetTagReadonly`, `ReadTagInt/String`. Stolen `StolenHelper.IsStolenItem`, `GetFoundChance`.
  Contraband `ContrabandHelper.GetContrabandLevel(item)` 0-4 / CONTRABAND_LEVEL string. Restricted types RESTRICTED_1/2/3.
  Owned `GeneralHelper.IsItemOwned`/`IsItemEffectivelyOwned`; locked `IsItemLocked`; pinned `ItemPinHelper.IsPinned`;
  display-only `GeneralHelper.IsDisplayOnly`. No item "wanted" flag.
- Condition: `DurabilityHelper.GetRealDurability/GetFakeDurability/GetMaxDurability`, `GetFakeDisplayString`;
  `ItemFeatureHelper.IsShabby/IsSecondHand`; weight `GeneralHelper.GetWeight`.
- Types: `itemTypes`, `GetGameItemType()`, `IsGameItemType`, `TypeHelper.GetTypeDisplayName(string)`.
- Shape: `modifiedShape` (minX, minY, orientation, flipped, width, height, globalWidth, globalHeight, Intersects(x,y)).
- Contents: `contentWindow` (PixelWindow), `examineWindow`; `GraphUtils.FindChildrenType<GameInventory>(item)`;
  `FindAllChildItems()`; `parentInventory`; `GameInventory.GetParentItem()`.
- Features `itemFeatures` (ItemFeature: identifier, category, featureType, GetValueStage() Innate/Market/Final, isDisabled,
  IsExposed(), GetCurrentValueMod(), GetPublicDisplay(), GetExposedString(), GetPublicHidden(), IsInitiallyShown()).
  NOT in tooltip; tablet `NegociationUIManager.BuildExpandedRow` sections ui_nego_condition / ui_nego_market /
  bargain_ui_title; keep if stage matches, !isDisabled, IsInitiallyShown(), (!GetPublicHidden() || IsExposed());
  text = IsExposed() ? GetExposedString() : GetPublicDisplay().
- Tooltip: `((GameItemElement)item).GetTooltip()` (check HasTooltip()); private builder GetTooltipBasic; RichText
  nakedText tagged + hard-wrapped at maxCharWidth (public field on RichTextBuilder).

## Inventories
- `GameInventory`: identifier, childItems, TryInventorySlot(item, n, GridShape, tags) -> SlotMarker (numTransfer>0 valid;
  TryAcceptOnce(n) moves), TryFindOneValidInventorySlot(item, keepOrientation), IsInsertLocked/IsRemoveLocked.
  `GameGridInventory`: inventoryShape.width/height, Get(x,y)!=0 blocked; HasFreeCell. `GameGridScrollableInventory`
  (width/height, GetVisibleHeight, Scroll/SetScroll). `GameSlotInventory` (childItem; private tooltipName).
- Moves: gate `item.MayRemove() && item.MaxNumRemove()>0` and `GeneralHelper.MayPlayerInsertInto(inv)`.
  Place: `new GridShapeBuilder(item.modifiedShape).SetTransform(x,y,flipped,orient)` -> `inv.TryInventorySlot(...)`
  -> `slot.TryAcceptOnce()`. Auto: `GraphUtils.CanAccept(node,item)`, `TryAcceptAll(node,item,n)` / `TryAcceptOnce`
  return REMAINING (0=all moved); `GraphUtils.EmporiumTryAdd`. Into container item: loop
  `containerItem.TryFindOneValidInventorySlot(item)`. Stack: `target.GetStackSlot(item)?.TryAcceptOnce(n)`.
  Swap `GraphUtils.SwapItemsInPlace(a,b)`. Rotate: orientation +3 CW, +1 CCW. Expel only detaches.
  `GraphUtils.CanInsertToActiveContainer` can NRE.
- Drag drop on item: insert into it, else stack, else use-on: `ItemBehaviourManager.current.Target(src,tgt)` then
  `src.Target(tgt)` if MayTarget && CanTarget.
- Double click `ItemMouseDoubleClickHandler.ClickAction`: open content (`OpenContentAction(item,pos)`) or examine, then
  activate/select/toggle. `ItemSelectHandler.current.TrySelectItem(item)` (use mode), `TryEquipItem`, `Cancel()`.
  `ItemDefaultActivateHandler` (activateDefault: confirm then `ActivateSlotItem()`).
  `InventorySortHelper.MaySort/CanSort/Sort(inv,bigFirst,fromEnd)/CanUndo/Undo`. `ItemPinHelper.MayPin/TogglePinned`.
  Trash: `GraphUtils.TryAcceptAll(EmporiumEntry.Instance.trashcan.contentWindow.child as GameInventory, item)` with
  conditions (owned, MayRemove...).
- Store inventories on `EmporiumEntry.Instance`: invWindow/invElement (24x10, player inventory), showcaseWindow/
  showcaseElement (display case 7x5+), backInvWindow/backInvinvElement (your side of counter 18x4: owned items offered,
  non-owned = client goods), frontInvWindow/frontInvinvElement (client side), hiddenElement (stash 2x2), slot inventories
  doc/trash/drain/faucet/cassette/vendingMachine/vendingFountain, afterhour*, hirelingInv, responseInventory, soldElement.
  Fixture items: trashcan, dossier, drain, faucet, cassettePlayer. Open containers: WindowsHandler.current.visibleWindows.
- Quick-move Ctrl (inventory): inventory->open container or back counter; back->inventory if owned else front;
  front->inventory if owned else back; showcase->inventory. Shift (showcase): ->display case. Alt (storage): ->back counter.
- Context menu buttons: Open (contentWindow && !isLocked && owned -> OpenContentAction), Use (MaySelectSlotItem &&
  CanSelectSlotItem -> ItemSelectHandler.TrySelectItem), Equip (TryEquipItem), Activate (MayActivateSlotItem &&
  CanActivateSlotItem -> ActivateSlotItem(); label Cancel/Read/Consume variants), Configure (MayConfigureSlotItem ->
  ConfigureSlotItem()), Toggle (MayToggleSlotItem -> ToggleSlotItem(); Pack/Unpack), Unload (TryUnloadAll(true)),
  Pin (TogglePinned). Sort menu: Sort(inv,bigFirst,fromEnd), Undo.
