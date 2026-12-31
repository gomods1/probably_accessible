using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Speech;
using UnityEngine;
using UnityEngine.UI;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// Wild's network (WildNetworkUI, CustomUI "wilds_network"): tabs, then the open tab's upgrades with their state
    /// and price (the game draws them as icons with a price tag), then the unlock button for the chosen one, then
    /// credits and favor. Choosing an upgrade moves focus to its unlock button; buying says what was spent.
    /// </summary>
    internal static class WildNetworkPanel
    {
        public static void Install()
        {
            Panels.Titlers.Add(go => Is(go) ? TextClean.Clean(LocHelper.GetLocalizedUI("inte_wild_network")) : null);
            Panels.Readers.Add(Read);
        }

        private static bool Is(GameObject go)
        {
            try { return WildNetworkUI.window != null && go == WildNetworkUI.window.root; }
            catch { return false; }
        }

        private static PlayerStore Ps => PlayerStore.Instance;

        private static bool Read(GameObject go, NavSection sec)
        {
            if (!Is(go)) return false;
            string kp = sec.Key + "/";
            sec.Intro = () => Loc.T("wild_intro", Ps.playerCash, Ps.wildFavor);

            // Tabs.
            var tabs = WildNetworkUI.tabs;
            for (int i = 0; tabs != null && i < tabs.Count && i < WildNetworkUI.tabViews.Count; i++)
            {
                int idx = i;
                var tab = tabs[i];
                sec.Add(new NavItem
                {
                    Key = kp + "tab:" + tab.tab,
                    Label = () => TextClean.Clean(NetworkUpgrade.GetTabLabel(tab.tab)) + ", " + Loc.T("role_tab")
                                  + (idx == WildNetworkUI.currentTab ? ", " + Loc.T("state_selected") : ""),
                    Activate = () =>
                    {
                        if (idx == WildNetworkUI.currentTab) { SpeechOut.Focus(Loc.T("state_selected")); return; }
                        UiWalk.Click(WildNetworkUI.tabViews[idx].button);
                        Later.Run(0.15f, () => { int n = Ids().Count; SpeechOut.Focus(Loc.T(n == 1 ? "wild_tab_count_one" : "wild_tab_count", n)); });
                    },
                });
            }

            // The open tab's upgrades, recommended first, each once.
            var rec = new HashSet<string>();
            if (tabs != null && WildNetworkUI.currentTab < tabs.Count)
                foreach (var card in tabs[WildNetworkUI.currentTab].cards)
                    if (card.recommended) foreach (var c in card.cells) rec.Add(c.id);
            foreach (var id in Ids())
            {
                string uid = id;
                if (!Ps.networkUpgrade.TryGetValue(uid, out var up)) continue;
                sec.Add(new NavItem
                {
                    Key = kp + "up:" + uid,
                    Label = () => Loc.T("wild_upgrade", TextClean.Clean(up.GetLocalizedTitle()), State(up), up.GetCost())
                                  + (rec.Contains(uid) ? ", " + Loc.T("wild_recommended") : "")
                                  + (WildNetworkUI.selectedId == uid ? ", " + Loc.T("state_selected") : ""),
                    Details = () => UpgradeDetails(up),
                    OnFocus = () => { var s = SlotOf(uid); if (s != null) Hover.Set(s); },
                    Activate = () =>
                    {
                        WildNetworkUI.OnSlotClicked(uid);
                        Navigator.FocusItem(sec.Key, kp + "unlock", false);
                        Later.Run(0.1f, () => SpeechOut.Focus(Loc.T("wild_selected", TextClean.Clean(up.GetLocalizedTitle())) + " " + UnlockLabel()));
                    },
                });
            }

            // The unlock button for the chosen upgrade.
            var frame = WildNetworkUI.frame;
            if (frame != null && WildNetworkUI.selectedId != null && frame.useButton != null && frame.useButton.gameObject.activeInHierarchy)
                sec.Add(new NavItem
                {
                    Key = kp + "unlock",
                    Label = UnlockLabel,
                    Details = () => Ps.networkUpgrade.TryGetValue(WildNetworkUI.selectedId ?? "", out var u) ? UpgradeDetails(u) : null,
                    Activate = Unlock,
                });
            else if (WildNetworkUI.selectedId != null && Ps.networkUpgrade.TryGetValue(WildNetworkUI.selectedId, out var sel))
                sec.Add(new NavItem
                {
                    Key = kp + "unlock",
                    Label = () => Loc.T("wild_cannot", TextClean.Clean(sel.GetLocalizedTitle()), Why(sel)),
                    IsText = true,
                });

            // Funds, with the favor's info tip.
            sec.Add(new NavItem
            {
                Key = kp + "funds",
                Label = () => Loc.T("wild_intro", Ps.playerCash, Ps.wildFavor),
                Details = () => frame != null && frame.favorLabel != null ? UiWalk.Tip(frame.favorLabel.gameObject) : null,
                IsText = true,
            });

            var cw = WildNetworkUI.window;
            var close = cw != null && cw.frame != null ? cw.frame.closeButton : null;
            if (close != null) sec.Add(UiWalk.ButtonItem(close, kp, () => Loc.T("ui_close")));
            return true;
        }

        /// <summary>The open tab's upgrade ids, in the order the cards show them, each once.</summary>
        private static List<string> Ids()
        {
            var l = new List<string>();
            var tabs = WildNetworkUI.tabs;
            if (tabs == null || WildNetworkUI.currentTab >= tabs.Count) return l;
            var cards = new List<NetworkUpgradeLayout.Card>(tabs[WildNetworkUI.currentTab].cards);
            cards.Sort((a, b) => b.recommended.CompareTo(a.recommended));
            foreach (var card in cards)
            {
                var cells = new List<NetworkUpgradeLayout.Cell>(card.cells);
                cells.Sort((a, b) => a.row != b.row ? a.row.CompareTo(b.row) : a.column.CompareTo(b.column));
                foreach (var c in cells) if (!l.Contains(c.id)) l.Add(c.id);
            }
            return l;
        }

        private static WildNetworkSlot SlotOf(string id)
        {
            foreach (var v in WildNetworkUI.slots)
                if (v.id == id && v.icon != null)
                {
                    var s = v.icon.GetComponentInParent<WildNetworkSlot>();
                    if (s != null) return s;
                }
            return null;
        }

        private static bool Affordable(NetworkUpgrade up) => up.GetCost() <= Ps.playerCash + Ps.wildFavor;

        /// <summary>What the slot's border, tag colour and dimming say.</summary>
        private static string State(NetworkUpgrade up)
        {
            bool owned = up.IsUnlocked();
            if (owned && up.isRepeatable) return TextClean.Clean(up.GetLocalizedAlreadyBought());
            if (owned) return Loc.T("wild_owned");
            if (!up.IsHavePrerequisite()) return Loc.T("wild_needs", TextClean.Clean(up.GetMissingPrerequisite()).TrimEnd('.', ' '));
            if (!up.IsReady()) return Loc.T("wild_cooldown", up.cooldownCurrent);
            if (!Affordable(up)) return Loc.T("wild_expensive");
            return Loc.T("wild_available");
        }

        private static string Why(NetworkUpgrade up)
        {
            string s = State(up);
            return s == Loc.T("wild_available") ? "" : s;
        }

        private static List<string> UpgradeDetails(NetworkUpgrade up)
        {
            var d = new List<string>();
            void Add(string s) { s = TextClean.Clean(s); if (!string.IsNullOrEmpty(s)) d.Add(s); }
            Add(up.GetLocalizedTitle());
            Add(up.GetLocalizedSubtitle());
            Add(up.GetLocalizedDescription());
            if (up.cooldownDuration != 0) d.Add(Loc.T("wild_cooldown_len", up.cooldownDuration) + (up.cooldownCurrent != 0 ? ", " + Loc.T("wild_cooldown", up.cooldownCurrent) : ""));
            if (!up.IsUnlocked() && !up.IsHavePrerequisite()) Add(LocHelper.GetLocalizedUI("network_ui_prerequisite", up.GetMissingPrerequisite()));
            try
            {
                if (!up.IsUnlocked() && SpecialistHelper.GetPricePercent(up.id) > 100)
                    Add(LocHelper.GetLocalizedUIOrDefault("network_ui_specialist_price", "{0}: your first upgrade from another profession costs {1}% of its normal price.",
                        StartingPerkList.Specialist().GetLocalizedDisplayName(), SpecialistHelper.GetPricePercent(up.id)));
            }
            catch { }
            int cost = up.GetCost();
            int fromFavor = Mathf.Min(Ps.wildFavor, cost);
            if (!up.IsUnlocked()) d.Add(Loc.T("wild_pay", cost, fromFavor, cost - fromFavor));
            return d;
        }

        private static string UnlockLabel()
        {
            if (WildNetworkUI.selectedId == null || !Ps.networkUpgrade.TryGetValue(WildNetworkUI.selectedId, out var up)) return Loc.T("wild_none");
            string l = Loc.T("wild_unlock", TextClean.Clean(up.GetLocalizedTitle()), up.GetCost());
            var b = WildNetworkUI.frame != null ? WildNetworkUI.frame.useButton : null;
            if (b != null && !b.interactable) l += ", " + Loc.T("state_unavailable") + ": " + Why(up);
            return l;
        }

        private static void Unlock()
        {
            string id = WildNetworkUI.selectedId;
            if (id == null || !Ps.networkUpgrade.TryGetValue(id, out var up)) { SpeechOut.Focus(Loc.T("wild_none")); return; }
            var b = WildNetworkUI.frame != null ? WildNetworkUI.frame.useButton : null;
            if (b == null || !b.interactable) { SpeechOut.Focus(Loc.T("wild_cannot", TextClean.Clean(up.GetLocalizedTitle()), Why(up))); return; }
            int cash = Ps.playerCash, favor = Ps.wildFavor;
            var before = StoreItems();
            WildNetworkUI.OnUseClicked();
            if (!up.IsUnlocked() && up.cooldownCurrent == 0 && Ps.playerCash == cash) { SpeechOut.Focus(Loc.T("wild_failed")); return; }
            StatusReport.Absorb();
            SpeechOut.Event(Loc.T("wild_bought", TextClean.Clean(up.GetLocalizedTitle()), favor - Ps.wildFavor, cash - Ps.playerCash));
            // Starter kits (Water Trading, Hydroponics, Ranching...) land in the store at once: say what came and where.
            var byPlace = new Dictionary<string, List<string>>();
            var order = new List<string>();
            foreach (var it in StoreItems())
            {
                if (before.Contains(it)) continue;
                string place = Items.PlaceName(it.parentInventory) ?? "";
                if (!byPlace.TryGetValue(place, out var names)) { byPlace[place] = names = new List<string>(); order.Add(place); }
                names.Add(Items.Name(it));
            }
            foreach (var place in order)
                SpeechOut.Event(Loc.T("wild_delivered", place, Items.CountedNames(byPlace[place])));
        }

        /// <summary>Everything in the store's own places (the spill chain the game fills with unlock kits).</summary>
        private static HashSet<GameItem> StoreItems()
        {
            var set = new HashSet<GameItem>();
            try
            {
                foreach (var node in GraphUtils.GetStoreSpillChain())
                    if (node is GameInventory inv && inv.childItems != null)
                        foreach (var it in inv.childItems) if (it != null) set.Add(it);
            }
            catch { }
            return set;
        }
    }
}
