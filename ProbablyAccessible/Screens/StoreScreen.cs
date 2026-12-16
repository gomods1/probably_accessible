using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Game;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Patches;
using ProbablyAccessible.Speech;
using UnityEngine;

namespace ProbablyAccessible.Screens
{
    /// <summary>
    /// The store: what needs an answer first (dialogue choices, the item in hand), then whatever the player opened
    /// (newest first), then the counter with the client, the store's objects, and the player's own storage.
    /// </summary>
    internal sealed class StoreScreen : NavScreen
    {
        public override string Key => "store";
        public override string Name
        {
            get
            {
                // Outside at night the screen is the place you went to.
                try
                {
                    var loc = MapUIManager.Instance != null ? MapUIManager.Instance.Current : null;
                    if (loc != null) return TextClean.Clean(loc.GetTitle());
                }
                catch { }
                return Loc.T("scr_store");
            }
        }
        public override float RefreshInterval => 0.3f;

        public StoreScreen()
        {
            Navigator.AutoFocus.Add("choices");
            Navigator.AutoFocus.Add("panel");
            Navigator.AutoFocus.Add("win");
            Navigator.AutoFocus.Add("holding");
            Navigator.StayPut = Tablet.StayPut;
        }

        public override bool IsActive()
        {
            var e = EmporiumEntry.Instance;
            if (e == null || !e.isActiveAndEnabled || !PlayerStore.HasInstance) return false;
            return true;
        }

        public override string Message()
        {
            var parts = new List<string>();
            foreach (var l in StatusReport.Lines()) parts.Add(l);
            return string.Join(". ", parts.ToArray());
        }

        public override void OnEnter() { Holding.Cancel(false); _place = PlaceKey(); _reentering = false; }

        // Travelling to or from a night location: the store screen stays, the place changes under it. Until the screen
        // is entered again at the new place, what changes meanwhile (the location panel closing) is not spoken.
        public override bool Busy => _reentering || (MapUIManager.Instance != null && MapUIManager.Instance.IsInTransit);

        private static string _place;
        private static bool _reentering;

        private static string PlaceKey()
        {
            var m = MapUIManager.Instance;
            if (m == null || !m.isOutside) return "store";
            return m.Current != null ? m.Current.Id : "outside";
        }

        /// <summary>Back home (or at another place) without leaving this screen: announce where you are now.</summary>
        private static void WatchPlace()
        {
            if (MapUIManager.Instance != null && MapUIManager.Instance.IsInTransit) return;
            string now = PlaceKey();
            if (_place != null && now != _place)
            {
                _reentering = true;
                Later.Run(0.05f, () =>
                {
                    if (Navigator.Current is StoreScreen) Navigator.Reenter();
                    _reentering = false; // also when another screen (an overlay) was in front: never stay busy
                });
            }
            _place = now;
        }
        public override void OnExit() => Holding.Cancel(false);

        public static void FocusContainer(PixelWindow w)
        {
            if (w == null) return;
            Navigator.FocusSection("win:" + w.GetHashCode());
        }

        public override void Build(List<NavSection> sections)
        {
            WatchPlace();
            DialogueSections(sections);
            Hints.Section(sections);

            if (Holding.Active)
            {
                var h = new NavSection("holding", () => Loc.T(Holding.Use ? "sec_using" : "sec_holding", Items.Name(Holding.Item)));
                h.Add(new NavItem { Key = "hold:cancel", Label = () => Loc.T("hold_cancel"), Activate = () => Holding.Cancel() });
                h.Add(new NavItem { Key = "hold:item", Label = () => Items.Summary(Holding.Item), Details = () => Items.Details(Holding.Item), IsText = true });
                h.Back = () => Holding.Cancel();
                sections.Add(h);
            }

            foreach (var p in Panels.All())
            {
                var open = p;
                var sec = new NavSection(open.Key, open.Title) { EmptyText = Loc.T("panel_empty") };
                try { open.Fill(sec); }
                catch (System.Exception ex) { RateLimited.Warn("fill:" + open.Key, "Panel fill failed: " + ex.Message); }
                sec.Back = () =>
                {
                    // The panel of a place outside holds the only way home: the game never closes it, and neither does Backspace.
                    if (open.Target is GameObject place && OutsidePanels.IsPlacePanel(place)) { OutsidePanels.FocusReturn(sec); return; }
                    string t = open.Title(); open.Close?.Invoke(); SpeechOut.Focus(Loc.T("panel_closed", t));
                };
                if (sec.Items.Count == 0 && !(open.Target is PixelWindow)) continue; // a dimmer or backing image, nothing to read
                sections.Add(sec);
                // A paper panel reused for the next document (a second note opened while one is shown): the game swaps
                // the text in place, so the panel never "opens". A new title means a new document: focus and read it.
                string title = null;
                try { title = open.Title(); } catch { }
                // The tablet keeps its title while the customer changes their mind (Lou's gift after her talk, a gun
                // buyer asking for a melee weapon): its header (Buying, Barter Offer...) says the new mode.
                try { if (title != null && open.Target is GameObject tg && Tablet.IsNego(tg)) title += "\n" + (sec.Intro?.Invoke() ?? ""); } catch { }
                if (title != null)
                {
                    if (_titles.TryGetValue(open.Key, out var was) && was != title && !(Tablet.JustMoved && open.Target is GameObject tab && Tablet.IsNego(tab)))
                    {
                        string k = open.Key;
                        Later.Run(0.05f, () => Navigator.FocusSection(k));
                    }
                    _titles[open.Key] = title;
                }
            }
            // Forget panels that closed, so reopening one is not taken for a swap.
            var live = new HashSet<string>();
            foreach (var s0 in sections) live.Add(s0.Key);
            foreach (var k in new List<string>(_titles.Keys)) if (!live.Contains(k)) _titles.Remove(k);

            GatherAids();
            CounterSections(sections);
            GoodsSection(sections, "buyer", "sec_buyer", Settings.ListBuyerGoods ? _buyer : null, "by/", Loc.T("xh_buyer_none"));
            GoodsSection(sections, "flagged", "sec_flagged", Settings.ListFlagged ? _flagged : null, "fl/");

            var objs = new NavSection("objects", () => Loc.T("sec_store_objects"));
            foreach (var o in StoreObjects.All()) objs.Add(StoreObjects.Item(o));
            if (objs.Items.Count > 0) sections.Add(objs); // none while outside

            // Fixtures that are items in their own slots: the dossier, trash can, drain, faucet, cassette player, vending machines.
            var fx = new NavSection("fixtures", () => Loc.T("sec_fixtures"));
            if (!(MapUIManager.Instance != null && MapUIManager.Instance.isOutside))
            {
                var e = EmporiumEntry.Instance;
                // The faucet is hidden until a tap upgrade from Wild's network is bought (EmporiumEntry hides its window).
                var faucet = EmporiumEntry.IsWaterTapUnlocked() ? e.faucetElement : null;
                foreach (var slot in new GameInventory[] { e.docInvElement, e.cassettePlayerElement, e.trashInvElement, faucet, e.drainInvElement, e.vendingMachineElement, e.vendingFountainElement })
                    if (slot?.childItems != null)
                        foreach (var it in slot.childItems) if (it != null) fx.Add(ItemNav.Make(it, "fx/"));
            }
            if (fx.Items.Count > 0) sections.Add(fx);

            foreach (var place in Items.StorePlaces())
            {
                var e = EmporiumEntry.Instance;
                if (place.Node == (GraphNodeStorage)e.backInvinvElement || place.Node == (GraphNodeStorage)e.frontInvinvElement) continue;
                if (place.Window == null) continue; // a move target only (the dossier): its contents show when it is opened
                var pl = place;
                var sec = new NavSection("place:" + pl.Name, () => pl.Name + FlagCount(pl.Node as GameInventory)) { EmptyText = Loc.T("place_empty") };
                if (Holding.Active && !Holding.Use) { sec.Add(ItemNav.PutHere(pl.Node, sec.Key + "/", pl.Name)); sec.Add(PutAtNav.Make(pl.Node, sec.Key + "/")); }
                if (pl.Holder != null && !(Holding.Active && Holding.Item == pl.Holder)) sec.Add(ItemNav.Make(pl.Holder, sec.Key + "/holder/"));
                if (pl.Node is GameInventory inv) PixelWalk.CollectInventory(inv, sec, sec.Key + "/");
                if (!Holding.Active && pl.Node is GameGridInventory grid) sec.Add(SortNav.Make(grid, sec.Key + "/", pl.Name));
                sections.Add(sec);
            }
        }

        // ---------------------------------------------------------------- dialogue

        /// <summary>The two conversations the game runs: at the counter (DialogUIManager) and on the phone (DialoguePhoneUIManager).</summary>
        private sealed class Talk
        {
            public Dialogue Current;
            public bool IsChoice;
            public bool Active;
            public List<DialogChoiceBubble> Bubbles;
            public System.Action<int> Select;
            public System.Action Advance;
            public string Prefix;
        }

        private static Talk CounterTalk()
        {
            var d = DialogUIManager.Instance;
            if (d == null || d.currentDialog == null) return null;
            return new Talk
            {
                Current = d.currentDialog, IsChoice = d.IsChoice(), Active = d.isConversationActiveFlag > 0 || DialogueText.Typing(),
                Bubbles = d.dialogChoiceBubbles, Select = i => DialogUIManager.Instance.SelectChoice(i), Advance = () => DialogUIManager.Instance.OnAdvancePressed(), Prefix = "",
            };
        }

        private static Talk PhoneTalk()
        {
            var d = DialoguePhoneUIManager.Instance;
            if (d == null || d.currentDialog == null || !PhonePanel.Open) return null;
            return new Talk
            {
                Current = d.currentDialog, IsChoice = d.IsChoice(), Active = true,
                Bubbles = d.dialogChoiceBubbles, Select = i => DialoguePhoneUIManager.Instance.SelectChoice(i), Advance = () => DialoguePhoneUIManager.Instance.OnAdvancePressed(), Prefix = "phone",
            };
        }

        internal static void DialogueSections(List<NavSection> sections)
        {
            TalkSections(PhoneTalk(), sections);
            TalkSections(CounterTalk(), sections);
        }

        private static void TalkSections(Talk t, List<NavSection> sections)
        {
            if (t == null) return;
            if (t.IsChoice)
            {
                var dlg = t.Current;
                // Choices appear once the game shows their bubbles.
                bool shown = false;
                for (int i = 0; i < dlg.choices.Count && i < t.Bubbles.Count; i++) if (t.Bubbles[i].gameObject.activeInHierarchy) shown = true;
                if (!shown) return;
                var sec = new NavSection("choices:" + t.Prefix + dlg.GetHashCode(), () => Loc.T("sec_choices"));
                sec.Intro = () => DialogueText.LastLine;
                for (int i = 0; i < dlg.choices.Count && i < t.Bubbles.Count; i++)
                {
                    int idx = i;
                    sec.Add(new NavItem
                    {
                        Key = "choice:" + i,
                        Label = () =>
                        {
                            string s = TextClean.Clean(dlg.choices[idx].Item2 != null ? dlg.choices[idx].Item2.plainText : t.Bubbles[idx].TMP.text);
                            // The game draws answers as "[Pay Rent (200)]"; the brackets only mark it as an answer.
                            if (s != null && s.Length > 2 && s[0] == '[' && s[s.Length - 1] == ']' && s.IndexOf('[', 1) < 0)
                                s = s.Substring(1, s.Length - 2).Trim();
                            if (!dlg.IsChoiceEnabledAt(idx)) s += ", " + Loc.T("state_unavailable");
                            return s;
                        },
                        Details = () =>
                        {
                            var l = new List<string>();
                            var item = dlg.choices[idx].Item1;
                            if (item != null) { l.Add(Items.Summary(item)); l.AddRange(Items.Details(item)); }
                            return l;
                        },
                        Activate = () =>
                        {
                            if (!dlg.IsChoiceEnabledAt(idx)) { SpeechOut.Focus(Loc.T("state_unavailable")); return; }
                            t.Select(idx);
                        },
                    });
                }
                sections.Add(sec);
                return;
            }
            if (t.Active)
            {
                var sec = new NavSection("dialogue" + t.Prefix, () => Loc.T(t.Prefix == "phone" ? "sec_phone_call" : "sec_dialogue"));
                sec.Add(new NavItem { Key = "line", Label = () => DialogueText.LastLine ?? "", Activate = t.Advance });
                sec.Add(new NavItem { Key = "advance", Label = () => Loc.T(DialogueText.Typing() ? "dlg_skip" : "dlg_continue"), Activate = t.Advance });
                sections.Add(sec);
            }
        }

        // ---------------------------------------------------------------- counter

        private static readonly Dictionary<string, string> _titles = new Dictionary<string, string>();

        // ---------------------------------------------------------------- extra help (opt-in, see ExtraHelpScreen)

        // _buyer is null when there is no list to give (nobody buying, or someone who buys anything), empty when nothing fits.
        private static List<GameItem> _flagged = new List<GameItem>(), _buyer;
        private static readonly Dictionary<GameInventory, int> _flagCounts = new Dictionary<GameInventory, int>();
        private static float _aidsAt = -10f;

        /// <summary>
        /// What the optional aids list, at most once a second and only while one is on: owned items whose tooltip says
        /// stolen or contraband (worst first), how many of them each place holds, and what the customer at the counter
        /// would buy (the game's own test). Nothing inside a box still closed to the player is ever named or counted.
        /// </summary>
        private static void GatherAids()
        {
            if (UnityEngine.Time.unscaledTime - _aidsAt < 1f) return;
            _aidsAt = UnityEngine.Time.unscaledTime;
            var flagged = new List<GameItem>();
            List<GameItem> buyer = null;
            _flagCounts.Clear();
            bool flags = Settings.ListFlagged || Settings.CountFlagged;
            bool outside = MapUIManager.Instance != null && MapUIManager.Instance.isOutside;
            try
            {
                var client = Settings.ListBuyerGoods && !outside ? Buyer() : null;
                if (client != null) buyer = new List<GameItem>();
                if (!outside && (flags || client != null))
                    foreach (var it in EmporiumEntry.Instance.GetAllOwnedItems(false, false))
                    {
                        if (it == null) continue;
                        var place = Items.RootPlace(it, out bool hidden);
                        if (hidden) continue;
                        if (flags && (StolenHelper.IsStolenItem(it) || ContrabandHelper.GetContrabandLevelInInt(it) > 0))
                        {
                            flagged.Add(it);
                            if (place != null) { _flagCounts.TryGetValue(place, out int n); _flagCounts[place] = n + 1; }
                        }
                        if (client != null && client.IsClientBuyingThisItem(it)) buyer.Add(it);
                    }
                flagged.Sort((a, b) =>
                {
                    int c = ContrabandHelper.GetContrabandLevelInInt(b).CompareTo(ContrabandHelper.GetContrabandLevelInInt(a));
                    return c != 0 ? c : StolenHelper.GetFoundChance(b).CompareTo(StolenHelper.GetFoundChance(a));
                });
            }
            catch (System.Exception ex) { RateLimited.Warn("aids", "Extra help failed: " + ex.Message); }
            _flagged = flagged;
            _buyer = buyer;
        }

        /// <summary>The customer at the counter, if they buy particular things (one who buys anything needs no list).</summary>
        private static StoreClient Buyer()
        {
            var c = PlayerStore.Instance?.currentClientInstance?.GetClientBlueprint();
            if (c == null || c.isBusinessComplete || NegociationUIManager.IsTradeLocked()) return null;
            if (c.clientIntent != StoreClient.ClientIntent.BUY && c.clientIntent != StoreClient.ClientIntent.SELLNBUY) return null;
            if (c.clientBuyingTagList.Count == 0 && c.clientBuyingIdList.Count == 0 && c.willAcceptItemPreference == null) return null; // done buying
            return c.clientBuyingTagList.Contains("ALL_TYPE") || c.clientBuyingTagList.Contains("ALL_TYPE_EXCEPT_CONTRABAND") ? null : c;
        }

        private static string FlagCount(GameInventory place)
            => Settings.CountFlagged && place != null && _flagCounts.TryGetValue(place, out int n) ? ", " + Loc.T("xh_count", n) : "";

        private static void GoodsSection(List<NavSection> sections, string key, string title, List<GameItem> goods, string kp, string none = null)
        {
            if (goods == null || (goods.Count == 0 && none == null)) return;
            var sec = new NavSection(key, () => Loc.T(title)) { EmptyText = none };
            foreach (var it in goods)
            {
                var item = ItemNav.Make(it, kp);
                var baseLabel = item.Label;
                var gi = it;
                item.Label = () =>
                {
                    string w = Items.Where(gi);
                    return baseLabel() + (string.IsNullOrEmpty(w) ? "" : ", " + Loc.T("item_in", w));
                };
                sec.Add(item);
            }
            sections.Add(sec);
        }

        private static void CounterSections(List<NavSection> sections)
        {
            var e = EmporiumEntry.Instance;
            var ps = PlayerStore.Instance;
            bool outside = MapUIManager.Instance != null && MapUIManager.Instance.isOutside;
            // Outside, only a place that trades over the counters (Dr. Jackson) shows them.
            var place = outside ? MapUIManager.Instance.Current : null;
            if (outside && (place == null || !place.ShowsStoreCounters)) return;

            var client = new NavSection("counter_front", () => place != null ? Loc.T("sec_place_stock", TextClean.Clean(place.GetTitle())) : Loc.T("sec_client_side") + FlagCount(e.frontInvinvElement));
            if (ps.currentClientInstance != null) client.Intro = () =>
            {
                string g = Items.GoodsSummary();
                string c = StatusReport.Client(false) ?? "";
                if (g == null) return c;
                c = c.TrimEnd();
                bool ends = c.Length > 0 && ".!?。！？".IndexOf(c[c.Length - 1]) >= 0;
                return c + (ends || c.Length == 0 ? " " : ". ") + g;
            };
            if (Holding.Active && !Holding.Use) { client.Add(ItemNav.PutHere(e.frontInvinvElement, "cf/", Loc.T("place_front_counter"))); client.Add(PutAtNav.Make(e.frontInvinvElement, "cf/")); }
            PixelWalk.CollectInventory(e.frontInvinvElement, client, "cf/");
            client.EmptyText = ps.currentClientInstance != null ? Loc.T("counter_front_empty") : Loc.T("hud_no_client");
            sections.Add(client);

            var mine = new NavSection("counter_back", () => Loc.T("sec_your_side") + FlagCount(e.backInvinvElement)) { EmptyText = Loc.T("counter_back_empty") };
            if (Holding.Active && !Holding.Use) { mine.Add(ItemNav.PutHere(e.backInvinvElement, "cb/", Loc.T("place_back_counter"))); mine.Add(PutAtNav.Make(e.backInvinvElement, "cb/")); }
            PixelWalk.CollectInventory(e.backInvinvElement, mine, "cb/");
            sections.Add(mine);
        }

        // ---------------------------------------------------------------- keys

        public override bool HandleKeys()
        {
            if (Holding.Active && Keys.Down(KeyCode.Escape)) { Holding.Cancel(); return true; }
            if (PhonePanel.HandleKeys()) return true;
            if (ItemKeys.HandleKeys()) return true;
            return StatusReport.HandleKeys();
        }

        public override bool Back()
        {
            if (Holding.Active) { Holding.Cancel(); return true; }
            return false;
        }

        public override List<string> HelpLines()
        {
            var l = new List<string>();
            if (PhonePanel.Focused()) l.Add(Loc.T("help_phone"));
            l.Add(Loc.T("help_store"));
            l.Add(Loc.T("help_store_hud"));
            l.Add(Loc.T("help_store_trade"));
            l.Add(Loc.T("help_store_moves"));
            l.Add(Loc.T("help_store_hold"));
            l.Add(Loc.T("help_store_game"));
            return l;
        }
    }
}
