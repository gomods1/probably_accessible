using System;
using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Speech;
using UnityEngine;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// The commissary at night (CommissaryUIManager, CanvasPaperUI/_Commissary). Tokens and food stamps on you, one item
    /// per product with its price and stock and why it cannot be bought, then redeeming the food stamps (with what it
    /// gave and the fakes it exposed), the lottery button when shown, and Close. The game's buy button is never
    /// disabled and fails silently; it also spends the tokens when the ground has no room for the item, so Enter
    /// checks that first.
    /// </summary>
    internal static class CommissaryPanel
    {
        public static void Install()
        {
            Panels.Titlers.Add(go => Is(go) ? Title() : null);
            Panels.Readers.Add(Read);
            Panels.Closers.Add(go =>
            {
                if (!Is(go)) return false;
                CommissaryUIManager.Instance.CloseUI();
                return true;
            });
        }

        private static CommissaryUIManager M => CommissaryUIManager.Instance;

        private static bool Is(GameObject go)
        {
            try { return M != null && go == M.panel; }
            catch { return false; }
        }

        private static int Tokens => PlayerStore.HasInstance ? PlayerStore.Instance.commissaryData?.redeemedCredit ?? 0 : 0;

        private static string Title()
        {
            string t = null;
            try { t = TextClean.Clean(LocHelper.GetLocalizedUI("commissary_title")); } catch { }
            return string.IsNullOrEmpty(t) ? Loc.T("panel_commissary") : t;
        }

        private static List<GameItem> Stamps()
        {
            try { return EmporiumEntry.Instance.GetAllOwnedItemsByTag("FOOD_STAMP_TAG"); }
            catch { return new List<GameItem>(); }
        }

        private static bool Read(GameObject go, NavSection sec)
        {
            if (!Is(go)) return false;
            string kp = sec.Key + "/";
            sec.Intro = () => Loc.T("comm_intro", Tokens, Stamps().Count);

            // Products in the panel's order. Read from the hierarchy, not the manager's list: the elements register
            // themselves in Start, one frame after the panel first opens.
            foreach (var e in go.GetComponentsInChildren<CommissaryElement>(false))
            {
                if (e == null || string.IsNullOrEmpty(e.id)) continue;
                var el = e;
                sec.Add(new NavItem
                {
                    Key = kp + "prod:" + el.id,
                    Label = () => ProductLabel(el),
                    Details = () => ProductDetails(el),
                    Activate = () => Buy(el),
                    Target = el.gameObject,
                });
            }

            var redeem = PanelKit.FindButton(go, "OnRedeemAllButtonClick");
            if (redeem == null || redeem.gameObject.activeInHierarchy)
                sec.Add(new NavItem
                {
                    Key = kp + "redeem",
                    Label = () =>
                    {
                        string l = redeem != null ? UiWalk.ButtonLabel(redeem.gameObject) : "";
                        if (string.IsNullOrEmpty(l)) l = Loc.T("comm_redeem");
                        return l + ", " + Loc.N("comm_stamps", Stamps().Count);
                    },
                    Activate = Redeem,
                });

            // Inactive in the prefab and enabled by nothing in this build: listed only if the game shows it.
            var lottery = PanelKit.FindButton(go, "OnRedeemAllLottery");
            if (lottery != null && UiWalk.Visible(lottery.gameObject)) sec.Add(UiWalk.ButtonItem(lottery, kp));

            sec.Add(new NavItem
            {
                Key = kp + "close",
                Label = () => Loc.T("ui_close"),
                Activate = () =>
                {
                    string t = Title();
                    M.CloseUI();
                    SpeechOut.Focus(Loc.T("panel_closed", t));
                },
            });
            return true;
        }

        // ---------------------------------------------------------------- products

        /// <summary>
        /// The product's item name. The prefab's own name labels are static text (water and bandage rows carry
        /// "Processed Milk" in the prefab), so the item's localized name is the reliable one; the icon shows the item.
        /// </summary>
        private static string ProductName(CommissaryElement el)
        {
            try { return TextClean.Clean(GeneralHelper.GetDisplayNameFromID(el.id)); }
            catch { return UiWalk.Read(el.productName); }
        }

        private static string Mech(string key, int n)
        {
            try { return TextClean.Clean(LocHelper.GetLocalizedMechanic(key, n)); }
            catch { return n.ToString(); }
        }

        private static string ProductLabel(CommissaryElement el)
        {
            string name = ProductName(el);
            var d = CommissaryData.GetItemDataStatic(el.id);
            if (d == null) return name;
            // The same texts RefreshUI writes on the row.
            string l = Loc.T("comm_product", name, Mech("mech_commissary_token", d.price), Mech("mech_commissary_in_stock", d.StockCount));
            if (d.StockCount <= 0) l += ", " + Loc.T("comm_flag_out");
            else if (Tokens < d.price) l += ", " + Loc.T("comm_flag_expensive");
            return l;
        }

        private static List<string> ProductDetails(CommissaryElement el)
        {
            var l = new List<string>();
            var d = CommissaryData.GetItemDataStatic(el.id);
            if (d == null) return l;
            int t = Tokens;
            if (d.StockCount <= 0) l.Add(Loc.T("comm_out_of_stock", ProductName(el)));
            l.Add(t >= d.price ? Loc.T("comm_after", t, t - d.price) : Loc.T("comm_need", d.price, t));
            l.Add(Loc.T("comm_ground"));
            return l;
        }

        /// <summary>
        /// Whether the night ground has a slot for one more of this item: the game's own test (GraphUtils.CanAccept,
        /// the slot search TryAddToAfterhourInv uses) on a throwaway copy, destroyed at once.
        /// </summary>
        private static bool RoomOnGround(string id)
        {
            var e = EmporiumEntry.Instance;
            var ground = e != null ? e.afterhourInventory : null;
            if (ground == null) return true;
            GameItem probe = null;
            try
            {
                probe = DirectoryMaster.Item(id);
                return probe == null || GraphUtils.CanAccept(ground, probe);
            }
            catch (Exception ex)
            {
                RateLimited.Warn("comm.room", "Ground room check failed: " + ex.Message);
                return true;
            }
            finally
            {
                if (probe != null) try { probe.Destroy(); } catch { }
            }
        }

        private static void Buy(CommissaryElement el)
        {
            try
            {
                var d = CommissaryData.GetItemDataStatic(el.id);
                if (d == null) { SpeechOut.Focus(Loc.T("state_unavailable")); return; }
                string name = ProductName(el);
                int t = Tokens;
                // The two halves of CommissaryUIManager.CanBuy, each with its reason.
                if (d.StockCount <= 0) { SpeechOut.Focus(Loc.T("comm_out_of_stock", name)); return; }
                if (t < d.price) { SpeechOut.Focus(Loc.T("comm_need", d.price, t)); return; }
                if (!CommissaryUIManager.CanBuy(el.id)) { SpeechOut.Focus(Loc.T("state_unavailable")); return; }
                if (!RoomOnGround(el.id)) { SpeechOut.Focus(Loc.T("comm_no_room")); return; }
                int stock = d.StockCount;
                el.OnBuyClick();
                Navigator.RefreshSoon();
                if (Tokens == t && d.StockCount == stock) { SpeechOut.Focus(Loc.T("comm_failed")); return; }
                StatusReport.Absorb();
                SpeechOut.Event(Loc.T("comm_bought", name, Tokens));
            }
            catch (Exception ex) { RateLimited.Warn("comm.buy", "Commissary buy failed: " + ex.Message); }
        }

        // ---------------------------------------------------------------- food stamps

        private static ItemFeature StampFeature(GameItem it)
        {
            try { return it.FindItemFeatureByCategory("CATEGORY_GENUINE_STAMP"); }
            catch { return null; }
        }

        private static void Redeem()
        {
            try
            {
                var before = Stamps();
                if (before.Count == 0) { SpeechOut.Focus(Loc.T("comm_no_stamps")); return; }
                var unexposed = new HashSet<GameItem>();
                foreach (var s in before)
                {
                    var f = StampFeature(s);
                    if (f != null && !f.IsExposed()) unexposed.Add(s);
                }
                int t = Tokens;
                M.OnRedeemAllButtonClick();
                Navigator.RefreshSoon();
                // A genuine stamp is expelled (gone from every inventory); a fake one stays, its feature now exposed.
                var after = new HashSet<GameItem>(Stamps());
                int redeemed = 0, fakes = 0;
                foreach (var s in before)
                {
                    if (!after.Contains(s)) { redeemed++; continue; }
                    var f = StampFeature(s);
                    if (unexposed.Contains(s) && f != null && f.IsExposed()) fakes++;
                }
                StatusReport.Absorb();
                string msg = redeemed > 0
                    ? Loc.T(redeemed == 1 && Loc.Has("comm_redeemed_1") ? "comm_redeemed_1" : "comm_redeemed", redeemed, Tokens - t)
                    : Loc.T("comm_redeemed_none");
                if (fakes > 0) msg += " " + Loc.N("comm_fakes", fakes);
                msg += " " + Loc.T("comm_tokens_now", Tokens);
                SpeechOut.Event(msg);
            }
            catch (Exception ex) { RateLimited.Warn("comm.redeem", "Stamp redeem failed: " + ex.Message); }
        }
    }
}
