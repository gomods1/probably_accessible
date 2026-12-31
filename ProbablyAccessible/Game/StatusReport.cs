using System;
using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Speech;
using UnityEngine;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// The standing state a sighted player reads off the store without opening anything: the cash display, the
    /// calendar (day, rent countdown), the shutter (open or closed), the customers-remaining counter, and who is at
    /// the counter. Nothing here comes from a panel the player would have to open.
    /// </summary>
    internal static class StatusReport
    {
        public static bool InStore => EmporiumEntry.Instance != null && PlayerStore.HasInstance;

        public static string Money()
        {
            if (!PlayerStore.HasInstance) return null;
            var ps = PlayerStore.Instance;
            string m = Loc.T("hud_money", ps.playerCash);
            // Wild's favor and commissary tokens are money too, once the player has any.
            if (ps.wildFavor > 0) m += ", " + Loc.T("hud_favor", ps.wildFavor);
            if (ps.commissaryData != null && ps.commissaryData.redeemedCredit > 0) m += ", " + Loc.T("hud_tokens", ps.commissaryData.redeemedCredit);
            return m;
        }

        /// <summary>A reader that announces its own result (a purchase, a delivery) takes the cash change so the
        /// generic "N credits spent" does not repeat it.</summary>
        public static void Absorb()
        {
            if (!PlayerStore.HasInstance) return;
            _lastCash = PlayerStore.Instance.playerCash;
            _lastFavor = PlayerStore.Instance.wildFavor;
            _lastTokens = PlayerStore.Instance.commissaryData?.redeemedCredit ?? 0;
        }

        private static int _lastFavor = int.MinValue, _lastTokens = int.MinValue;

        public static string Calendar()
        {
            try
            {
                var cal = UnityEngine.Object.FindObjectOfType<StoreCalendar>();
                if (cal != null && cal.dayTMP != null) return TextClean.Clean(cal.dayTMP.text);
            }
            catch { }
            return StoreStation.Instance != null ? Loc.T("hud_day", StoreStation.GetDayCounter()) : null;
        }

        public static string StoreState()
        {
            if (!PlayerStore.HasInstance) return null;
            var ps = PlayerStore.Instance;
            string s;
            switch (ps.storeState)
            {
                case PlayerStore.StoreState.OPEN: s = Loc.T("hud_store_open"); break;
                case PlayerStore.StoreState.MORNING: s = Loc.T("hud_store_morning"); break;
                default: s = Loc.T("hud_store_closed"); break;
            }
            if (ps.storeState == PlayerStore.StoreState.OPEN && ps.storeClientManager?.clientStack != null)
                s += ", " + Loc.N("hud_customers_left", ps.storeClientManager.clientStack.Count);
            // No power (unpaid service, reactor) or a blackout event. The game's _Darkness overlay is only a faint amber tint
            // (alpha 0x18), so the store is not called dark.
            try
            {
                var dark = StoreUIManager.Instance?.darknessPanel;
                if (!ps.isPowerOn || (dark != null && dark.activeSelf)) s += ", " + Loc.T("hud_no_power");
            }
            catch { }
            if (MapUIManager.Instance != null && MapUIManager.Instance.isOutside) s += ", " + Loc.T("hud_outside");
            return s;
        }

        /// <summary>The status keys, the same on every screen that shows the store: money, day, customer.</summary>
        public static bool HandleKeys()
        {
            if (Keys.Plain(UnityEngine.KeyCode.M)) { SpeechOut.Focus(Money()); return true; }
            if (Keys.Plain(UnityEngine.KeyCode.T)) { SpeechOut.Focus(Calendar() + ". " + StoreState()); return true; }
            if (Keys.Plain(UnityEngine.KeyCode.C)) { SpeechOut.Focus(Client()); return true; }
            return false;
        }

        public static string Client() => Client(true);

        public static string Client(bool withLook)
        {
            if (!PlayerStore.HasInstance) return null;
            var ci = PlayerStore.Instance.currentClientInstance;
            if (ci == null) return Loc.T("hud_no_client");
            try
            {
                var c = ci.GetClientBlueprint();
                string shown = Faces.ShownKey(StoreUIManager.Instance?.clientGameObject?.image, c.spriteName);
                string look = withLook ? Faces.Look(shown ?? c.spriteName) : null;
                string tell = withLook ? Faces.IdleTell() : null;
                if (!string.IsNullOrEmpty(tell)) look = string.IsNullOrEmpty(look) ? tell : look + " " + tell;
                string bubble = withLook ? Faces.BubbleColour() : null;
                if (bubble != null) look = Loc.T("bubble_line", bubble) + (look != null ? " " + look : "");
                return Loc.T("hud_client", TextClean.Clean(c.displayName)) + (look != null ? ". " + look : "");
            }
            catch { return Loc.T("hud_no_client"); }
        }

        private static int _lastCash = int.MinValue;

        /// <summary>Per frame in the store: say every change of cash (sales, purchases, fines, rent) as it happens.</summary>
        private static int _lastState = -1;

        public static void Tick()
        {
            if (!PlayerStore.HasInstance) { Reset(); return; }
            Screens.ShootingScreen.Tick();
            ReportLightTick();
            SavingTick();
            DonationTick();
            // The store opening or closing (the shutter's sound and picture).
            int st = (int)PlayerStore.Instance.storeState;
            if (_lastState >= 0 && st != _lastState && Settings.ReadNotifications)
            {
                SpeechOut.Event(StoreState());
            }
            _lastState = st;
            int favor = PlayerStore.Instance.wildFavor;
            int tokens = PlayerStore.Instance.commissaryData?.redeemedCredit ?? 0;
            if (_lastFavor != int.MinValue && favor != _lastFavor && Settings.ReadNotifications)
                SpeechOut.Event(Loc.T(favor > _lastFavor ? "favor_up" : "favor_down", System.Math.Abs(favor - _lastFavor), favor));
            if (_lastTokens != int.MinValue && tokens != _lastTokens && Settings.ReadNotifications)
                SpeechOut.Event(Loc.T(tokens > _lastTokens ? "tokens_up" : "tokens_down", System.Math.Abs(tokens - _lastTokens), tokens));
            _lastFavor = favor; _lastTokens = tokens;
            int cash = PlayerStore.Instance.playerCash;
            if (_lastCash == int.MinValue) { _lastCash = cash; return; }
            if (cash == _lastCash) return;
            int d = cash - _lastCash;
            _lastCash = cash;
            SpeechOut.Event(Loc.T(d > 0 ? "cash_up" : "cash_down", System.Math.Abs(d), cash), Settings.AnnounceMoney);
        }

        /// <summary>What a sighted player sees of security in the store: officers present, the glass shutter, the shotgun.</summary>
        public static string Security()
        {
            var m = StoreUIManager.Instance;
            var ps = PlayerStore.Instance;
            if (m == null || ps == null) return null;
            var parts = new List<string>();
            if (ps.isClientBeingArrested) parts.Add(Loc.T("st_arrest"));
            else
            {
                // The two figures beside the counter: officers, or (lynch mob) lower-level people. Say what is drawn.
                var side = new List<string>();
                bool sec = false;
                foreach (var f in new[] { m.secGameObject, m.secGameObject2 })
                {
                    if (f == null || !f.gameObject.activeSelf) continue;
                    string k = Faces.ShownKey(f.image);
                    if (k != null && k.StartsWith("sec", StringComparison.OrdinalIgnoreCase)) sec = true;
                    string look = Faces.Look(k);
                    if (!string.IsNullOrEmpty(look)) side.Add(look.TrimEnd('.'));
                }
                if (sec) parts.Add(Loc.T("st_security_here"));
                else if (side.Count > 0) parts.Add(Loc.T("st_people_here", string.Join("; ", side.ToArray())));
            }
            if (m.StoreGlass != null && m.StoreGlass.IsClosed) parts.Add(Loc.T("st_glass_closed"));
            if (m.isShootingMode) parts.Add(Loc.T("st_shotgun_raised"));
            else if (ps.isShootingUnlocked) parts.Add(Loc.T("st_shotgun_wall"));
            return parts.Count == 0 ? null : string.Join(". ", parts) + ".";
        }

        private static bool _saving;

        /// <summary>The "Saving" label the game shows for a moment: after sleeping, and since 1.0.2 for the autosave during the
        /// day and a save by hand (pause menu or F5).</summary>
        private static void SavingTick()
        {
            var label = StoreUIManager.Instance != null ? StoreUIManager.Instance.savingTMP : null;
            bool on = label != null && label.gameObject.activeInHierarchy;
            if (on && !_saving && Settings.ReadNotifications) SpeechOut.Event(Nav.UiWalk.Read(label));
            _saving = on;
        }

        private static StoreClient _donor;
        private static int _donated;

        /// <summary>What a customer who collects donations (Santa, since 1.0.2) has so far. No money moves, so without this
        /// the Donate button would do its work in silence.</summary>
        private static void DonationTick()
        {
            var c = PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
            if (c?.donatedValueFunc == null) { _donor = null; return; }
            int sum = c.donatedValueFunc();
            if (c == _donor && sum != _donated && Settings.ReadNotifications)
                SpeechOut.Event(TextClean.Clean(LocHelper.GetLocalizedUIOrDefault("ui_nego_donated", "Donated")) + ": " + Loc.T("credits_amount", sum));
            _donor = c; _donated = sum;
        }

        private static StoreSecButton _secButton;
        private static object _lightClient;
        private static int _lightState = -1;
        private static float _lightSettleUntil;

        /// <summary>The Report button's light changing during a visit (the customer becoming reportable or not).
        /// The change at arrival is left out: the arrival line comes first and the button says its state on focus. The
        /// game resets the light when the customer reaches the counter, so changes until just after that are taken silently.</summary>
        private static void ReportLightTick()
        {
            try
            {
                var ps = PlayerStore.Instance;
                if (_secButton == null) _secButton = UnityEngine.Object.FindObjectOfType<StoreSecButton>();
                if (_secButton == null || _secButton.light == null || !ps.IsClientPresent()) { _lightClient = null; _lightState = -1; return; }
                int now = _secButton.light.sprite == _secButton.normale ? 1 : 0;
                var client = ps.currentClientInstance;
                if (!ReferenceEquals(client, _lightClient)) { _lightClient = client; _lightState = now; return; }
                // Walking in, and a moment after: the game resets the light on arrival (StoreClientMono.OnArrived).
                if (!ps.isClientArrived) _lightSettleUntil = UnityEngine.Time.unscaledTime + 1.5f;
                if (UnityEngine.Time.unscaledTime < _lightSettleUntil) { _lightState = now; return; }
                if (now != _lightState)
                {
                    _lightState = now;
                    if (Settings.ReadNotifications) SpeechOut.Event(Loc.T(now == 1 ? "sec_light_turned_ready" : "sec_light_turned_off"));
                }
            }
            catch { }
        }

        public static void Reset() { _lastCash = int.MinValue; _lastState = -1; _lastFavor = int.MinValue; _lastTokens = int.MinValue; }

        public static List<string> Lines()
        {
            var l = new List<string>();
            if (!InStore) return l;
            void Add(Func<string> f)
            {
                try { var s = f(); if (!string.IsNullOrEmpty(s)) l.Add(s); }
                catch (Exception ex) { RateLimited.Warn("status", "Status line failed: " + ex.Message); }
            }
            Add(Money);
            Add(Calendar);
            Add(StoreState);
            // Outside at night the counter and the shotgun are back at the store (Dr. Jackson trades over the counters:
            // there his counter is the client's).
            var map = MapUIManager.Instance;
            bool away = map != null && map.isOutside && !(map.Current != null && map.Current.ShowsStoreCounters);
            if (!away)
            {
                Add(Client);
                // The shotgun, the glass and the officers stay at the store, even where the counters come along.
                if (!(map != null && map.isOutside)) Add(Security);
            }
            return l;
        }
    }
}
