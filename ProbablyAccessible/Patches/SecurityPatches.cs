using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Game;
using ProbablyAccessible.Speech;

namespace ProbablyAccessible.Patches
{
    /// <summary>
    /// What a sighted player sees of security: officers walking in and out (animation only), and papers the game drops
    /// on your side of the counter (security slips, rewards, repo slips, gifts).
    /// </summary>
    internal static class SecurityPatches
    {
        public static void Install()
        {
            // A prefix: the arrival starts the officers' dialogue, whose first line must not come before "officers come in".
            PatchAll.Hook(typeof(StoreUIManager), "OnGenericArrived", typeof(SecurityPatches), prefix: nameof(Arrived));
            PatchAll.Hook(typeof(StoreUIManager), "OnGenericLeft", typeof(SecurityPatches), postfix: nameof(Left));
            PatchAll.Hook(typeof(PlayerStore), "TryAddDirectSellingItemToTable", typeof(SecurityPatches), postfix: nameof(Placed),
                args: new[] { typeof(GameItem), typeof(bool), typeof(bool), typeof(bool), typeof(int) });
            PatchAll.Hook(typeof(PlayerStore), "AddDirectSellingItemToTableMiddle", typeof(SecurityPatches), postfix: nameof(PlacedMiddle));
            PatchAll.Hook(typeof(GraphUtils), "EmporiumTryAdd", typeof(SecurityPatches), postfix: nameof(GiftLeft),
                args: new[] { typeof(GraphNodeStorage), typeof(GameItem) });
            PatchAll.Hook(typeof(StoreClientMono), "PlayIdleForCurrentClient", typeof(SecurityPatches), postfix: nameof(Idle));
            PatchAll.Hook(typeof(ContrabandHelper), "StartInspection", typeof(SecurityPatches), prefix: nameof(InspectPre), postfix: nameof(InspectPost));
            PatchAll.Hook(typeof(StoreUIManager), "Shoot", typeof(SecurityPatches), postfix: nameof(Fired));
            PatchAll.Hook(typeof(StoreUIManager), "TriggerBombing", typeof(SecurityPatches), postfix: nameof(Bombing));
            PatchAll.Hook(typeof(GameItem), "ActivateSlotItem", typeof(SecurityPatches), prefix: nameof(ScanPre), postfix: nameof(ScanPost));
            // Raising the gun is announced by the shooting screen itself ("Shotgun raised. Aiming at X.").
            // Lou's story puts things on the customer's counter without the methods above: compare the counter.
            PatchAll.Hook(typeof(LouToyBoxHelper), "GiveToyBox", typeof(SecurityPatches), prefix: nameof(FrontPre), postfix: nameof(FrontPost));
            PatchAll.Hook(typeof(LouToyBoxHelper), "CollectBox", typeof(SecurityPatches), prefix: nameof(FrontPre), postfix: nameof(FrontPost));
            PatchAll.Hook(typeof(LouOperativeHelper), "GiveLocker", typeof(SecurityPatches), prefix: nameof(FrontPre), postfix: nameof(FrontPost));
            // The case opening: the crate, the items spinning past and the prize lie on the counter without a word.
            PatchAll.HookSteps(typeof(StoreClientUniqueList), "CaseOpeningRoutine", typeof(SecurityPatches), nameof(FrontPre), nameof(CasePost));
            // A barter deal moves the customer's goods to you (into the inventory when the option says so): say what and where.
            PatchAll.Hook(typeof(PlayerStore), "AcceptBarter", typeof(SecurityPatches), prefix: nameof(BarterPre), postfix: nameof(BarterPost));
        }

        private static void BarterPre(out List<GameItem> __state)
        {
            __state = null;
            try
            {
                __state = new List<GameItem>();
                foreach (var it in EmporiumEntry.Instance.frontInvinvElement.childItems)
                    if (it != null && !Items.Owned(it)) __state.Add(it);
            }
            catch { }
        }

        private static void BarterPost(List<GameItem> __state)
        {
            try
            {
                if (__state == null || __state.Count == 0) return;
                Items.SayReceived(__state);
            }
            catch { }
        }

        private static HashSet<GameItem> FrontItems()
        {
            var set = new HashSet<GameItem>();
            var inv = EmporiumEntry.Instance?.frontInvinvElement;
            if (inv?.childItems != null) foreach (var it in inv.childItems) if (it != null) set.Add(it);
            return set;
        }

        private static void FrontPre(out HashSet<GameItem> __state)
        {
            __state = null;
            try { __state = FrontItems(); } catch { }
        }

        private static void FrontPost(HashSet<GameItem> __state)
        {
            try
            {
                if (__state == null) return;
                foreach (var it in FrontItems())
                    if (!__state.Contains(it) && Items.Owned(it)) Queue(it);
            }
            catch { }
        }

        private static float _spinLast = -100f;

        private static void CasePost(HashSet<GameItem> __state)
        {
            try
            {
                if (__state == null) return;
                var shown = new List<string>();
                foreach (var it in FrontItems())
                {
                    if (__state.Contains(it)) continue;
                    if (Items.Owned(it)) { Queue(it); continue; }
                    if (it.IsGameItemType("SUPPLY_CRATE") || it.IsGameItemType("ACCESS_CARD")) { shown.Add(Items.Name(it)); continue; }
                    // The reel: one line as it starts, then the names once it is slow enough to read them.
                    float now = UnityEngine.Time.time, gap = now - _spinLast;
                    _spinLast = now;
                    if (gap > 5f) SpeechOut.Event(Loc.T("case_spin"));
                    else if (gap >= 0.56f) SpeechOut.Event(Items.Name(it));
                }
                if (shown.Count > 0) SpeechOut.Event(Loc.T("case_shown", Items.CountedNames(shown)));
            }
            catch { }
        }

        // An inspection seizes items silently (they vanish from the shelves): count what went.
        private static void InspectPre(out int __state)
        {
            __state = -1;
            try { __state = EmporiumEntry.Instance.GetAllOwnedItems(false, false).Count; } catch { }
        }

        private static void InspectPost(int __state)
        {
            try
            {
                if (__state < 0) return;
                int now = EmporiumEntry.Instance.GetAllOwnedItems(false, false).Count;
                if (now < __state) SpeechOut.Event(Loc.T("inspect_taken", __state - now));
            }
            catch { }
        }

        // The idle animation is decided once per customer, right after the arrival announcement: said for every customer alike.
        private static StoreClient _toldFor;

        private static void Idle()
        {
            try
            {
                var c = PlayerStore.Instance?.currentClientInstance?.GetClientBlueprint();
                if (c == null || c == _toldFor) return;
                _toldFor = c;
                if (!Settings.DescribeClients) return;
                string tell = Faces.IdleTell();
                if (!string.IsNullOrEmpty(tell)) SpeechOut.Event(tell);
            }
            catch { }
        }

        /// <summary>The aug scanner answers only with a sound: an alarm for an augmented customer, a sonar ping
        /// otherwise. Say which sound played, nothing more.</summary>
        private static void ScanPre(GameItem __instance, out bool __state)
        {
            __state = false;
            try
            {
                if (!__instance.IsTag("AUG_SCANNER_TAG")) return;
                var ci = PlayerStore.Instance?.currentClientInstance;
                __state = ci != null && !ci.GetClientBlueprint().isAugScanned;
            }
            catch { }
        }

        private static void ScanPost(GameItem __instance, bool __state)
        {
            try
            {
                if (!__state) return;
                var c = PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
                if (c == null || !c.isAugScanned) return;
                SpeechOut.Event(Loc.T(c.isAug ? "aug_scan_alarm" : "aug_scan_ping"));
            }
            catch { }
        }

        /// <summary>The revolution's hit: a device on the counter and a countdown sound, then the run ends.</summary>
        private static void Bombing()
        {
            try { SpeechOut.Event(Loc.T("bomb_countdown")); }
            catch { }
        }

        private static void Fired()
        {
            try { SpeechOut.Event(Loc.T("shoot_fired")); }
            catch { }
        }

        private static void Arrived(string id)
        {
            try { if (id == "SEC") SpeechOut.Event(Loc.T("sec_arrive")); }
            catch { }
        }

        private static void Left(string id)
        {
            try { if (id == "SEC") SpeechOut.Event(Loc.T("sec_leave")); }
            catch { }
        }

        private static void Placed(bool __result, GameItem gameItem, bool isOwend)
        {
            try { if (__result && isOwend) Queue(gameItem); }
            catch { }
        }

        private static void PlacedMiddle(GameItem gameItem, bool isOwend)
        {
            try { if (isOwend && gameItem != null && gameItem.parentInventory != null) Queue(gameItem); }
            catch { }
        }

        /// <summary>Santa puts his gifts on the counter himself (XmasHelper.GiveGift), not through PlayerStore.</summary>
        private static void GiftLeft(GraphNodeStorage currentNode, GameItem item)
        {
            try { if (XmasHelper.IsGift(item) && item.parentInventory == EmporiumEntry.Instance.frontInvinvElement && ReferenceEquals(currentNode, item.parentInventory)) Queue(item); }
            catch { }
        }

        // Several papers can land at once: one announcement.
        private static readonly List<string> _pending = new List<string>();

        private static void Queue(GameItem it)
        {
            string n = Items.Name(it);
            if (string.IsNullOrEmpty(n)) return;
            _pending.Add(n);
            if (_pending.Count > 1) return;
            Later.Run(0.4f, () =>
            {
                if (_pending.Count == 0) return;
                SpeechOut.Event(Loc.T("left_on_counter", Items.CountedNames(_pending)));
                _pending.Clear();
            });
        }
    }
}
