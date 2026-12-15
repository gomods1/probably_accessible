using System;
using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Patches;
using ProbablyAccessible.Speech;
using UnityEngine;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// The Underground Exchange directive (ExchangeUIManager, CanvasPaperUI/_ExchangePanel). The paper's own texts are
    /// read as usual; each offer, which the paper draws as item icons, becomes one item after its section heading
    /// ("gives -> gets", from ExchangeList), marked ready when the trash can holds its payment now. Then whether the
    /// exchange runs tonight, and Close. The goods it leaves in the trash can are announced in the morning.
    /// </summary>
    internal static class ExchangePanel
    {
        public static void Install()
        {
            Panels.Readers.Add(Read);
            Panels.Closers.Add(go =>
            {
                if (!Is(go)) return false;
                ExchangeUIManager.Instance.ClosePanel();
                return true;
            });
            PatchAll.Hook(typeof(ExchangeManager), "TransferBuffer", typeof(ExchangePanel), prefix: nameof(TransferPre));
        }

        private static bool Is(GameObject go)
        {
            try { return ExchangeUIManager.Instance != null && go == ExchangeUIManager.Instance.panel; }
            catch { return false; }
        }

        private static ExchangeManager Em => PlayerStore.HasInstance ? PlayerStore.Instance.exchangeManager : null;

        private static bool Read(GameObject go, NavSection sec)
        {
            if (!Is(go)) return false;
            string kp = sec.Key + "/";
            var close = PanelKit.FindButton(go, "ClosePanel");
            var promo = ExchangeUIManager.Instance.promotionalSection;
            // The offers' own texts ("Any Condition (x3)", "New", "Once Per Night") mean little without their icons:
            // the offer items below replace them.
            Func<GameObject, bool> skip = g => g.GetComponent<ExchangeElement>() != null || (close != null && g == close.gameObject);
            bool std = false, pro = false;
            foreach (Transform child in go.transform)
            {
                var c = child.gameObject;
                if (close != null && c == close.gameObject) continue;
                UiWalk.Collect(c, sec, true, skip, kp);
                if (c.GetComponentInChildren<ExchangeElement>(true) == null) continue;
                bool isPromo = promo != null && promo.transform.IsChildOf(child);
                if (isPromo && !pro) { AddBarters(sec, kp, true); pro = true; }
                else if (!isPromo && !std) { AddBarters(sec, kp, false); std = true; }
            }
            if (!std) AddBarters(sec, kp, false);
            if (!pro) AddBarters(sec, kp, true);

            // The paper's heading is the section's name.
            string head = Panels.PanelTitle(go);
            sec.Items.RemoveAll(i => i.IsText && i.Target is GameObject && i.SafeLabel() == head);

            sec.Add(new NavItem
            {
                Key = kp + "status",
                Label = Status,
                Details = () => new List<string> { Loc.T("ex_how") },
                IsText = true,
            });
            sec.Add(new NavItem
            {
                Key = kp + "close",
                Label = () => Loc.T("ui_close"),
                Activate = () =>
                {
                    ExchangeUIManager.Instance.ClosePanel();
                    SpeechOut.Focus(Loc.T("panel_closed", head));
                },
            });
            return true;
        }

        // ---------------------------------------------------------------- offers

        private static void AddBarters(NavSection sec, string kp, bool promo)
        {
            var em = Em;
            var list = em == null ? null : promo ? em.promotionalBarter : em.activeBarter;
            if (list == null) return;
            foreach (var b in list)
            {
                if (b == null) continue;
                // The paper shows only this week's promotional offers (ExchangeUIManager.OpenPanel).
                if (promo && (em.activePromotionalBarterIds == null || !em.activePromotionalBarterIds.Contains(b.identifier))) continue;
                var barter = b;
                sec.Add(new NavItem
                {
                    Key = kp + "xbar:" + barter.identifier,
                    Label = () => BarterLabel(barter) + (Ready(barter) ? ", " + Loc.T("ex_ready") : ""),
                    Details = () => BarterDetails(barter),
                    IsText = true,
                    Target = barter,
                });
            }
        }

        /// <summary>Item ids whose localized names fill the {n} slots of each xbar_ string, in order.</summary>
        private static readonly Dictionary<string, string[]> Names = new Dictionary<string, string[]>
        {
            { "filter_barter", new[] { "water_filter" } },
            { "dream_dust_barter", new[] { "dream_dust" } },
            { "commandKeycardBarter", new[] { "cmd_keycard", "sec_keycard", "eng_keycard", "med_keycard" } },
            { "poison_barter", new[] { "energy_credit" } },
            { "smuggler_barter", new[] { "smuggler_bay", "pink_injector", "smuggler_bay_mod" } },
            { "improved_dream_dust_barter", new[] { "dream_dust" } },
            { "sec_crate_barter", new[] { "sec_keycard", "sec_box" } },
            { "med_crate_barter", new[] { "med_keycard", "med_box" } },
            { "eng_crate_barter", new[] { "eng_keycard", "eng_box" } },
            { "seed_barter", new[] { "energy_credit" } },
            { "bm_rep_barter", new[] { "scav_token" } },
            { "immunivax_barter", new[] { "pink_injector", "large_purple_injector" } },
        };

        /// <summary>An item's localized name without creating the item (every one of these uses item_&lt;id&gt;_name).</summary>
        private static string ItemName(string id)
        {
            try
            {
                string s = TextClean.Clean(LocHelper.GetLocalizedItem("item_" + id + "_name"));
                if (!string.IsNullOrEmpty(s) && s != "item_" + id + "_name") return s;
            }
            catch { }
            try { return TextClean.Clean(GeneralHelper.GetDisplayNameFromID(id)); } catch { return id; }
        }

        private static string BarterLabel(ExchangeBarter b)
        {
            string key = "xbar_" + b.identifier;
            if (Loc.Has(key))
            {
                var args = new List<object>();
                if (Names.TryGetValue(b.identifier, out var ids)) foreach (var id in ids) args.Add(ItemName(id));
                if (b.identifier == "bm_rep_barter")
                {
                    string bm = "";
                    try { bm = TextClean.Clean(StoreReputation.GetBMFaction().factionDisplay); } catch { }
                    args.Add(bm);
                }
                return Loc.T(key, args.ToArray());
            }
            // An offer this mod does not know (a later build or another mod): what it asks for, from its conditions.
            var order = new List<string>();
            var counts = new Dictionary<string, int>();
            foreach (var c in b.conditions)
            {
                if (c == null) continue;
                string n = !string.IsNullOrEmpty(c.requiredItemId) ? ItemName(c.requiredItemId) : UiWalk.CleanName((c.requiredItemTag ?? "").ToLowerInvariant());
                if (string.IsNullOrEmpty(n)) continue;
                if (!counts.ContainsKey(n)) { counts[n] = 0; order.Add(n); }
                counts[n]++;
            }
            var parts = new List<string>();
            foreach (var n in order) parts.Add(counts[n] > 1 ? Loc.T("ex_n_of", counts[n], n) : n);
            return Loc.T("xbar_generic", string.Join(", ", parts.ToArray()));
        }

        /// <summary>
        /// The payment the exchange would take from the trash can now. FindPayment only reads (the trash can's
        /// contents, tags and keycard charges). CanPay is not used: its per-night counter is only reset at night.
        /// </summary>
        private static ExchangeBarter.Payment Payment(ExchangeBarter b)
        {
            try
            {
                var e = EmporiumEntry.Instance;
                if (e == null || e.trashcan == null) return null;
                return b.FindPayment(true);
            }
            catch { return null; }
        }

        private static bool Ready(ExchangeBarter b) => Payment(b) != null;

        private static List<string> BarterDetails(ExchangeBarter b)
        {
            var d = new List<string> { Loc.N("ex_per_night", b.barterCounterPerNight) };
            var p = Payment(b);
            if (p == null) { d.Add(Loc.T("ex_not_ready")); return d; }
            d.Add(Loc.T("ex_will_take"));
            foreach (var it in p.items) if (it != null) d.Add(Items.Summary(it));
            foreach (var ch in p.charges) if (ch.Item1 != null) d.Add(Loc.T("ex_charge", Items.Name(ch.Item1)));
            return d;
        }

        /// <summary>The conditions of PlayerStore.HandleJanitorial, in its order.</summary>
        private static string Status()
        {
            try
            {
                var jan = StoreService.GetJanitorialService();
                if (jan == null || !jan.unlocked || !jan.isUsing) return Loc.T("ex_off_janitor");
                if (Em != null && !Em.isExchangeUnlocked) return Loc.T("ex_locked");
                if (StoreReputation.IsPerkUnlocked("BM_DISTRUSTED")) return Loc.T("ex_distrusted");
                return Loc.T("ex_runs_tonight");
            }
            catch { return ""; }
        }

        // ---------------------------------------------------------------- the morning delivery

        /// <summary>The night's rewards, just before they go into the trash can (PlayerStore.HandleJanitorial).</summary>
        private static void TransferPre(ExchangeManager __instance)
        {
            try
            {
                var buf = __instance?.itemsBuffer;
                if (buf == null || buf.Count == 0) return;
                var order = new List<string>();
                var counts = new Dictionary<string, int>();
                foreach (var it in buf)
                {
                    if (it == null) continue;
                    string n = Items.Name(it);
                    if (string.IsNullOrEmpty(n)) continue;
                    if (!counts.ContainsKey(n)) { counts[n] = 0; order.Add(n); }
                    counts[n] += it.unitCount > 0 ? it.unitCount : 1;
                }
                if (order.Count == 0) return;
                var parts = new List<string>();
                foreach (var n in order) parts.Add(counts[n] > 1 ? Loc.T("ex_n_of", counts[n], n) : n);
                PanelKit.SayWhenSettled(Loc.T("ex_delivered", string.Join(", ", parts.ToArray())));
            }
            catch (Exception ex) { RateLimited.Warn("ex.transfer", "Exchange delivery report failed: " + ex.Message); }
        }
    }
}
