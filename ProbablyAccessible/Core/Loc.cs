using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace ProbablyAccessible.Core
{
    /// <summary>
    /// The mod's own strings: one keyed table per language, embedded from Lang/*.txt ("key = text", {0}
    /// placeholders), overridable by a Lang folder next to the DLL. The game's selected locale picks the table
    /// (read on every lookup, so a language change in the options applies at once); English fills gaps.
    /// Game text (menus, items, dialogue) always comes from the game itself.
    /// </summary>
    internal static class Loc
    {
        private static readonly Dictionary<string, Dictionary<string, string>> Tables = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        public static void Init()
        {
            var asm = Assembly.GetExecutingAssembly();
            foreach (var res in asm.GetManifestResourceNames())
            {
                if (!res.EndsWith(".txt")) continue;
                string name = res.Substring(0, res.Length - 4);
                int at = name.LastIndexOf(".Lang.", StringComparison.Ordinal);
                if (at < 0) continue;
                string lang = name.Substring(at + 6);
                using (var s = asm.GetManifestResourceStream(res))
                using (var r = new StreamReader(s))
                    Tables[lang] = Parse(r);
            }
            try
            {
                string dir = Path.Combine(Log.PluginDir ?? "", "Lang");
                if (System.IO.Directory.Exists(dir))
                    foreach (var f in System.IO.Directory.GetFiles(dir, "*.txt"))
                    {
                        string lang = Path.GetFileNameWithoutExtension(f);
                        using (var r = new StreamReader(f))
                        {
                            var t = Parse(r);
                            if (!Tables.TryGetValue(lang, out var existing)) Tables[lang] = existing = new Dictionary<string, string>();
                            foreach (var kv in t) existing[kv.Key] = kv.Value;
                        }
                    }
            }
            catch (Exception ex) { Log.Warn("Lang override folder: " + ex.Message); }
            foreach (var kv in Tables) Log.Info("Strings for " + kv.Key + ": " + kv.Value.Count);
        }

        private static Dictionary<string, string> Parse(StreamReader r)
        {
            var table = new Dictionary<string, string>();
            string line;
            while ((line = r.ReadLine()) != null)
            {
                line = line.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                table[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim().Replace("\\n", "\n");
            }
            return table;
        }

        /// <summary>The game's locale code ("en", "zh", "pt-BR", ...), "en" before the game is up.</summary>
        public static string LangCode
        {
            get
            {
                try
                {
                    string code = LocHelper.GetCurrentLocaleCode();
                    return string.IsNullOrEmpty(code) ? "en" : code;
                }
                catch { return "en"; }
            }
        }

        private static bool TryGet(string key, out string s)
        {
            s = null;
            string code = LangCode;
            if (Tables.TryGetValue(code, out var t) && t.TryGetValue(key, out s)) return true;
            int dash = code.IndexOfAny(new[] { '-', '_', '(' });
            if (dash > 0 && Tables.TryGetValue(code.Substring(0, dash), out t) && t.TryGetValue(key, out s)) return true;
            return Tables.TryGetValue("en", out var en) && en.TryGetValue(key, out s);
        }

        public static string T(string key, params object[] args)
        {
            if (!TryGet(key, out string s))
            {
                RateLimited.Warn("loc:" + key, "Missing string: " + key);
                return key;
            }
            if (args != null && args.Length > 0)
            {
                try { s = string.Format(s, args); }
                catch (FormatException) { Log.Warn("Bad format for string " + key); }
            }
            return s;
        }

        /// <summary>A unit word after a number ("credits"), in the form the game's language needs for n:
        /// "key_one", "key_few" (Polish and Russian 2 to 4, 22 to 24...) or "key".</summary>
        public static string Form(string key, long n)
        {
            string code = LangCode;
            string lang = (code.Length >= 2 ? code.Substring(0, 2) : code).ToLowerInvariant();
            long a = Math.Abs(n), m10 = a % 10, m100 = a % 100;
            bool few = m10 >= 2 && m10 <= 4 && (m100 < 12 || m100 > 14);
            string cat;
            switch (lang)
            {
                case "ja": case "zh": case "ko": cat = "other"; break;
                case "fr": case "pt": cat = a <= 1 ? "one" : "other"; break;
                case "ru": case "uk": cat = m10 == 1 && m100 != 11 ? "one" : few ? "few" : "other"; break;
                case "pl": cat = a == 1 ? "one" : few ? "few" : "other"; break;
                default: cat = a == 1 ? "one" : "other"; break;
            }
            if (cat != "other" && Has(key + "_" + cat)) return T(key + "_" + cat);
            return T(key);
        }

        /// <summary>Count-aware lookup: "key_1" when n is 1 and that string exists.</summary>
        public static string N(string key, long n) => n == 1 && Has(key + "_1") ? T(key + "_1", n) : T(key, n);

        public static bool Has(string key) => TryGet(key, out _);
    }
}
