using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Nav;
using UnityEngine;
using UnityEngine.UI;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// The reputation panel (ReputationUIManager): one item per faction with its standing and score; its details
    /// list the faction's perks from best to worst, each with the score it needs, whether it is active, and what it does.
    /// </summary>
    internal static class ReputationPanel
    {
        public static void Install()
        {
            Panels.Titlers.Add(go => Is(go) ? Loc.T("panel_reputation") : null);
            Panels.Readers.Add(Read);
        }

        private static bool Is(GameObject go) => ReputationUIManager.Instance != null && go == ReputationUIManager.Instance.uiPanel;

        private static bool Read(GameObject go, NavSection sec)
        {
            if (!Is(go)) return false;
            string kp = sec.Key + "/";
            foreach (var r in PlayerStore.Instance.storeReputations)
            {
                var rep = r;
                sec.Add(new NavItem
                {
                    Key = kp + "rep:" + rep.factionId,
                    Label = () => Loc.T("rep_line", TextClean.Clean(rep.factionDisplay), TextClean.Clean(StoreReputation.GetReputationStatus(rep.GetReputation())), rep.GetReputationExact().ToString("0.##")),
                    Details = () => Perks(rep),
                    IsText = true,
                });
            }
            // The info icon and the close button.
            var panel = go.transform.Find("Panel");
            var info = panel != null ? panel.Find("infoIcon") : null;
            if (info != null) UiWalk.Collect(info.gameObject, sec, true, null, kp);
            var close = panel != null ? panel.Find("CloseButton")?.GetComponent<Button>() : null;
            if (close != null) sec.Add(UiWalk.ButtonItem(close, kp, () => Loc.T("ui_close")));
            return true;
        }

        private static List<string> Perks(StoreReputation rep)
        {
            var list = new List<StoreReputationPerk>(rep.perks);
            list.Sort((a, b) => b.perkThreshold.CompareTo(a.perkThreshold));
            var lines = new List<string>();
            foreach (var p in list)
            {
                bool on = p.isUnlocked || p.isAlwaysActive;
                string head = Loc.T("rep_perk", TextClean.Clean(p.GetLocalizedPerkName()), p.perkThreshold, Loc.T(on ? "rep_active" : "rep_inactive"));
                string desc = TextClean.Clean(p.GetLocalizedDescription());
                lines.Add(string.IsNullOrEmpty(desc) ? head : head + ". " + desc);
            }
            return lines;
        }
    }
}
