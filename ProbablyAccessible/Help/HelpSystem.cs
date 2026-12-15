using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Nav;

namespace ProbablyAccessible.Help
{
    /// <summary>F1 help: what this screen is for and its keys first, then the keys that work everywhere.</summary>
    internal static class HelpSystem
    {
        public static List<string> Lines()
        {
            var l = new List<string>();
            try
            {
                var own = Navigator.Current?.HelpLines();
                if (Settings.DebugLog) Log.Info("Help for " + (Navigator.Current?.Key ?? "none") + ": " + (own?.Count ?? -1));
                if (own != null) l.AddRange(own);
            }
            catch (System.Exception ex) { Log.Warn("Help lines: " + ex); }
            l.Add(Loc.T("help_nav"));
            l.Add(Loc.T("help_buffers"));
            l.Add(Loc.T("help_f1"));
            return l;
        }
    }
}
