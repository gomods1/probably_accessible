# Verified hook targets (build 1.0.1.5 / 101-REV5)

All hooks install by name through `PatchAll.Hook` and log success or failure ("Hooks installed: N ok, M failed").

| Target | Kind | Used for | Verified |
|---|---|---|---|
| `UnityEngine.Input.GetKeyDown/GetKey/GetKeyUp(KeyCode)` | prefix | hide keys the mod claims (InputGate) | session 1 |
| `UnityEngine.Input.anyKeyDown` getter | prefix | same | session 1 |
| `DialogUIManager.DisplayClientText(Dialogue)` | postfix | customer line to Story buffer | session 1 |
| `DialogUIManager.DisplaySecText(Dialogue)` | postfix | security officer line | session 1 |
| `DialogUIManager.DisplayerPlayerText(Dialogue)` | postfix | player line | session 1 |
| `DialogUIManager.PlayClientSingleText(string)` | postfix | one-off customer line (bypasses history) | session 1 |
| `DialoguePhoneUIManager.DisplayClientText(Dialogue)` | postfix | phone caller line | session 2 (installs; no call reached yet) |
| `DialoguePhoneUIManager.DisplayerPlayerText(Dialogue)` | postfix | player line on the phone | session 2 (installs) |
| `ReputationUIManager.Notify(string,string)` | postfix | toast text (StoreUIManager.Notify routes here) | session 1 |
| `ReputationUIManager.NotifyReputation(string,int)` | postfix | reputation toast | session 1 |
| `StoreUIManager.OnNextClientArrived()` | postfix | "X comes to the counter" + portrait description | session 2 |
| `PlayerStore.DismissCurrentClient(...)` | prefix+postfix | "X leaves." | session 2 |
| `RichTextBuilder.Build` | prefix+postfix | lift maxCharWidth while the mod reads item tooltips | session 1 |
| `ScavHelper.ScavengeDumpingGrounds()` | prefix+postfix | announce what scavenging put on the ground | session 2 (installed via Game/OutsidePanels; finds not yet heard on the new build) |
| `StoreUIManager.OnGenericArrived(string)` / `OnGenericLeft(string)` | postfix | "Security officers come in / leave" (id "SEC") | session 2 (installs) |
| `PlayerStore.TryAddDirectSellingItemToTable(GameItem,bool,bool,bool,int)` | postfix | owned papers left on your counter (slips, rewards) | session 2 (installs) |
| `PlayerStore.AddDirectSellingItemToTableMiddle(GameItem,bool)` | postfix | same (repo slip) | session 2 (installs) |
| `GraphUtils.EmporiumTryAdd(GraphNodeStorage,GameItem)` | postfix | Santa's gifts left on the customer's counter (1.0.2) | session 6 |
| `StoreClientMono.PlayIdleForCurrentClient()` | postfix | unusual idle animation (still / twitching), once per customer | session 2 (installs) |
| `StoreUIManager.Shoot()` / `EnterShootingMode()` | postfix | "You fire" / "You raise the shotgun at X" | session 2 (installs) |
| `ItemFeature.DiscoverFeature()` | prefix+postfix | "Noted in your notebook: item: truth" | session 2 (installs) |
| `ItemFeature.ExposeFeature(bool,bool)` | prefix+postfix | claim vs truth and price change, whoever exposed it | session 2 (installs) |
| `LouToyBoxHelper.GiveToyBox()` / `CollectBox()`, `LouOperativeHelper.GiveLocker(bool)` (private) | prefix+postfix | owned items new on the customer's counter: "Left for you on the customer's counter: X" | session 4 (box drop heard) |
| `PlayerStore.AcceptBarter()` | prefix+postfix | "Received: X, now in Inventory." (grouped by where each item ended up) | session 4 (Lou's gift) |
| `StoreClientUniqueList.CaseOpeningRoutine` (coroutine, its `MoveNext`, via `PatchAll.HookSteps`) | prefix+postfix | the crate opening: what lies on the counter, the spinning items, the last names, the shiv left behind | session 5 (heard) |

Hook count on build of 2026-12-15: 28 ok, 0 failed.
