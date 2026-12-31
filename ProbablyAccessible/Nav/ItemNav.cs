using System;
using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Game;
using ProbablyAccessible.Speech;
using UnityEngine;

namespace ProbablyAccessible.Nav
{
    /// <summary>Items as navigable entries: summary on focus, full readout in the details buffer, Enter for the action menu.</summary>
    internal static class ItemNav
    {
        public static NavItem Make(GameItem it, string kp)
        {
            return new NavItem
            {
                Key = kp + "it:" + it.GetHashCode(),
                Target = it,
                Label = () =>
                {
                    string l = Items.Summary(it);
                    if (Holding.Active)
                    {
                        string p = Holding.Use ? (it == Holding.Item ? Loc.T("drop_self_use") : null) : Items.DropPreview(Holding.Item, it);
                        if (Holding.Use && it != Holding.Item)
                        {
                            bool ok = false;
                            try { ok = Holding.Item.MayTarget(it) && Holding.Item.CanTarget(it); } catch { }
                            p = Loc.T(ok ? "drop_use" : "use_invalid");
                        }
                        if (p != null) l += ", " + p;
                    }
                    return l;
                },
                Details = () =>
                {
                    var d = new List<string>();
                    // In use mode, the game's own preview first: what using it here does ("anything left inside will be destroyed").
                    if (Holding.Active && Holding.Use && it != Holding.Item) d.AddRange(Items.UsePreview(Holding.Item, it));
                    d.AddRange(Items.Details(it));
                    return d;
                },
                Activate = () =>
                {
                    if (Holding.Active) { Holding.DropOn(it); return; }
                    ItemMenu.Open(it);
                },
                Modified = mod =>
                {
                    if (Holding.Active) { SpeechOut.Focus(Loc.T("hold_busy")); return true; }
                    Items.QuickMove(it, mod);
                    return true;
                },
            };
        }

        /// <summary>"Put here" entry at the top of a place while holding an item.</summary>
        public static NavItem PutHere(GraphNodeStorage node, string kp, string placeName = null)
        {
            return new NavItem
            {
                Key = kp + "put:" + node.GetHashCode(),
                Label = () =>
                {
                    if (!Holding.Active) return "";
                    string where = placeName ?? (node is GameInventory gi ? Items.PlaceName(gi) : "");
                    bool ok = Holding.Item != null && !Holding.Use && Items.CanAccept(node, Holding.Item);
                    return Loc.T("hold_put_here", where) + ", " + Loc.T(ok ? "drop_place" : "drop_invalid");
                },
                Activate = () => Holding.PlaceInto(node),
            };
        }
    }

    /// <summary>While holding an item: the exact positions in this grid, after its "Put here".</summary>
    internal static class PutAtNav
    {
        public static NavItem Make(GraphNodeStorage node, string kp)
        {
            if (!Holding.Active || Holding.Use || !(node is GameGridInventory grid) || !Spots.May(Holding.Item, grid)) return null;
            return new NavItem { Key = kp + "putat", Label = () => Loc.T("hold_put_at"), Activate = () => PositionScreen.Open(Holding.Item, Holding.Count, grid) };
        }
    }

    /// <summary>The game's sort menu for a grid inventory (S key over it): four orders and undo, with its own conditions.</summary>
    internal static class SortNav
    {
        private static string Mech(string key)
        {
            try { return TextClean.Clean(LocHelper.GetLocalizedMechanic(key)); } catch { return key; }
        }

        /// <summary>The end of the Sort entry's key, after its section's "/".</summary>
        public const string Key = "sort";

        public static bool May(GameGridInventory inv) => inv != null && (InventorySortHelper.MaySort(inv) || InventorySortHelper.MayUndo(inv));

        public static NavItem Make(GameGridInventory inv, string kp, string placeName)
        {
            if (!May(inv)) return null;
            return new NavItem { Key = kp + Key, Label = () => Loc.T("sort_menu"), Activate = () => Open(inv, placeName) };
        }

        public static void Open(GameGridInventory inv, string placeName)
        {
            OverlayMenu.Open(Loc.T("sort_title", placeName), () => new List<NavItem>
            {
                OverlayMenu.Entry("big", () => Mech("handler_btn_sort_big"), () => Do(inv, true, false), () => InventorySortHelper.CanSort(inv)),
                OverlayMenu.Entry("small", () => Mech("handler_btn_sort_small"), () => Do(inv, false, false), () => InventorySortHelper.CanSort(inv)),
                OverlayMenu.Entry("bigend", () => Mech("handler_btn_sort_big_end"), () => Do(inv, true, true), () => InventorySortHelper.CanSort(inv)),
                OverlayMenu.Entry("smallend", () => Mech("handler_btn_sort_small_end"), () => Do(inv, false, true), () => InventorySortHelper.CanSort(inv)),
                OverlayMenu.Entry("undo", () => Mech("handler_btn_sort_undo"), () =>
                {
                    SpeechOut.Focus(Loc.T(InventorySortHelper.Undo(inv) ? "sort_undone" : "act_not_now"));
                }, () => InventorySortHelper.CanUndo(inv)),
            });
        }

        private static void Do(GameGridInventory inv, bool bigFirst, bool fromEnd)
        {
            bool ok = InventorySortHelper.Sort(inv, bigFirst, fromEnd);
            if (ok && TutorialUIManager.Instance != null) TutorialUIManager.Instance.OnInventorySorted();
            SpeechOut.Focus(Loc.T(ok ? "sort_done" : "act_not_now"));
        }
    }

    /// <summary>
    /// Keyboard drag and drop. Pick up an item (or start "use on"), move focus anywhere, Enter on a target drops it
    /// there or uses it on it; Backspace or Escape cancels. Nothing moves until the drop, as with the mouse.
    /// </summary>
    internal static class Holding
    {
        public static GameItem Item;
        public static bool Use;
        /// <summary>Equip: the use stays armed after each use (the game's Equip).</summary>
        public static bool Sticky;

        public static bool Active
        {
            get
            {
                if (Item != null && !Items.Alive(Item)) Item = null;
                return Item != null;
            }
        }

        /// <summary>How many units of the held stack go where it is put; -1 is the whole stack.</summary>
        public static int Count = -1;

        public static void PickUp(GameItem it, int count = -1)
        {
            if (!Items.CanTake(it, out string why)) { SpeechOut.Focus(why); return; }
            Item = it; Use = false; Sticky = false;
            int max = it.MaxNumRemove();
            Count = count > 0 && count < max ? count : -1;
            SpeechOut.Focus(Count > 0 ? Loc.T("hold_picked_part", Count, max, Items.Name(it)) : Loc.T("hold_picked", Items.Name(it)));
            Navigator.RefreshSoon();
        }

        public static void StartUse(GameItem it, bool sticky)
        {
            Item = it; Use = true; Sticky = sticky; Count = -1;
            SpeechOut.Focus(Loc.T(sticky ? "hold_equipped" : "hold_use", Items.Name(it)));
            Navigator.RefreshSoon();
        }

        public static void Cancel(bool speak = true)
        {
            if (Item == null) return;
            var n = Items.Name(Item);
            Item = null; Use = false; Sticky = false; Count = -1;
            if (speak) SpeechOut.Focus(Loc.T("hold_cancelled", n));
            Navigator.RefreshSoon();
        }

        public static void PlaceInto(GraphNodeStorage node)
        {
            if (!Active) return;
            if (Use) { SpeechOut.Focus(Loc.T("drop_invalid")); return; }
            var it = Item;
            if (!Items.CanAccept(node, it))
            {
                string why = Items.RefusalReason(it, null, node as GameInventory);
                SpeechOut.Focus(Loc.T("move_refused", Items.Name(it), node is GameInventory gi ? Items.PlaceName(gi) : "") + (why != null ? " " + why : ""));
                return;
            }
            var before = it.parentInventory;
            int part = Count;
            int moved = Items.MoveTo(it, node, part);
            Item = null; Count = -1;
            if (part > 0 && Items.Alive(it) && it.parentInventory == before && moved > 0)
                SpeechOut.Focus(Loc.T("move_part_done", moved, Items.Name(it), node is GameInventory pg ? Items.PlaceName(pg) : ""));
            else Items.ReportMove(it, before);
            Navigator.RefreshSoon();
        }

        public static void DropOn(GameItem target)
        {
            if (!Active) return;
            var it = Item;
            string said;
            if (Use)
            {
                var had = Items.Holdings();
                said = Items.UseOn(it, target);
                Later.Run(0.3f, () => Items.SayGains(had));
                if (!Sticky || !Items.Alive(it)) Item = null;
            }
            else
            {
                if (target == it) { SpeechOut.Focus(Loc.T("move_same")); return; }
                said = Items.DropOn(it, target, Count);
                Item = null; Count = -1;
            }
            SpeechOut.Focus(said);
            Navigator.RefreshSoon();
        }
    }

    /// <summary>The item's action menu: the game's context menu actions (with its labels and conditions), then moves.</summary>
    internal sealed class ItemMenu : NavScreen
    {
        public static GameItem Item;
        public static ItemMenu Instance;

        public ItemMenu() { Instance = this; }

        /// <summary>How many units "pick up part" takes: kept here because the list is built again twice a second.</summary>
        private static int _take;

        public static void Open(GameItem it)
        {
            Item = it;
            _take = 0;
            Navigator.RefreshSoon(0f);
        }

        public static void Close()
        {
            Item = null;
        }

        public override string Key => "item_menu";
        public override string Name => Loc.T("scr_item_menu", Items.Name(Item));
        public override bool IsActive()
        {
            if (Item == null) return false;
            if (!Items.Alive(Item)) { Item = null; return false; }
            return true;
        }

        public override float RefreshInterval => 0.5f;
        public override bool IsOverlay => true;

        private static string Mech(string key, string def = null)
        {
            try { return TextClean.Clean(def == null ? LocHelper.GetLocalizedMechanic(key) : LocHelper.GetLocalizedMechanicOrDefault(key, def)); }
            catch { return def ?? key; }
        }

        public override void Build(List<NavSection> sections)
        {
            var it = Item;
            // One list, so nothing waits behind a Tab: what the item does, where it can go, the trash, and the pin last.
            var acts = new NavSection("actions", () => Name);
            bool owned = Items.Owned(it);
            bool canOpen = it.contentWindow != null && !it.contentWindow.isLocked && owned;
            bool canUnload = canOpen && !it.IsTag("IS_UNLOAD_DISABLED_TAG");
            bool canUse = it.MaySelectSlotItem() && it.CanSelectSlotItem();
            bool canActivate = it.MayActivateSlotItem() && it.CanActivateSlotItem();
            bool mayConfigure = it.MayConfigureSlotItem();
            bool canConfigure = mayConfigure && it.CanConfigureSlotItem();
            bool canToggle = it.MayToggleSlotItem() && it.CanToggleSlotItem();
            bool canPin = ItemPinHelper.MayPin(it);

            if (canOpen)
            {
                bool open = it.contentWindow.IsVisible();
                acts.Add(Act("open", () => open ? Loc.T("act_close_container") : Mech("handler_btn_open"), () =>
                {
                    Close();
                    if (it.contentWindow.IsVisible()) { it.CloseContentWindow(); SpeechOut.Focus(Loc.T("act_closed", Items.Name(it))); return; }
                    ItemMouseDoubleClickHandler.current.OpenContentAction(it, CenterOf(it));
                }));
            }
            else if (it.contentWindow == null && it.examineWindow != null)
            {
                acts.Add(Act("examine", () => Loc.T("act_examine"), () =>
                {
                    Close();
                    ItemMouseDoubleClickHandler.current.OpenExamineAction(it, CenterOf(it));
                }));
            }
            // An illiterate character cannot read documents: the game just leaves Read out of the menu. Say why.
            if (!canActivate && !it.MayActivateSlotItem() && it.IsTag("DOCUMENT") && !HealthData.CanRead())
                acts.Add(new NavItem { Key = "illiterate", Label = () => Mech("handler_btn_read") + ", " + Loc.T("act_illiterate"), IsText = true });
            if (canActivate || it.MayActivateSlotItem())
                acts.Add(Act("activate", () => ActivateLabel(it), () =>
                {
                    Close();
                    if (!(it.MayActivateSlotItem() && it.CanActivateSlotItem())) { SpeechOut.Focus(Loc.T("act_not_now")); return; }
                    string label = ActivateLabel(it), name = Items.Name(it), before = Items.Summary(it);
                    string sec = Navigator.FocusedSection?.Key;
                    var had = Items.Holdings();
                    it.ActivateSlotItem();
                    // Say what changed: the item used up, or its state. A panel it opened announces itself.
                    Later.Run(0.3f, () =>
                    {
                        if (!Items.Alive(it)) SpeechOut.Focus(Loc.T("act_done", label, name));
                        else
                        {
                            string now = Items.Summary(it);
                            if (now != before) SpeechOut.Focus(now);
                            // Nothing in its own words changed and nothing opened: still confirm the press.
                            else if (Navigator.FocusedSection?.Key == sec || Navigator.FocusedItem?.Target == it) SpeechOut.Focus(Loc.T("act_done", label, name));
                        }
                        Items.SayGains(had);
                    });
                }, enabled: canActivate));
            if (canUse)
            {
                acts.Add(Act("use", () => Mech("handler_btn_use"), () => { Close(); Holding.StartUse(it, false); }));
                acts.Add(Act("equip", () => Mech("handler_btn_equip"), () => { Close(); Holding.StartUse(it, true); }));
            }
            if (mayConfigure)
                acts.Add(Act("configure", () => Mech("handler_btn_configure", "Configure"), () => { Close(); it.ConfigureSlotItem(); }, enabled: canConfigure));
            if (canToggle)
                acts.Add(Act("toggle", () => ToggleLabel(it), () =>
                {
                    Close();
                    it.ToggleSlotItem();
                    Later.Run(0.2f, () => SpeechOut.Focus(Items.Summary(it)));
                }));
            if (canUnload)
                acts.Add(Act("unload", () => Mech("handler_btn_unload"), () =>
                {
                    Close();
                    int before = Items.Contents(it).Count;
                    it.TryUnloadAll(skipPinned: true);
                    int after = Items.Contents(it).Count;
                    SpeechOut.Focus(Loc.T("act_unloaded", before - after, after));
                }));

            bool canTake = Items.CanTake(it, out string why);
            if (canTake)
            {
                var stores = Items.StorePlaces();
                // With a customer waiting, the negotiation counter is where goods go, theirs or yours.
                if (PlayerStore.Instance.IsClientPresent())
                {
                    int counter = stores.FindIndex(p => ReferenceEquals(p.Node, EmporiumEntry.Instance.backInvinvElement));
                    if (counter > 0) { var c = stores[counter]; stores.RemoveAt(counter); stores.Insert(0, c); }
                }
                foreach (var p in stores)
                {
                    if (ReferenceEquals(p.Node, it.parentInventory)) continue;
                    var place = p;
                    bool ok = Items.CanAccept(place.Node, it);
                    acts.Add(Act("to:" + place.Name, () => Loc.T("act_move_to", place.Name), () =>
                    {
                        Close();
                        var before = it.parentInventory;
                        if (Items.MoveTo(it, place.Node) == 0) SpeechOut.Focus(Loc.T("move_refused", Items.Name(it), place.Name));
                        else Items.ReportMove(it, before);
                    }, enabled: ok, whyNot: () => MoveRefused(it, place.Node, place.Name)));
                }
                acts.Add(Act("position", () => Loc.T("act_position"), () => { Close(); PositionScreen.Open(it); }));
                acts.Add(Act("pickup", () => Loc.T("act_pick_up"), () => { Close(); Holding.PickUp(it); }));
                // Part of a stack (the game's Alt drag takes one, Shift drag half): Left and Right choose how many.
                int maxTake = it.MaxNumRemove();
                if (maxTake > 1)
                {
                    if (_take < 1 || _take > maxTake) _take = (maxTake + 1) / 2;
                    acts.Add(new NavItem
                    {
                        Key = "pickup_part",
                        Label = () => Loc.T("act_pick_up_part", _take, maxTake),
                        Details = () => new List<string> { Loc.T("act_pick_up_part_hint") },
                        AdjustSpeaks = true,
                        Adjust = dir =>
                        {
                            int step = Math.Abs(dir) >= 10 ? 10 : 1;
                            _take = Math.Max(1, Math.Min(maxTake, _take + (dir < 0 ? -step : step)));
                            SpeechOut.Focus(Loc.T("act_pick_up_part", _take, maxTake));
                            return true;
                        },
                        Activate = () => { int n = _take; Close(); Holding.PickUp(it, n); },
                    });
                }
                foreach (var w in Items.OpenContainers())
                {
                    if (w.parentItems != null && w.parentItems.Contains(it)) continue;
                    var win = w;
                    // Several places in it take the item (a blender's Input and Container): the player chooses.
                    var places = TargetPlaces(win, it);
                    if (places.Count > 1)
                    {
                        foreach (var p in places)
                        {
                            var node = p;
                            acts.Add(Act("towin:" + win.GetHashCode() + ":" + node.GetHashCode(), () => Loc.T("act_move_to", Items.PlaceName(node)), () =>
                            {
                                Close();
                                var before = it.parentInventory;
                                if (Items.MoveTo(it, node) == 0) SpeechOut.Focus(Loc.T("move_refused", Items.Name(it), Items.PlaceName(node)));
                                else Items.ReportMove(it, before);
                            }));
                        }
                        continue;
                    }
                    var target = TargetInventory(win, it);
                    if (target == null || ReferenceEquals(target, it.parentInventory)) continue;
                    bool ok = Items.CanAccept(target, it);
                    acts.Add(Act("towin:" + win.GetHashCode(), () => Loc.T("act_move_to", Items.WindowName(win)), () =>
                    {
                        Close();
                        var before = it.parentInventory;
                        if (Items.MoveTo(it, target) == 0) SpeechOut.Focus(Loc.T("move_refused", Items.Name(it), Items.WindowName(win)));
                        else Items.ReportMove(it, before);
                    }, enabled: ok, whyNot: () => MoveRefused(it, target, Items.WindowName(win))));
                }
                if (CanTrash(it))
                    acts.Add(Act("trash", () => Loc.T("act_trash"), () => { Close(); Trash(it); }));
            }
            else
            {
                acts.Add(new NavItem { Key = "cannot", Label = () => why, IsText = true });
            }
            if (canPin)
                acts.Add(Act("pin", () => Mech(ItemPinHelper.IsPinned(it) ? "handler_btn_unpin" : "handler_btn_pin"), () =>
                {
                    Close();
                    ItemPinHelper.TogglePinned(it);
                    SpeechOut.Focus(Loc.T(ItemPinHelper.IsPinned(it) ? "act_pinned" : "act_unpinned", Items.Name(it)));
                }));
            sections.Add(acts);
        }

        internal static void Trash(GameItem it)
        {
            var before = it.parentInventory;
            Items.MoveTo(it, EmporiumEntry.Instance.trashcan.contentWindow.child as GameInventory);
            Items.ReportMove(it, before);
        }

        /// <summary>The game's Delete-key trash (StoreUIManager.TryTrashHoveredItem) conditions.</summary>
        internal static bool CanTrash(GameItem it)
        {
            var e = EmporiumEntry.Instance;
            if (e == null || e.trashcan == null) return false;
            if (PlayerStore.Instance.playerLocation != PlayerStore.PlayerLocation.IN_STORE) return false;
            if (MapUIManager.Instance != null && MapUIManager.Instance.isOutside) return false;
            if (!Items.Owned(it) || it == e.trashcan || !it.MayRemove() || it.MaxNumRemove() < 1) return false;
            return e.trashcan.contentWindow?.child is GameInventory inv && it.parentInventory != inv;
        }

        /// <summary>Where a "move to" an open window puts the item: the first of its inventories that takes it. A machine
        /// window lists its small slots first (the vending machine's battery), so the first inventory alone would refuse
        /// nearly everything. When none takes it, the main grid stands for the window (and the move says unavailable).</summary>
        /// <summary>The differently captioned places of a window that take the item now ("Special 1" to "3" count as one).</summary>
        private static List<GameInventory> TargetPlaces(PixelWindow w, GameItem it)
        {
            var l = new List<GameInventory>();
            var names = new HashSet<string>();
            try
            {
                foreach (var inv in GraphUtils.FindChildrenType<GameInventory>(w))
                {
                    if (inv == null || ReferenceEquals(inv, it.parentInventory) || !Items.CanAccept(inv, it)) continue;
                    string n = PixelWalk.SlotName(inv);
                    if (n != null && names.Add(n.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9', ' '))) l.Add(inv);
                }
            }
            catch { }
            return l;
        }

        private static GameInventory TargetInventory(PixelWindow w, GameItem it)
        {
            GameInventory first = null, grid = null;
            try
            {
                foreach (var inv in GraphUtils.FindChildrenType<GameInventory>(w))
                {
                    if (inv == null || ReferenceEquals(inv, it.parentInventory)) continue;
                    if (first == null) first = inv;
                    if (grid == null && inv is GameGridInventory) grid = inv;
                    if (Items.CanAccept(inv, it)) return inv;
                }
            }
            catch { }
            return grid ?? first;
        }

        private static string ActivateLabel(GameItem it)
        {
            if (MachineHelper.HasCancelAction(it)) return Mech("handler_btn_cancel", "Cancel");
            if (XmasHelper.IsGift(it)) return Mech("handler_btn_open"); // its tooltip says to open it
            if (AppraisalRankHelper.IsCertificate(it)) return Mech("handler_btn_activate");
            if (it.IsTag("DOCUMENT")) return Mech("handler_btn_read");
            if (it.IsTag("NARCOTIC") || it.IsTag("SUBSTANCE") || it.IsTag("ALCOHOL") || it.IsTag("MEDICAL") || it.IsTag("LIQUID_LUCK_TAG")) return Mech("handler_btn_consume");
            return Mech("handler_btn_activate");
        }

        private static string ToggleLabel(GameItem it)
        {
            if (it.identifier == "ammo_box") return Mech(it.IsTag("AMMO_BOX_PACKAGED_TAG") ? "handler_btn_unpack" : "handler_btn_pack");
            return Mech("handler_btn_toggle");
        }

        /// <summary>Screen position of the item, for game functions that place a window near the mouse.</summary>
        private static Vector2 CenterOf(GameItem it)
        {
            try
            {
                var rt = (it as PixelElement)?.rectTransform;
                if (rt != null)
                {
                    var cam = rt.GetComponentInParent<Canvas>()?.worldCamera;
                    return RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
                }
            }
            catch { }
            return new Vector2(UnityEngine.Screen.width / 2f, UnityEngine.Screen.height / 2f);
        }

        private static NavItem Act(string key, Func<string> label, Action run, bool enabled = true, Func<string> whyNot = null)
        {
            string Why() { try { return whyNot?.Invoke(); } catch { return null; } }
            return new NavItem
            {
                Key = key,
                Label = () => label() + (enabled ? "" : ", " + Loc.T("state_unavailable")),
                Details = enabled || whyNot == null ? (Func<List<string>>)null : () => { string w = Why(); return w != null ? new List<string> { w } : new List<string>(); },
                Activate = () =>
                {
                    if (!enabled) { SpeechOut.Focus(Why() ?? Loc.T("act_not_now")); return; }
                    run();
                },
            };
        }

        /// <summary>A refused move, said the way the game would show it: the place's name and, when the game gives one,
        /// its drag tooltip reason.</summary>
        private static string MoveRefused(GameItem it, GraphNodeStorage node, string placeName)
        {
            string why = Items.RefusalReason(it, null, node as GameInventory);
            return Loc.T("move_refused", Items.Name(it), placeName) + (why != null ? " " + why : "");
        }

        public override void OnEnter() => InputGate.ModalOpen = true;
        public override void OnExit() => InputGate.ModalOpen = false;

        public override bool Back() { Close(); SpeechOut.Focus(Loc.T("menu_closed")); return true; }

        public override bool HandleKeys()
        {
            if (Keys.Down(KeyCode.Escape)) { Back(); return true; }
            return false;
        }
    }
}
