using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ProbablyAccessible.Core
{
    /// <summary>
    /// The game's mouse instructions ("Double-Click To Open", "Drag the item to..."), said as the keys that do the same
    /// with the mod. The screen keeps the game's text; only speech changes. Matched by the game's own localized text of
    /// each key, so it works in every language. The replacement is the mod's Lang string kbd_&lt;key&gt; (empty drops
    /// the line), kbd_&lt;key&gt;_&lt;n&gt; for line n of a long text (a mentor's note), and tut_&lt;key&gt; for the
    /// tutorial's hint boxes. Every text read from a window must go through Rewrite, or Lines for a long one.
    /// </summary>
    internal static class MouseWording
    {
        private static readonly string[] MechanicKeys =
        {
            "mech_container_tooltip", "mech_tooltip_food_stamp", "mech_tooltip_lottery_redeem", "mech_black_lamp_hint",
            "mech_gutterflow_pellet_controls", "mech_industrial_fish_feed_controls", "mech_rm_panel_pry",
        };

        private static readonly string[] ItemKeys = { "item_intake_hopper_desc", "item_outlet_hopper_desc", "item_poster_desc" };

        // Window texts (table UI) with mouse wording; those with {0} are matched as patterns.
        private static readonly string[] UiKeys =
        {
            "ui_storage_coordinator_empty", "ui_storage_coordinator_capture_start", "ui_storage_coordinator_key_refused",
        };

        // Long texts (table UI) where only some lines (counted from 1, blank ones left out) teach the mouse or a place on the screen.
        private static readonly (string Key, int Line)[] UiLines =
        {
            ("intel_mentor_note_basic_trading_body", 1),
            ("intel_mentor_note_display_case_body", 1),
            ("intel_mentor_note_visual_inspection_body", 2),
            ("intel_mentor_note_visual_inspection_body", 3),
        };

        // The tutorial's hint boxes. They have a table of their own: "Open the Tablet" is also a plain label elsewhere.
        private static readonly string[] TutorialKeys =
        {
            "advance_dialog", "afterhour_activity", "bargain", "barter", "bell", "buy", "clientele_ui", "close", "display_case",
            "dossier", "double_click", "drag", "drag_select", "nightly_service", "read", "recorder", "rep_ui", "right_click",
            "sell", "shutter", "sleep", "sort_menu", "tablet", "transfer", "transfer_all",
        };

        private static Dictionary<string, string> _map, _tutorial;
        private static List<KeyValuePair<Regex, string>> _patterns;
        private static string _lang;
        private static bool _complete;
        private static int _tries;
        private static float _retryAt;

        public static string Rewrite(string line)
        {
            if (string.IsNullOrEmpty(line)) return line;
            Build();
            string t = line.Trim();
            if (_map.TryGetValue(t, out var r)) return r;
            foreach (var p in _patterns)
            {
                var m = p.Key.Match(t);
                if (!m.Success) continue;
                var args = new object[m.Groups.Count - 1];
                for (int i = 1; i < m.Groups.Count; i++) args[i - 1] = m.Groups[i].Value;
                try { return string.Format(p.Value, args); } catch { return line; }
            }
            return line;
        }

        /// <summary>TextClean.Lines with each line rewritten; a line whose replacement is empty is left out.</summary>
        public static List<string> Lines(string text)
        {
            var l = TextClean.Lines(text);
            for (int i = 0; i < l.Count; i++) l[i] = Rewrite(l[i]);
            l.RemoveAll(string.IsNullOrEmpty);
            return l;
        }

        /// <summary>A tutorial hint said with the mod's keys, or null when the mod has no words for it.</summary>
        public static string Tutorial(string hint)
        {
            if (string.IsNullOrEmpty(hint)) return null;
            Build();
            return _tutorial.TryGetValue(hint.Trim(), out var r) ? r : null;
        }

        /// <summary>The game's format string as a whole-line pattern: {n} becomes a group, the rest is literal.</summary>
        private static Regex PatternOf(string format)
        {
            var parts = Regex.Split(format, @"\{\d+\}");
            var sb = new System.Text.StringBuilder("^");
            for (int i = 0; i < parts.Length; i++)
            {
                if (i > 0) sb.Append("(.+?)");
                sb.Append(Regex.Escape(parts[i]));
            }
            sb.Append("$");
            return new Regex(sb.ToString(), RegexOptions.CultureInvariant);
        }

        private static void Build()
        {
            string lang = Loc.LangCode;
            if (_map != null && _lang == lang && (_complete || _tries >= 5 || UnityEngine.Time.unscaledTime < _retryAt)) return;
            if (_lang != lang) _tries = 0;
            var map = new Dictionary<string, string>();
            var tut = new Dictionary<string, string>();
            var pats = new List<KeyValuePair<Regex, string>>();
            bool complete = true;

            // The raw text: with no arguments, GetLocalized leaves {0} in. Null while the game's table is not loaded yet.
            string Game(string table, string key)
            {
                try
                {
                    string s = LocHelper.GetLocalized(table, key);
                    if (!string.IsNullOrEmpty(s) && s != key) return s;
                }
                catch { }
                complete = false;
                return null;
            }
            void Add(Dictionary<string, string> to, string table, string key, string ours)
            {
                if (!Loc.Has(ours)) return;
                string game = TextClean.Clean(Game(table, key));
                if (string.IsNullOrEmpty(game)) return;
                if (game.Contains("{0}")) pats.Add(new KeyValuePair<Regex, string>(PatternOf(game), Loc.T(ours)));
                else to[game] = Loc.T(ours);
            }

            foreach (var k in MechanicKeys) Add(map, "Mechanic", k, "kbd_" + k);
            foreach (var k in ItemKeys) Add(map, "Item", k, "kbd_" + k);
            foreach (var k in UiKeys) Add(map, "UI", k, "kbd_" + k);
            foreach (var k in TutorialKeys) Add(tut, "Tutorial", "tuto_" + k, "tut_" + k);
            foreach (var (key, line) in UiLines)
            {
                string ours = "kbd_" + key + "_" + line;
                var lines = TextClean.Lines(Game("UI", key));
                if (Loc.Has(ours) && line <= lines.Count) map[lines[line - 1]] = Loc.T(ours);
            }
            _map = map; _tutorial = tut; _patterns = pats;
            _lang = lang;
            // A text missing: the game's table may still be loading. Build again a few times, not on every line read.
            _complete = complete;
            _tries++;
            _retryAt = UnityEngine.Time.unscaledTime + 2f;
        }
    }
}
