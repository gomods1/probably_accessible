using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ProbablyAccessible.Core
{
    /// <summary>
    /// The game's mouse instructions in tooltips ("Double-Click To Open"), rewritten for the keyboard. Matched by the
    /// game's own localized text of each key, so it works in every language; the replacement is the mod's Lang string
    /// kbd_&lt;key&gt; (empty drops the line).
    /// </summary>
    internal static class MouseWording
    {
        private static readonly string[] MechanicKeys =
        {
            "mech_container_tooltip", "mech_tooltip_food_stamp", "mech_tooltip_lottery_redeem", "mech_black_lamp_hint",
            "mech_gutterflow_pellet_controls", "mech_industrial_fish_feed_controls", "mech_rm_panel_pry",
        };

        // Window texts (table UI) with mouse wording; those with {0} are matched as patterns.
        private static readonly string[] UiKeys =
        {
            "ui_storage_coordinator_empty", "ui_storage_coordinator_capture_start", "ui_storage_coordinator_key_refused",
        };

        private static Dictionary<string, string> _map;
        private static List<KeyValuePair<Regex, string>> _patterns;
        private static string _lang;

        public static string Rewrite(string line)
        {
            if (string.IsNullOrEmpty(line)) return line;
            Build();
            string t = line.Trim();
            if (_map != null && _map.TryGetValue(t, out var r)) return r;
            if (_patterns != null)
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
            if (_map != null && _lang == lang) return;
            var m = new Dictionary<string, string>();
            foreach (var k in MechanicKeys)
            {
                try
                {
                    string game = TextClean.Clean(LocHelper.GetLocalizedMechanic(k));
                    if (string.IsNullOrEmpty(game) || game == k || !Loc.Has("kbd_" + k)) continue;
                    m[game] = Loc.T("kbd_" + k);
                }
                catch { }
            }
            var pats = new List<KeyValuePair<Regex, string>>();
            foreach (var k in UiKeys)
            {
                try
                {
                    if (!Loc.Has("kbd_" + k)) continue;
                    // The raw format, with its {0} kept (GetLocalized with no arguments leaves them in).
                    string game = TextClean.Clean(LocHelper.GetLocalized("UI", k));
                    if (string.IsNullOrEmpty(game) || game == k) continue;
                    if (game.Contains("{0}")) pats.Add(new KeyValuePair<Regex, string>(PatternOf(game), Loc.T("kbd_" + k)));
                    else m[game] = Loc.T("kbd_" + k);
                }
                catch { }
            }
            _map = m; _patterns = pats; _lang = lang;
        }
    }
}
