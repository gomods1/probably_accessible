using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Nav;
using TMPro;
using UnityEngine;

namespace ProbablyAccessible.Screens
{
    /// <summary>The credits: each heading is a section, each role one line with everybody who had it.</summary>
    internal sealed class CreditsScreen : NavScreen
    {
        public CreditsScreen() { CustomWindowScreen.Dedicated.Add(CreditsUI.WINDOW_ID); }

        public override string Key => "credits";
        public override string Name => CreditsUI.frame != null && CreditsUI.frame.headerTitle != null ? UiWalk.Read(CreditsUI.frame.headerTitle) : "";
        public override bool IsActive() => CreditsUI.IsOpen && CreditsUI.frame != null && SpecializationScreen.IsTop(CreditsUI.window);
        public override float RefreshInterval => 1f;

        public override void Build(List<NavSection> sections)
        {
            NavSection sec = null;
            int n = 0;
            foreach (Transform c in CreditsUI.frame.content)
            {
                if (!c.gameObject.activeSelf) continue;
                var text = c.GetComponent<TMP_Text>();
                if (c.name == "SectionTitle" && text != null)
                {
                    sec = new NavSection("cr:" + sections.Count, () => UiWalk.Read(text));
                    sections.Add(sec);
                }
                else if (sec == null) continue;
                else if (text != null)
                    foreach (var line in TextClean.Lines(text.text)) Line(sec, n++, line);
                else if (c.name.EndsWith("Rows"))
                {
                    // Role on the left, name on the right; a row without a role has one more name for the role above.
                    string role = null;
                    var names = new List<string>();
                    foreach (Transform r in c)
                    {
                        string left = Cell(r, "Role"), name = Cell(r, "Name");
                        if (left.Length > 0 && names.Count > 0) { Line(sec, n++, Credit(role, names)); names.Clear(); }
                        if (left.Length > 0) role = left;
                        names.Add(name);
                    }
                    if (names.Count > 0) Line(sec, n++, Credit(role, names));
                }
            }
            var close = new NavSection("actions", () => Loc.T("sec_actions"));
            close.Add(new NavItem { Key = "close", Label = () => Loc.T("ui_close"), Activate = () => Back() });
            sections.Add(close);
        }

        private static string Cell(Transform row, string name)
        {
            var t = row.Find(name);
            var tmp = t != null ? t.GetComponent<TMP_Text>() : null;
            return tmp != null ? TextClean.Clean(tmp.text) : "";
        }

        private static string Credit(string role, List<string> names) => (string.IsNullOrEmpty(role) ? "" : role + ": ") + string.Join(", ", names);

        private static void Line(NavSection sec, int n, string s) => sec.Add(new NavItem { Key = "l:" + n, Label = () => s, IsText = true });

        public override bool Back()
        {
            var b = CreditsUI.frame != null ? CreditsUI.frame.backButton : null;
            if (b != null && b.isActiveAndEnabled) UiWalk.Click(b);
            else CreditsUI.Close();
            return true;
        }
    }
}
