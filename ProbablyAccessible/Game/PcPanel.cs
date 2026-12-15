using System;
using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Patches;
using ProbablyAccessible.Speech;
using UnityEngine;
using UnityEngine.UI;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// The computer's marketplace requests (PCUIManager, CanvasPaperUI/_MarketplaceRquestPC). One item per request
    /// with what the row shows plus how many matching copies you own; its details say which copies a delivery would
    /// take (the same pick as StoreRequest.FillRequest, without touching anything) and what that risks. Enter delivers
    /// through the row's own button method. New and expired requests are announced once the morning report is closed.
    /// </summary>
    internal static class PcPanel
    {
        public static void Install()
        {
            Panels.Titlers.Add(go => Is(go) ? Loc.T("panel_pc") : null);
            Panels.Readers.Add(Read);
            Panels.Closers.Add(go =>
            {
                if (!Is(go)) return false;
                PCUIManager.Instance.HideUI();
                return true;
            });
            PatchAll.Hook(typeof(StoreRequest), "ActivateRequest", typeof(PcPanel), prefix: nameof(ActivatePre), postfix: nameof(ActivatePost));
            PatchAll.Hook(typeof(StoreStation), "HandleStoreRequests", typeof(PcPanel), prefix: nameof(ExpirePre), postfix: nameof(ExpirePost));
        }

        private static bool Is(GameObject go)
        {
            try { return PCUIManager.Instance != null && go == PCUIManager.Instance.panel; }
            catch { return false; }
        }

        private static List<StoreRequest> Requests => PlayerStore.HasInstance ? PlayerStore.Instance.storeRequests : null;

        private static bool Read(GameObject go, NavSection sec)
        {
            if (!Is(go)) return false;
            string kp = sec.Key + "/";
            sec.Intro = () =>
            {
                int n = Requests?.Count ?? 0;
                return n == 0 ? null : Loc.N("pc_count", n);
            };
            var list = Requests;
            var keys = new HashSet<string>();
            for (int i = 0; list != null && i < list.Count; i++)
            {
                var r = list[i];
                if (r == null) continue;
                // Keyed by the request's game id: the rows are destroyed and rebuilt on every change.
                string key = kp + "req:" + r.id;
                if (!keys.Add(key)) key += "#" + i;
                sec.Add(new NavItem
                {
                    Key = key,
                    Label = () => Label(r),
                    Details = () => Details(r),
                    Activate = () => Deliver(r),
                    Target = r,
                });
            }
            if (list == null || list.Count == 0)
                sec.Add(new NavItem { Key = kp + "none", Label = () => Loc.T("pc_none"), IsText = true });
            sec.Add(new NavItem
            {
                Key = kp + "close",
                Label = () => Loc.T("ui_close"),
                Activate = () =>
                {
                    PCUIManager.Instance.HideUI();
                    SpeechOut.Focus(Loc.T("panel_closed", Loc.T("panel_pc")));
                },
            });
            return true;
        }

        // ---------------------------------------------------------------- what the row shows (StoreRequestElement.Init)

        private static string Mech(string key, params object[] args)
        {
            try { return TextClean.Clean(LocHelper.GetLocalizedMechanic(key, args)); }
            catch { return ""; }
        }

        private static string ItemName(StoreRequest r)
        {
            try { return TextClean.Clean(r.useCustomItemName ? r.requestedItem : GeneralHelper.GetDisplayNameFromID(r.requiredItem)); }
            catch { return r.requiredItem ?? ""; }
        }

        private static string Faction(StoreRequest r)
        {
            try { return TextClean.Clean(StoreReputation.GetFactionNameByID(r.factionId)); }
            catch { return ""; }
        }

        private static string Reward(StoreRequest r)
        {
            // The game's lines are bullets ("\n- 200 Credits"): read them as a comma list.
            var parts = new List<string>();
            void Add(string raw)
            {
                foreach (var l in TextClean.Lines(raw))
                {
                    string t = l.Trim(); // TextClean.Lines dropped the bullet (and kept a minus sign)
                    if (t.Length > 0) parts.Add(t);
                }
            }
            try
            {
                if (r.creditReward != 0) Add(LocHelper.GetLocalizedMechanic("mech_request_reward_credits", r.creditReward));
                if (r.reputationReward != 0) Add(LocHelper.GetLocalizedMechanic("mech_request_reward_rep", r.reputationReward, r.GetFactionDisplayName()));
            }
            catch { }
            return string.Join(", ", parts.ToArray());
        }

        private static string Duration(StoreRequest r)
            => Mech(r.duration == 1 ? "mech_request_duration_1" : "mech_request_duration_n", r.duration);

        private static string Label(StoreRequest r)
        {
            var parts = new List<string>();
            void Add(string s) { if (!string.IsNullOrEmpty(s)) parts.Add(s); }
            Add(TextClean.Clean(r.title));
            Add(Loc.T("req_what", r.requiredItemCount + " " + ItemName(r), Mech("mech_request_from", r.requesterName), Faction(r)));
            Add(Loc.T("req_have", Owned(r), r.requiredItemCount));
            string reward = Reward(r);
            if (!string.IsNullOrEmpty(reward)) Add(Loc.T("req_reward", reward));
            Add(Duration(r));
            return string.Join(". ", parts.ToArray());
        }

        // ---------------------------------------------------------------- copies

        private static List<GameItem> AllOwned()
        {
            try { return EmporiumEntry.Instance.GetAllOwnedItems(); }
            catch { return new List<GameItem>(); }
        }

        private static int Owned(StoreRequest r)
        {
            int n = 0;
            foreach (var it in AllOwned())
                if (it != null && r.CanThisItemFillRequest(it)) n++;
            return n;
        }

        /// <summary>The copies FillRequest would destroy: walking the owned items from the end, the first ones that qualify.</summary>
        private static List<GameItem> Pick(StoreRequest r, List<GameItem> all)
        {
            var pick = new List<GameItem>();
            for (int i = all.Count - 1; i >= 0 && pick.Count < r.requiredItemCount; i--)
                if (all[i] != null && r.CanThisItemFillRequest(all[i])) pick.Add(all[i]);
            return pick;
        }

        private static bool Under(GameItem it, GraphNodeStorage place)
        {
            try { return place != null && GraphUtils.FindParentEquals(it, place); }
            catch { return false; }
        }

        private static string WhereOf(GameItem it)
        {
            string w = Items.Where(it);
            if (!string.IsNullOrEmpty(w)) return w;
            var e = EmporiumEntry.Instance;
            if (e == null) return "";
            if (Under(it, e.hiddenElement)) return Loc.T("place_hidden");
            if (Under(it, e.afterhourInventory)) return Loc.T("place_ground");
            return "";
        }

        private static bool Stolen(GameItem it)
        {
            if (StolenHelper.IsStolenItem(it)) return true;
            // CheckDeliveredItem also books the stolen things inside it, unless they sit behind a lock.
            try
            {
                foreach (var c in it.FindAllChildItems())
                    if (c != null && !c.IsTag("ITEM_BEHIND_LOCK_TAG") && StolenHelper.IsStolenItem(c)) return true;
            }
            catch { }
            return false;
        }

        /// <summary>
        /// VendingMachineHelper.IsMislabelled, limited to the labels the player knows are false: the item tooltip
        /// marks a label red only once the feature is discovered (LabelerHelper.HandleLine). An undiscovered false
        /// label stays hidden, as it is for a sighted player.
        /// </summary>
        private static bool KnownMislabel(GameItem it)
        {
            List<GameItem> list;
            try { list = it.FindAllChildItems(); } catch { list = new List<GameItem>(); }
            list.Add(it);
            foreach (var x in list)
            {
                if (x?.itemFeatures == null) continue;
                foreach (var f in x.itemFeatures)
                {
                    try
                    {
                        if (f == null || f.isDisabled || f.IsExposed() || !f.IsFeatureDiscovered() || f.IsFeatureMatch()) continue;
                        if (f.useCondition && f.IsRealFeatureCheaper()) return true;
                        if (!f.useCondition && f.isExposable && !f.IsRealFeatureCheaper()) return true;
                    }
                    catch { }
                }
            }
            return false;
        }

        private static List<string> Details(StoreRequest r)
        {
            var d = new List<string>();
            string desc = TextClean.Clean(r.description);
            if (!string.IsNullOrEmpty(desc)) d.Add(desc);
            var all = AllOwned();
            int owned = 0, blocked = 0;
            foreach (var it in all)
            {
                if (it == null) continue;
                if (r.CanThisItemFillRequest(it)) owned++;
                else if (it.identifier != null && it.identifier.Equals(r.requiredItem)) blocked++;
            }
            // Every matching item you own, with what its tooltip shows (stolen heat, a label your checks contradict)
            // and where it is. Which copies the game hands over, and how the buyer takes it, are not shown before.
            var matching = new List<GameItem>();
            foreach (var it in all) if (it != null && r.CanThisItemFillRequest(it)) matching.Add(it);
            if (matching.Count > 0)
            {
                d.Add(Loc.T("req_matching"));
                foreach (var it in matching)
                {
                    string w = WhereOf(it);
                    string line = Items.Summary(it);
                    if (KnownMislabel(it)) line += ", " + Loc.T("req_fact_mislabel");
                    d.Add(line + (string.IsNullOrEmpty(w) ? "" : ". " + Loc.T("item_location", w)));
                }
            }
            if (owned < r.requiredItemCount) d.Add(Loc.T("req_not_enough", owned, r.requiredItemCount, ItemName(r)));
            if (blocked > 0) d.Add(Loc.N("req_blocked", blocked));
            return d;
        }

        // ---------------------------------------------------------------- delivering

        private static StoreRequestElement ElementOf(StoreRequest r)
        {
            var m = PCUIManager.Instance;
            if (m == null || m.storeRequestElements == null) return null;
            foreach (var e in m.storeRequestElements)
                if (e != null && e.storeRequest == r) return e;
            return null;
        }

        private static void Deliver(StoreRequest r)
        {
            try
            {
                var list = Requests;
                if (list == null || !list.Contains(r)) { SpeechOut.Focus(Loc.T("req_gone")); Navigator.RefreshSoon(); return; }
                // Never call the game's delivery without enough copies: FillRequest would destroy the ones it finds
                // and pay nothing. The row's button can also be stale (its interactable state is set when drawn).
                if (!r.CanFillRequest()) { SpeechOut.Focus(Loc.T("req_not_enough", Owned(r), r.requiredItemCount, ItemName(r))); return; }
                var el = ElementOf(r);
                if (el == null) { PCUIManager.Instance.OnChange(); el = ElementOf(r); }
                if (el == null) { SpeechOut.Focus(Loc.T("state_unavailable")); return; }
                string item = ItemName(r), faction = Faction(r);
                int n = r.requiredItemCount, credits = r.creditReward, rep = r.reputationReward;
                el.OnClick();
                Navigator.RefreshSoon();
                if (Requests != null && Requests.Contains(r)) { SpeechOut.Focus(Loc.T("req_failed")); return; }
                StatusReport.Absorb();
                var gains = new List<string>();
                if (credits != 0) gains.Add(Loc.T("req_gain_credits", credits));
                if (rep != 0) gains.Add(Loc.T("req_gain_rep", rep, faction));
                string msg = Loc.T("req_delivered", n, item);
                if (gains.Count > 0) msg += " " + string.Join(", ", gains.ToArray()) + ".";
                SpeechOut.Event(msg);
            }
            catch (Exception ex) { RateLimited.Warn("pc.deliver", "Request delivery failed: " + ex.Message); }
        }

        // ---------------------------------------------------------------- the PC on the store wall

        /// <summary>
        /// What the PC object shows (StorePC.SetState): a letter while requests are pending, a dot while a new one is
        /// unseen. For StoreObjects.Extra: <c>case StorePC pc: return PcPanel.ObjectState(pc);</c>
        /// </summary>
        public static string ObjectState(StorePC pc)
        {
            try
            {
                if (pc == null) return null;
                bool dot = pc.dot != null && pc.dot.activeSelf;
                bool letter = pc.letter != null && pc.letter.activeSelf;
                int n = Requests?.Count ?? 0;
                string count = n > 0 && (letter || dot) ? Loc.N("pc_count", n) : null;
                if (dot) return count != null ? Loc.T("pc_new") + ", " + count : Loc.T("pc_new");
                return count;
            }
            catch { return null; }
        }

        // ---------------------------------------------------------------- new and expired requests

        // Set while StoreStation.HandleStoreRequests runs (each morning): its new requests are said after the expired ones.
        private static List<string> _newThisMorning;
        private static int _morningFrame = -1;

        private static void ActivatePre(StoreRequest storeRequest, out bool __state)
        {
            __state = true;
            try { __state = storeRequest == null || Requests == null || Requests.Contains(storeRequest); }
            catch { }
        }

        private static void ActivatePost(StoreRequest storeRequest, bool __state)
        {
            try
            {
                if (__state || storeRequest == null || Requests == null || !Requests.Contains(storeRequest)) return;
                string msg = Loc.T("req_new", TextClean.Clean(storeRequest.title));
                if (_newThisMorning != null && Time.frameCount == _morningFrame) _newThisMorning.Add(msg);
                else PanelKit.SayWhenSettled(msg);
            }
            catch (Exception ex) { RateLimited.Warn("pc.new", "New request report failed: " + ex.Message); }
        }

        private static void ExpirePre(out List<StoreRequest> __state)
        {
            __state = null;
            try
            {
                __state = Requests != null ? new List<StoreRequest>(Requests) : null;
                _newThisMorning = new List<string>();
                _morningFrame = Time.frameCount;
            }
            catch { }
        }

        private static void ExpirePost(List<StoreRequest> __state)
        {
            var fresh = _newThisMorning;
            _newThisMorning = null;
            try
            {
                if (__state != null && Requests != null)
                    foreach (var r in __state)
                        if (r != null && !Requests.Contains(r)) PanelKit.SayWhenSettled(Loc.T("req_expired", TextClean.Clean(r.title)));
                if (fresh != null) foreach (var m in fresh) PanelKit.SayWhenSettled(m);
            }
            catch (Exception ex) { RateLimited.Warn("pc.expired", "Expired request report failed: " + ex.Message); }
        }
    }

    /// <summary>Small helpers shared by the money panels (PC requests, commissary, exchange).</summary>
    internal static class PanelKit
    {
        /// <summary>The button under <paramref name="root"/> whose prefab-wired onClick calls <paramref name="method"/>.</summary>
        public static Button FindButton(GameObject root, string method)
        {
            if (root == null) return null;
            foreach (var b in root.GetComponentsInChildren<Button>(true))
            {
                if (b == null) continue;
                int n = b.onClick.GetPersistentEventCount();
                for (int i = 0; i < n; i++)
                    if (b.onClick.GetPersistentMethodName(i) == method) return b;
            }
            return null;
        }

        private static readonly List<string> Held = new List<string>();
        private static float _heldSince;
        private const string HeldKey = "panelkit.held";

        /// <summary>
        /// News that happens during the night-to-morning blackscreen (new and expired requests, goods left by the
        /// Exchange): queued and said as events once the blackscreen and the morning report are gone, so it does not
        /// talk over the report. Outside that sequence it is said half a second later.
        /// </summary>
        public static void SayWhenSettled(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (Held.Count == 0) _heldSince = Time.unscaledTime;
            Held.Add(text);
            Later.Run(0.5f, Flush, HeldKey);
        }

        private static void Flush()
        {
            if (Held.Count == 0) return;
            if (Busy() && Time.unscaledTime - _heldSince < 300f) { Later.Run(0.5f, Flush, HeldKey); return; }
            var list = new List<string>(Held);
            Held.Clear();
            foreach (var s in list) SpeechOut.Event(s, Settings.ReadNotifications);
        }

        private static bool Busy()
        {
            try
            {
                var ui = StoreUIManager.Instance;
                if (ui != null && ui.blackscreen != null && ui.blackscreen.gameObject.activeInHierarchy) return true;
                var sod = StartOfDayUIManager.Instance;
                if (sod != null && sod.UIPanel != null && sod.UIPanel.activeInHierarchy) return true;
                // The morning report opens the calendar on its nightly report tab (StartOfDayUIManager.ShowMorningReport).
                var cal = AdvCalendarUIManager.Instance;
                if (cal != null && cal.UIPanel != null && cal.UIPanel.activeInHierarchy) return true;
            }
            catch { }
            return false;
        }
    }
}
