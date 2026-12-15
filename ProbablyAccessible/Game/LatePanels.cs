using System;
using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Speech;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// Late-game machine panels with dedicated readers:
    /// - the chem finisher's recipe list (a uGUI scene panel, ChemFinisherUIManager): each recipe is one item that
    ///   says which one the machine has selected (SELECTED_CHEM_ID_TAG) and picks it on Enter;
    /// - the reactor upgrade graph (CustomUI "reactor_upgrades"): one item per node with its level, its state (maxed,
    ///   locked until which node is full, costs a point) and its description, which the game puts in a tooltip;
    /// - the mind reprogrammer (CustomUI "mind_reprogrammer"): one item per perk with its type as a word (the game
    ///   tints the icon), its cost, active, and the Add or Remove button; the effect from its hover tooltip;
    /// - the programmable printer chip (CustomUI "programmable_printer_chip"): Activate and Delete named after their
    ///   recipe, with the game's own condition when one is unavailable.
    /// The hoppers and the storage coordinator are in LatePickers.cs.
    /// </summary>
    internal static class LatePanels
    {
        public static void Install()
        {
            Panels.Titlers.Add(ChemTitle);
            Panels.Readers.Add(ReadChem);
            Panels.Readers.Add(ReadReactor);
            Panels.Readers.Add(ReadMind);
            Panels.Readers.Add(ReadChip);
            Panels.Closers.Add(go =>
            {
                if (!IsChem(go)) return false;
                Chem.HideUI();
                return true;
            });
        }

        // ---------------------------------------------------------------- chem finisher

        private static ChemFinisherUIManager Chem => ChemFinisherUIManager.Instance;

        private static bool IsChem(GameObject go)
        {
            try { return Chem != null && go != null && go == Chem.UIPanel; }
            catch { return false; }
        }

        private static string ChemTitle(GameObject go)
        {
            if (!IsChem(go)) return null;
            return LateKit.GameUI("chem_finisher_title");
        }

        private static bool ReadChem(GameObject go, NavSection sec)
        {
            if (!IsChem(go)) return false;
            string kp = sec.Key + "/";
            var list = Chem.LayoutGroup;
            UiWalk.Collect(go, sec, true, g =>
            {
                if (list == null || g != list) return false;
                foreach (Transform c in list.transform)
                {
                    if (c == null || !c.gameObject.activeInHierarchy) continue;
                    var el = c.GetComponent<ChemFinishElement>();
                    if (el != null && !string.IsNullOrEmpty(el.identifier)) sec.Add(RecipeItem(el, kp));
                }
                return true;
            }, kp);
            // The heading is the section's name; a close button goes last, wherever the prefab put it.
            string head = Panels.PanelTitle(go);
            sec.Items.RemoveAll(i => i.IsText && i.SafeLabel() == head);
            int ci = sec.Items.FindIndex(i => i.Activate != null && i.SafeLabel() == Loc.T("ui_close"));
            if (ci >= 0 && ci < sec.Items.Count - 1) { var c = sec.Items[ci]; sec.Items.RemoveAt(ci); sec.Items.Add(c); }
            return true;
        }

        private static bool IsSelectedRecipe(string id)
        {
            try
            {
                var m = Chem?.currentItem;
                if (m == null || !m.IsTag(MachineChemFinisher.SELECTED_CHEM_ID_TAG)) return false;
                return m.GetTagReadonly(MachineChemFinisher.SELECTED_CHEM_ID_TAG).GetString() == id;
            }
            catch { return false; }
        }

        private static NavItem RecipeItem(ChemFinishElement el, string kp)
        {
            string id = el.identifier;
            return new NavItem
            {
                Key = kp + "chem:" + id,
                Target = el.gameObject,
                Label = () =>
                {
                    if (el == null) return "";
                    var parts = new List<string>();
                    foreach (var t in new TMP_Text[] { el.displayTMP, el.volumeTMP, el.dryTMP })
                    {
                        string s = t != null ? UiWalk.Read(t) : "";
                        if (!string.IsNullOrEmpty(s)) parts.Add(s);
                    }
                    if (IsSelectedRecipe(id)) parts.Add(Loc.T("state_selected"));
                    return string.Join(", ", parts.ToArray());
                },
                Activate = () =>
                {
                    if (el == null || Chem == null || Chem.currentItem == null) { SpeechOut.Focus(Loc.T("state_unavailable")); return; }
                    bool was = IsSelectedRecipe(id);
                    // The row's own control first (a Button or an EventTrigger: the prefab wiring is not in the code),
                    // then the game's handler itself if that did not select the recipe.
                    var b = el.GetComponentInChildren<Button>(true);
                    if (b != null && b.isActiveAndEnabled && b.interactable) Pointer.Click(b.gameObject);
                    else
                    {
                        var trig = el.GetComponentInChildren<UnityEngine.EventSystems.EventTrigger>(true);
                        if (trig != null && trig.isActiveAndEnabled) Pointer.Click(trig.gameObject);
                    }
                    if (!IsSelectedRecipe(id)) el.OnButtonClick();
                    // A new choice changes the label, which the navigator speaks; the same choice would be silent.
                    if (was) Navigator.Reannounce();
                },
            };
        }

        // ---------------------------------------------------------------- reactor upgrades

        /// <summary>Every upgrade costs one point (ReactorUpgradeGraph.Spend).</summary>
        private const int ReactorCost = 1;

        private static bool ReadReactor(GameObject go, NavSection sec)
        {
            var cw = LateKit.Window(go, ReactorUpgradeWindow.WINDOW_ID);
            if (cw == null) return false;
            var reactor = ReactorUpgradeWindow.openReactor;
            var views = ReactorUpgradeWindow.nodeViews;
            if (reactor == null || views == null || views.Count == 0) return false;
            Transform graph = null;
            try { graph = views[0].panel?.root != null ? views[0].panel.root.transform.parent : null; } catch { }
            if (graph == null) return false;
            string kp = sec.Key + "/";
            LateKit.Walk(go, cw, sec, kp, g =>
            {
                if (g.transform != graph) return false;
                // The graph's lines and positions become each node's state and details.
                foreach (var nv in views) if (nv?.node != null) sec.Add(NodeItem(reactor, nv, kp));
                return true;
            });
            return true;
        }

        private static string NodeName(ReactorUpgradeGraph.Node n)
        {
            try { return TextClean.Clean(n.name != null ? n.name() : n.id); } catch { return n.id; }
        }

        private static string Names(IEnumerable<string> ids)
        {
            var l = new List<string>();
            foreach (var id in ids)
            {
                var n = ReactorUpgradeGraph.Find(id);
                if (n != null) l.Add(NodeName(n));
            }
            return string.Join(", ", l.ToArray());
        }

        private static string NodeState(GameItem reactor, ReactorUpgradeGraph.Node n)
        {
            if (ReactorUpgradeGraph.IsFull(reactor, n)) return Loc.T("late_reactor_maxed");
            if (!ReactorUpgradeGraph.IsAvailable(reactor, n)) return Loc.T("late_reactor_locked", Names(n.connectedFrom ?? new string[0]));
            string s = Loc.T("late_reactor_available") + ", " + Loc.N("late_reactor_cost", ReactorCost);
            if (ReactorUpgradeGraph.GetPoints(reactor) < ReactorCost) s += ", " + Loc.T("late_reactor_no_points");
            return s;
        }

        private static NavItem NodeItem(GameItem reactor, ReactorUpgradeWindow.NodeView nv, string kp)
        {
            var node = nv.node;
            return new NavItem
            {
                Key = kp + "node:" + node.id,
                Target = node,
                Label = () => Loc.T("late_reactor_node", NodeName(node), ReactorUpgradeGraph.GetLevel(reactor, node), node.maxLevel, NodeState(reactor, node)),
                Details = () =>
                {
                    var d = TextClean.Lines(ReactorUpgradeGraph.Describe(node));
                    if (node.connectedFrom != null && node.connectedFrom.Length > 0) d.Add(Loc.T("late_reactor_needs", Names(node.connectedFrom)));
                    var next = new List<string>();
                    foreach (var o in ReactorUpgradeGraph.Nodes)
                        if (o?.connectedFrom != null && Array.IndexOf(o.connectedFrom, node.id) >= 0) next.Add(o.id);
                    if (next.Count > 0) d.Add(Loc.T("late_reactor_unlocks", Names(next)));
                    string rule = LateKit.GameMech("mech_reactor_unlock_rule");
                    if (!string.IsNullOrEmpty(rule)) d.Add(rule);
                    return d;
                },
                Activate = () =>
                {
                    var b = nv.button?.button;
                    if (b != null && b.isActiveAndEnabled && b.interactable) { Pointer.Click(b.gameObject); return; }
                    SpeechOut.Focus(Loc.T("state_unavailable") + ", " + NodeState(reactor, node));
                },
            };
        }

        // ---------------------------------------------------------------- mind reprogrammer

        private static bool ReadMind(GameObject go, NavSection sec)
        {
            var cw = LateKit.Window(go, MindReprogrammerHelper.WINDOW_ID);
            if (cw == null) return false;
            var device = MindReprogrammerHelper.openItem;
            var host = MindReprogrammerHelper.listHost;
            if (device == null || host == null) return false;
            string kp = sec.Key + "/";
            // What the device's own tooltip says (charge, cooldown): the reasons a button is unavailable.
            sec.Add(new NavItem
            {
                Key = kp + "device",
                Label = () => string.Join(", ", DeviceLines(device, false).ToArray()),
                Details = () => DeviceLines(device, true),
                IsText = true,
            });
            LateKit.Walk(go, cw, sec, kp, g =>
            {
                if (g.transform.parent != host) return false;
                var tip = g.GetComponentInChildren<MindReprogrammerHelper.PerkHoverTooltip>(true);
                if (tip == null || tip.perk == null) return false;
                sec.Add(PerkItem(device, tip.perk, g, kp));
                return true;
            });
            return true;
        }

        private static List<string> DeviceLines(GameItem device, bool withHint)
        {
            var l = new List<string>();
            try
            {
                l.Add(LateKit.GameMech("mech_mind_reprogrammer_charge", MindReprogrammerHelper.GetCharge(device)));
                l.Add(Cooldown(device));
                if (withHint) l.Add(LateKit.GameMech("mech_mind_reprogrammer_charge_hint"));
            }
            catch { }
            l.RemoveAll(string.IsNullOrEmpty);
            return l;
        }

        private static string Cooldown(GameItem device)
        {
            int days = MindReprogrammerHelper.GetCooldown(device);
            if (days <= 0) return LateKit.GameMech("mech_mind_reprogrammer_ready");
            return days == 1 ? LateKit.GameMech("mech_mind_reprogrammer_cooldown_one") : LateKit.GameMech("mech_mind_reprogrammer_cooldown", days);
        }

        /// <summary>The perk's type, which the game shows only as the icon's tint (green, red, orange).</summary>
        private static string PerkType(StartingPerk p)
        {
            switch (p.type)
            {
                case StartingPerk.StartingPerkType.POSITIVE: return Loc.T("late_perk_positive");
                case StartingPerk.StartingPerkType.NEGATIVE: return Loc.T("late_perk_negative");
                default: return Loc.T("late_perk_neutral");
            }
        }

        /// <summary>Why the row's button is unavailable, in MindReprogrammerHelper.CanApply's order, with the game's words.</summary>
        private static string PerkBlock(GameItem device, StartingPerk p)
        {
            try
            {
                if (MindReprogrammerHelper.GetCooldown(device) > 0) return Cooldown(device);
                string inc = MindReprogrammerHelper.GetBlockTooltip(p);
                if (!string.IsNullOrEmpty(inc)) return TextClean.Clean(inc);
                if (MindReprogrammerHelper.GetCharge(device) < MindReprogrammerHelper.GetCost(p))
                    return LateKit.GameMech("mech_mind_reprogrammer_charge", MindReprogrammerHelper.GetCharge(device));
            }
            catch { }
            return null;
        }

        private static NavItem PerkItem(GameItem device, StartingPerk perk, GameObject row, string kp)
        {
            return new NavItem
            {
                Key = kp + "perk:" + perk.id,
                Target = row,
                Label = () =>
                {
                    var parts = new List<string> { TextClean.Clean(perk.GetLocalizedDisplayName()), PerkType(perk), Loc.T("late_mind_cost", MindReprogrammerHelper.GetCost(perk)) };
                    if (StartingPerk.IsPerkActive(perk.id))
                    {
                        string act = TextClean.Clean(LocHelper.GetLocalizedUI("ui_mind_reprogrammer_active")).Trim('[', ']', ' ');
                        if (!string.IsNullOrEmpty(act)) parts.Add(act);
                    }
                    var b = LateKit.ButtonIn(row);
                    if (b != null)
                    {
                        string cap = UiWalk.TextOf(b.gameObject);
                        if (!string.IsNullOrEmpty(cap)) parts.Add(cap);
                        if (!b.interactable) parts.Add(Loc.T("state_unavailable"));
                    }
                    return string.Join(", ", parts.ToArray());
                },
                Details = () =>
                {
                    var d = TextClean.Lines(perk.GetLocalizedDescription());
                    // The hover tooltip's cost line (PerkHoverTooltip).
                    d.Add(perk.cost + " " + TextClean.Clean(LocHelper.GetLocalizedPerkTable("perk_points")));
                    var b = LateKit.ButtonIn(row);
                    if (b != null && !b.interactable)
                    {
                        string why = PerkBlock(device, perk);
                        if (!string.IsNullOrEmpty(why)) d.Add(why);
                    }
                    return d;
                },
                Activate = () =>
                {
                    var b = LateKit.ButtonIn(row);
                    if (b != null && b.isActiveAndEnabled && b.interactable) { Pointer.Click(b.gameObject); return; }
                    string why = PerkBlock(device, perk);
                    SpeechOut.Focus(Loc.T("state_unavailable") + (string.IsNullOrEmpty(why) ? "" : ". " + why));
                },
            };
        }

        // ---------------------------------------------------------------- programmable printer chip

        private static bool ReadChip(GameObject go, NavSection sec)
        {
            var cw = LateKit.Window(go, ProgrammableChipHelper.WINDOW_ID);
            if (cw == null) return false;
            var chip = ProgrammableChipHelper.openChip;
            var content = ProgrammableChipHelper.listContent;
            if (chip == null || content == null) return false;
            string kp = sec.Key + "/";
            string scanAll = LateKit.Clean(LocHelper.GetLocalizedUIOrDefault("ui_programmable_chip_btn_scan_all", "Scan All Owned Chips"));
            LateKit.Walk(go, cw, sec, kp, g =>
            {
                if (g == content.gameObject)
                {
                    var memory = ProgrammableChipHelper.GetMemory(chip);
                    var rows = new List<GameObject>();
                    foreach (Transform c in content) if (c != null && c.gameObject.activeInHierarchy) rows.Add(c.gameObject);
                    if (rows.Count != memory.Count) return false; // not the layout this reader knows: the generic walk reads it
                    for (int i = 0; i < rows.Count; i++) AddChipRow(sec, kp, chip, memory[i], rows[i]);
                    return true;
                }
                var b = g.GetComponent<Button>();
                if (b != null && !string.IsNullOrEmpty(scanAll) && UiWalk.TextOf(g) == scanAll)
                {
                    sec.Add(ScanAllItem(chip, b, scanAll, kp));
                    return true;
                }
                return false;
            });
            return true;
        }

        private static string RecipeName(string id) => LateKit.Clean(ProgrammableChipHelper.GetRecipeName(id));

        /// <summary>The game's conditions for a disabled button (ProgrammableChipHelper.AddRow), as facts.</summary>
        private static string ChipBusyReason(GameItem chip)
        {
            try
            {
                if (GeneralHelper.IsItemLocked(chip)) return Loc.T("late_chip_why_locked");
                var machine = GraphUtils.FindParentType<GameItem>(chip);
                if (machine != null) return Loc.T("late_chip_why_working", Items.Name(machine));
            }
            catch { }
            return null;
        }

        private static string ActivateReason(GameItem chip, string id)
        {
            try { if (!DirectoryMaster.Has<GameItem>(id)) return Loc.T("late_chip_why_unknown"); } catch { }
            return ProgrammableChipHelper.IsBusy(chip) ? ChipBusyReason(chip) : null;
        }

        private static void AddChipRow(NavSection sec, string kp, GameItem chip, string id, GameObject row)
        {
            bool active = id == ProgrammableChipHelper.GetActiveId(chip);
            var buttons = row.GetComponentsInChildren<Button>(true);
            Button act = !active && buttons.Length >= 2 ? buttons[0] : null;
            Button del = buttons.Length > 0 ? buttons[buttons.Length - 1] : null;
            string activeWord = LateKit.Clean(LocHelper.GetLocalizedUIOrDefault("ui_programmable_chip_active", "Active"));
            // One key for the row's first item, active or not, so focus stays on it when it is activated.
            if (active)
                sec.Add(new NavItem { Key = kp + "rcp:" + id, Label = () => RecipeName(id) + ", " + activeWord, IsText = true });
            else if (act != null)
                sec.Add(ChipButton(kp + "rcp:" + id, act, id, () => ActivateReason(chip, id)));
            if (del != null)
                sec.Add(ChipButton(kp + "del:" + id, del, id, () => ProgrammableChipHelper.IsBusy(chip) ? ChipBusyReason(chip) : null));
        }

        private static NavItem ChipButton(string key, Button b, string id, Func<string> reason)
        {
            return new NavItem
            {
                Key = key,
                Target = b.gameObject,
                Label = () =>
                {
                    if (b == null) return "";
                    string l = Loc.T("late_chip_button", RecipeName(id), UiWalk.TextOf(b.gameObject));
                    return b.interactable ? l : l + ", " + Loc.T("state_unavailable");
                },
                Details = () =>
                {
                    var d = new List<string>();
                    if (b != null && !b.interactable) { string r = reason(); if (!string.IsNullOrEmpty(r)) d.Add(r); }
                    return d;
                },
                Activate = () =>
                {
                    if (b != null && b.isActiveAndEnabled && b.interactable) { Pointer.Click(b.gameObject); return; }
                    string r = reason();
                    SpeechOut.Focus(Loc.T("state_unavailable") + (string.IsNullOrEmpty(r) ? "" : ", " + r));
                },
            };
        }

        private static string MemoryTitle(GameItem chip)
            => LateKit.Clean(LocHelper.GetLocalizedUIOrDefault("ui_programmable_chip_memory_title", "Recipes in Memory: {0}", ProgrammableChipHelper.GetMemory(chip).Count));

        private static NavItem ScanAllItem(GameItem chip, Button b, string caption, string kp)
        {
            return new NavItem
            {
                Key = kp + "scanall",
                Target = b.gameObject,
                Label = () => b != null && !b.interactable ? caption + ", " + Loc.T("state_unavailable") : caption,
                Activate = () =>
                {
                    if (b == null || !b.isActiveAndEnabled || !b.interactable) { SpeechOut.Focus(Loc.T("state_unavailable")); return; }
                    Pointer.Click(b.gameObject);
                    // The result is a sound and the memory count in the window's heading: say the count.
                    Later.Run(0.2f, () => SpeechOut.Focus(MemoryTitle(chip)));
                },
            };
        }
    }

    /// <summary>Helpers shared by the late-game panel readers (LatePanels, LatePickers).</summary>
    internal static class LateKit
    {
        /// <summary>The live CustomUI window with this id when <paramref name="go"/> is its root.</summary>
        public static CustomUIWindow Window(GameObject go, string id)
        {
            try
            {
                var m = CustomUIManager.Instance;
                if (m == null || go == null) return null;
                var w = m.GetWindow(id);
                return w != null && w.IsAlive && w.root == go ? w : null;
            }
            catch { return null; }
        }

        /// <summary>An element of a CustomUI window by id, without the game's warning when it has none.</summary>
        public static CustomUIElement Elem(CustomUIWindow w, string id)
        {
            try { return w != null && w.elements != null && w.elements.TryGetValue(id, out var e) && e != null && e.root != null ? e : null; }
            catch { return null; }
        }

        /// <summary>
        /// The generic walk of a CustomUI window (as Panels does it: title bar and close button left out, Close last),
        /// with <paramref name="intercept"/> called for every object on the way: it may add its own items for that
        /// object and return true to keep the generic walk out of it.
        /// </summary>
        public static void Walk(GameObject root, CustomUIWindow cw, NavSection sec, string kp, Func<GameObject, bool> intercept)
        {
            var close = cw?.frame != null ? cw.frame.closeButton : null;
            var title = cw?.frame != null ? cw.frame.titleText : null;
            UiWalk.Collect(root, sec, true, g =>
            {
                if (close != null && g == close.gameObject) return true;
                if (title != null && g == title.gameObject) return true;
                try { return intercept != null && intercept(g); }
                catch (Exception ex) { RateLimited.Warn("latewalk:" + sec.Key, "Late panel reader failed in " + sec.Key + ": " + ex.Message); return false; }
            }, kp);
            if (close != null && UiWalk.Visible(close.gameObject)) sec.Add(UiWalk.ButtonItem(close, kp, () => Loc.T("ui_close")));
        }

        public static Button ButtonIn(GameObject go)
        {
            if (go == null) return null;
            return go.GetComponent<Button>() ?? go.GetComponentInChildren<Button>(true);
        }

        public static string Clean(string s) => TextClean.Clean(s) ?? "";

        public static string GameUI(string key, params object[] args)
        {
            try
            {
                string s = Clean(LocHelper.GetLocalizedUI(key, args));
                return string.IsNullOrEmpty(s) || s == key ? null : s;
            }
            catch { return null; }
        }

        public static string GameMech(string key, params object[] args)
        {
            try
            {
                string s = Clean(LocHelper.GetLocalizedMechanic(key, args));
                return string.IsNullOrEmpty(s) || s == key ? null : s;
            }
            catch { return null; }
        }

        /// <summary>
        /// Items a sighted player can point at now: the top-level items of every visible pixel window (the store's
        /// places, in the mod's order, then the containers and machines the player opened, then any other visible
        /// window), as RenderHandler.RaycastElement finds them under the mouse. Contents of closed containers are not
        /// in view and are left out.
        /// </summary>
        public static List<GameItem> ItemsInView()
        {
            var list = new List<GameItem>();
            var seen = new HashSet<GameItem>();
            void From(GraphNodeStorage n)
            {
                if (n == null) return;
                try
                {
                    foreach (var it in GraphUtils.FindChildrenType<GameItem>(n))
                        if (it != null && Items.Alive(it) && seen.Add(it)) list.Add(it);
                }
                catch { }
            }
            try
            {
                // A place without a window (the dossier on the wall) keeps its papers out of view.
                foreach (var p in Items.StorePlaces())
                    if (p.Window != null && p.Window.IsVisible()) From(p.Node);
                foreach (var w in Items.OpenContainers()) From(w);
                var wh = WindowsHandler.current;
                if (wh != null)
                    foreach (var w in wh.visibleWindows)
                        if (w != null && w.IsVisible()) From(w);
            }
            catch (Exception ex) { RateLimited.Warn("late.inview", "Items in view failed: " + ex.Message); }
            return list;
        }

        private static string _green, _red;

        /// <summary>The colour word of a text the game tints with RichTextBuilder.Color (LightGreen, LightRed), or null.</summary>
        public static string ColorWord(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return null;
            try
            {
                if (_green == null) _green = ((int)RenderHandler.ColorPalette.LightGreen).ToString("x6");
                if (_red == null) _red = ((int)RenderHandler.ColorPalette.LightRed).ToString("x6");
                if (raw.IndexOf(_green, StringComparison.OrdinalIgnoreCase) >= 0) return Loc.T("late_color_green");
                if (raw.IndexOf(_red, StringComparison.OrdinalIgnoreCase) >= 0) return Loc.T("late_color_red");
            }
            catch { }
            return null;
        }
    }
}
