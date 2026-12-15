using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Patches;
using ProbablyAccessible.Speech;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// Places outside the store at night. The location panels are generic game windows (read by Panels, Return last);
    /// what scavenging turns up on the ground is announced after each search.
    /// </summary>
    internal static class OutsidePanels
    {
        private static HashSet<GameItem> _before;

        public static void Install()
        {
            PatchAll.Hook(typeof(ScavHelper), "ScavengeDumpingGrounds", typeof(OutsidePanels), prefix: nameof(Pre), postfix: nameof(Post));
            // A location with a prefab panel of its own (the Commissary's Trade / Return): named by the location, not
            // by its object ("UICommissary").
            Panels.Titlers.Add(go =>
            {
                var m = MapUIManager.Instance;
                if (m == null || m.activePanelObject == null || go != m.activePanelObject || m.Current == null) return null;
                if (!string.IsNullOrEmpty(Panels.Heading(go))) return null; // its own heading ("Scavenge") is the name
                string t = TextClean.Clean(m.Current.GetPanelTitle());
                return string.IsNullOrEmpty(t) ? TextClean.Clean(m.Current.GetTitle()) : t;
            });
        }

        private static void Pre()
        {
            try { _before = new HashSet<GameItem>(EmporiumEntry.Instance.afterhourInventory.childItems); } catch { _before = null; }
        }

        private static void Post()
        {
            if (_before == null) return;
            var before = _before;
            _before = null;
            Later.Run(0.4f, () =>
            {
                try
                {
                    var found = new List<string>();
                    foreach (var it in EmporiumEntry.Instance.afterhourInventory.childItems) if (!before.Contains(it)) found.Add(Items.Summary(it));
                    if (found.Count > 0) SpeechOut.Event(Loc.T("scav_found", string.Join("; ", found)));
                    // The panel's counters change after each search: searches left (or wounded) and the wound chances.
                    string Mech(string k, params object[] a) { try { return TextClean.Clean(LocHelper.GetLocalizedMechanic(k, a)); } catch { return null; } }
                    var hd = PlayerStore.Instance.healthData;
                    var counters = new List<string>
                    {
                        hd.isWoundedFresh ? Mech("afterhour_attempts_wounded") : Mech("afterhour_attempts_remaining", ScavHelper.GetScavTimeLeft()),
                        Mech("afterhour_minor_wound_chance", ScavHelper.GetMinorWoundChance().ToString("F2")),
                        Mech("afterhour_major_wound_chance", ScavHelper.GetMajorWoundChance().ToString("F2")),
                    };
                    counters.RemoveAll(string.IsNullOrEmpty);
                    if (counters.Count > 0) SpeechOut.Event(string.Join(". ", counters.ToArray()));
                }
                catch (System.Exception ex) { RateLimited.Warn("scav", "Scavenge report failed: " + ex.Message); }
            });
        }

        /// <summary>The label of the button that leaves a place outside.</summary>
        /// <summary>The panel of the place visited at night (the game's own test, which keeps it out of every close sweep).</summary>
        public static bool IsPlacePanel(UnityEngine.GameObject go)
        {
            var m = MapUIManager.Instance;
            try { return m != null && m.isOutside && m.IsAfterhourPanel(go); } catch { return false; }
        }

        /// <summary>Backspace in a place's panel: to its Return button (leaving ends the visit, so Enter decides).</summary>
        public static void FocusReturn(Nav.NavSection sec)
        {
            string ret = ReturnLabel();
            var it = sec.Items.Find(i => i.Activate != null && i.SafeLabel() == ret) ?? sec.Items.FindLast(i => i.Activate != null);
            if (it != null) Nav.Navigator.FocusItem(sec.Key, it.Key);
        }

        public static string ReturnLabel()
        {
            try { return TextClean.Clean(LocHelper.GetLocalizedUI("afterhour_return_action")); } catch { return null; }
        }
    }
}
