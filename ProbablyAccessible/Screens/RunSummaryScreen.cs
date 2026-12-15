using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Patches;
using ProbablyAccessible.Speech;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProbablyAccessible.Screens
{
    /// <summary>
    /// The end-of-run summary (RunSummaryUI, built in code after a game over): the scenario and ending, the tabs, the
    /// open tab's figures with each label joined to its value ("Days Survived: 3"), each chart as its numbers (the
    /// screen draws only bars), then the play time and Main Menu.
    /// </summary>
    internal sealed class RunSummaryScreen : NavScreen
    {
        private static GameObject Root => RunSummaryUI.root;

        public override string Key => "run_summary";
        public override string Name => Loc.T("scr_run_summary");
        public override bool IsActive() => Root != null && Root.activeInHierarchy;

        // ---------------------------------------------------------------- chart data, captured as the game builds them

        private struct ChartData { public List<int> Series; public int Start; }
        private static readonly Dictionary<string, ChartData> Charts = new Dictionary<string, ChartData>();

        public static void Install()
        {
            PatchAll.Hook(typeof(RunSummaryUI), "Chart", typeof(RunSummaryScreen), prefix: nameof(ChartPre));
        }

        private static void ChartPre(string title, List<int> series, int startDay)
        {
            try
            {
                if (series == null || series.Count == 0 || startDay < 0) return;
                Charts[TextClean.Clean(title)] = new ChartData { Series = new List<int>(series), Start = startDay };
            }
            catch { }
        }

        private static string ChartLine(string title, ChartData d)
        {
            var parts = new List<string>();
            int best = 0;
            for (int i = 0; i < d.Series.Count; i++)
            {
                if (d.Series[i] > d.Series[best]) best = i;
                parts.Add(Loc.T("sum_chart_day", d.Start + i, d.Series[i]));
            }
            return Loc.T("sum_chart", title, string.Join(", ", parts.ToArray()), d.Start + best, d.Series[best]);
        }

        // ---------------------------------------------------------------- reading

        // The header is the first item, spoken when the screen opens: no separate message.
        public override string Message() => null;

        /// <summary>Scenario, ending, difficulty: the first row of the panel.</summary>
        private static string Header()
        {
            var content = Content();
            if (content == null || content.childCount == 0) return null;
            var parts = new List<string>();
            foreach (var t in content.GetChild(0).GetComponentsInChildren<TMP_Text>(false))
            {
                string s = UiWalk.Read(t);
                if (!string.IsNullOrEmpty(s)) parts.Add(s);
            }
            return parts.Count > 0 ? string.Join(". ", parts.ToArray()) + "." : null;
        }

        private static Transform Content()
        {
            var r = Root;
            if (r == null) return null;
            var c = r.transform.Find("panel/content");
            return c;
        }

        public override void Build(List<NavSection> sections)
        {
            var head = new NavSection("sum:tabs", () => Loc.T("scr_run_summary"));
            head.Add(new NavItem { Key = "sum:header", Label = Header, IsText = true });
            var tabs = RunSummaryUI.tabs;
            for (int i = 0; tabs != null && i < tabs.Count; i++)
            {
                var tab = tabs[i];
                if (tab == null || tab.button == null) continue;
                int idx = i;
                head.Add(new NavItem
                {
                    Key = "sum:tab" + i,
                    Label = () =>
                    {
                        string n = tab.text != null ? UiWalk.Read(tab.text) : "";
                        return n + ", " + Loc.T("role_tab") + (tab.button.interactable ? "" : ", " + Loc.T("state_selected"));
                    },
                    Activate = () =>
                    {
                        if (tab.button.interactable) tab.button.onClick.Invoke();
                        // Rebuild first, so the page section announced is the new one.
                        Navigator.RefreshSoon(0.01f);
                        Later.Run(0.25f, () => Navigator.FocusSection("sum:page"));
                    },
                });
            }
            sections.Add(head);

            // The open page.
            GameObject page = null;
            foreach (var p in RunSummaryUI.pages) if (p != null && p.activeSelf) { page = p; break; }
            string pageName = "";
            for (int i = 0; tabs != null && i < tabs.Count; i++)
                if (tabs[i]?.button != null && !tabs[i].button.interactable && tabs[i].text != null) pageName = UiWalk.Read(tabs[i].text);
            var sec = new NavSection("sum:page", () => pageName) { EmptyText = Loc.T("panel_empty") };
            if (page != null)
            {
                var lines = new List<string>();
                Visit(page.transform, lines);
                int n = 0;
                foreach (var l in lines) { string s = l; sec.Add(new NavItem { Key = "sum:l" + (n++), Label = () => s, IsText = true }); }
            }
            sections.Add(sec);

            // The footer: play time and the buttons (Main Menu, Keep playing).
            var foot = new NavSection("sum:foot", () => Loc.T("sec_actions"));
            var content = Content();
            if (content != null && content.childCount > 0)
            {
                var last = content.GetChild(content.childCount - 1);
                foreach (Transform c in last)
                {
                    if (!c.gameObject.activeInHierarchy) continue;
                    var b = c.GetComponent<Button>();
                    if (b != null) { foot.Add(UiWalk.ButtonItem(b, "sum:")); continue; }
                    var t = c.GetComponent<TMP_Text>();
                    if (t != null) { string s = UiWalk.Read(t); if (!string.IsNullOrEmpty(s)) foot.Add(new NavItem { Key = "sum:time", Label = () => s, IsText = true }); }
                }
            }
            sections.Add(foot);
        }

        /// <summary>
        /// Texts of a page in reading order. A container holding only two or three texts is one figure: label, value
        /// and an optional note. A chart (its title is a captured chart) becomes one line of numbers.
        /// </summary>
        private static void Visit(Transform t, List<string> lines)
        {
            if (!t.gameObject.activeInHierarchy) return;
            var direct = new List<string>();
            bool deeper = false;
            foreach (Transform c in t)
            {
                if (!c.gameObject.activeInHierarchy) continue;
                var tmp = c.GetComponent<TMP_Text>();
                if (tmp != null) { string s = UiWalk.Read(tmp); if (!string.IsNullOrEmpty(s)) direct.Add(s); }
                else if (c.GetComponentInChildren<TMP_Text>(false) != null) deeper = true;
            }
            // A chart is a title over a row of bars and a row of day labels; a figure with the same title (the
            // overview's Estimated Total Wealth) has only its two texts.
            if (deeper && direct.Count > 0 && Charts.TryGetValue(direct[0], out var chart))
            {
                lines.Add(ChartLine(direct[0], chart));
                return;
            }
            // Two or three texts in one block (a figure, a faction's status and score, a legend entry): one line.
            var all = new List<string>();
            foreach (var tm in t.GetComponentsInChildren<TMP_Text>(false)) { string s = UiWalk.Read(tm); if (!string.IsNullOrEmpty(s)) all.Add(s); }
            if (all.Count >= 2 && all.Count <= 3 && t.GetComponentInChildren<Button>(false) == null)
            {
                lines.Add(all[0] + ": " + string.Join(", ", all.GetRange(1, all.Count - 1).ToArray()));
                return;
            }
            foreach (Transform c in t)
            {
                if (!c.gameObject.activeInHierarchy) continue;
                var tmp = c.GetComponent<TMP_Text>();
                if (tmp != null) { string s = UiWalk.Read(tmp); if (!string.IsNullOrEmpty(s)) lines.Add(s); }
                else Visit(c, lines);
            }
        }

    }
}
