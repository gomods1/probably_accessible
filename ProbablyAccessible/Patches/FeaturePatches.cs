using ProbablyAccessible.Core;
using ProbablyAccessible.Game;
using ProbablyAccessible.Speech;

namespace ProbablyAccessible.Patches
{
    /// <summary>
    /// Item features found and exposed. The game says both with sounds (the notebook's pen, the matched or scam sting)
    /// and a struck-through line on the tablet; here they are spoken, with the price change, whoever exposed them
    /// (the player pointing out, a scanner or tray, or a customer catching your claim).
    /// </summary>
    internal static class FeaturePatches
    {
        public static void Install()
        {
            PatchAll.Hook(typeof(ItemFeature), "DiscoverFeature", typeof(FeaturePatches), prefix: nameof(DiscoverPre), postfix: nameof(DiscoverPost));
            PatchAll.Hook(typeof(ItemFeature), "ExposeFeature", typeof(FeaturePatches), prefix: nameof(ExposePre), postfix: nameof(ExposePost));
        }

        private static void DiscoverPre(ItemFeature __instance, out bool __state)
        {
            __state = false;
            try { __state = __instance.IsFeatureDiscovered(); } catch { }
        }

        private static void DiscoverPost(ItemFeature __instance, bool __state)
        {
            try
            {
                if (__state || !__instance.IsFeatureDiscovered()) return;
                var it = __instance.GetParentItem();
                SpeechOut.Event(Loc.T("feat_discovered", it != null ? Items.Name(it) : "", TextClean.Clean(__instance.GetBaseRealDisplay())));
            }
            catch { }
        }

        private static void ExposePre(ItemFeature __instance, out long __state)
        {
            __state = long.MinValue;
            try
            {
                if (__instance.IsExposed()) return;
                var it = __instance.GetParentItem();
                if (it != null) __state = it.GetNegociatedValue();
            }
            catch { }
        }

        private static void ExposePost(ItemFeature __instance, long __state, bool playBad)
        {
            try
            {
                if (__state == long.MinValue) return;
                var it = __instance.GetParentItem();
                if (it == null) return;
                long after = it.GetNegociatedValue();
                string what;
                string fake = TextClean.Clean(__instance.GetBaseFakeDisplay());
                string real = TextClean.Clean(__instance.GetBaseRealDisplay());
                if (__instance.IsFeatureMatch()) what = Loc.T("feat_exposed_true", fake);
                else if (__instance.GetPublicHidden()) what = Loc.T("feat_exposed_found", real);
                else what = Loc.T("feat_exposed_false", fake, real);
                // A confront adds its discount after the exposure; its own result line gives the final price.
                string price = after != __state && !Game.InspectionPanel.Confronting(it) ? " " + Loc.T("feat_price_change", __state, after) : "";
                string who = playBad ? Loc.T("feat_client_caught") + " " : "";
                SpeechOut.Event(who + Items.Name(it) + ": " + what + "." + price);
            }
            catch { }
        }
    }
}
