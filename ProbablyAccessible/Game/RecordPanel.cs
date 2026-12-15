using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using ProbablyAccessible.Core;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Patches;
using TMPro;
using UnityEngine;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// The security record (RecordUIManager, opened by the intel file): the risk first (evidence level, projected
    /// sentence), then the suspected crimes one per line with their amounts in credits, the operation, the recommended
    /// action, the case officer, the officer's note, the static profile, and Close. Values are the panel's own texts,
    /// filled by RecordUIManager.Init when it opens (the same snapshot a sighted player reads); each is labelled with
    /// the prefab's own label cell beside it, or a Lang label when that cell is empty. Closing is in Documents.Close.
    /// </summary>
    internal static class RecordPanel
    {
        public static void Install()
        {
            Panels.Titlers.Add(go => Is(go) ? Title() : null);
            Panels.Readers.Add(Read);
            PatchAll.Hook(typeof(RecordUIManager), "OpenUI", typeof(RecordPanel), prefix: nameof(OpenPre), postfix: nameof(OpenPost));
        }

        private static RecordUIManager M => RecordUIManager.Instance;

        private static bool Is(GameObject go)
        {
            try { return M != null && go != null && go == M.UIPanel; }
            catch { return false; }
        }

        private static string Title()
        {
            string s = null;
            try { s = TextClean.Clean(LocHelper.GetLocalizedItem("item_intel_sec_name")); } catch { }
            return string.IsNullOrEmpty(s) ? Loc.T("record_title") : s;
        }

        private static bool Read(GameObject go, NavSection sec)
        {
            if (!Is(go)) return false;
            var m = M;
            string kp = sec.Key + "/";
            Field(sec, kp + "evidence", m.evidenceLevelTMP, "record_evidence", Evidence);
            Field(sec, kp + "sentence", m.projectSentanceTMP, "record_sentence", null);
            Crimes(sec, kp, m.suspectedCrimeTMP);
            Field(sec, kp + "operation", m.activeOperationTMP, "record_operation", null);
            Field(sec, kp + "action", m.recommandActionTMP, "record_action", Commas);
            Field(sec, kp + "officer", m.officerNameTMP, "record_officer", null);
            Field(sec, kp + "note", m.officerNoteTMP, "record_note", null);
            Profile(go, sec, kp);
            sec.Add(new NavItem { Key = kp + "close", Label = () => Loc.T("ui_close"), Activate = () => M.CloseUI(), Target = go });
            return true;
        }

        private static void Field(NavSection sec, string key, TMP_Text value, string langLabel, Func<string, string> format)
        {
            if (value == null) return;
            sec.Add(new NavItem
            {
                Key = key,
                Label = () =>
                {
                    string v = TextClean.Clean(value.text);
                    if (string.IsNullOrEmpty(v)) v = Loc.T("state_blank");
                    else if (format != null) v = format(v);
                    return Loc.T("record_line", LabelOf(value, langLabel), v);
                },
                IsText = true,
                Target = value.gameObject,
            });
        }

        /// <summary>"45/100" (SecData.GetEvidenceLevelDisplay) read as "45 out of 100"; "N/A" stays as the game wrote it.</summary>
        private static string Evidence(string v)
        {
            var m = Regex.Match(v, "^(\\d+)\\s*/\\s*100$");
            return m.Success ? Loc.T("record_evidence_value", m.Groups[1].Value) : v;
        }

        /// <summary>SecData.GetAction joins the actions with a bare comma.</summary>
        private static string Commas(string v) => Regex.Replace(v, ",(?=\\S)", ", ");

        /// <summary>
        /// One item per line of SecData.GetSuspectedCrimeDisplay: "Crime (amount credits)" lines, then the total line.
        /// The credits icon becomes the word through TextClean.
        /// </summary>
        private static void Crimes(NavSection sec, string kp, TMP_Text tmp)
        {
            if (tmp == null) return;
            var lines = TextClean.Lines(tmp.text);
            string label = LabelOf(tmp, "record_crimes");
            if (lines.Count == 0)
            {
                sec.Add(new NavItem { Key = kp + "crime:0", Label = () => Loc.T("record_line", label, Loc.T("record_none_listed")), IsText = true, Target = tmp.gameObject });
                return;
            }
            for (int i = 0; i < lines.Count; i++)
            {
                int n = i;
                sec.Add(new NavItem
                {
                    Key = kp + "crime:" + n,
                    Label = () =>
                    {
                        var now = TextClean.Lines(tmp.text);
                        string line = n < now.Count ? now[n] : "";
                        return n == 0 ? Loc.T("record_line", LabelOf(tmp, "record_crimes"), line) : line;
                    },
                    IsText = true,
                    Target = tmp.gameObject,
                });
            }
        }

        /// <summary>
        /// The label printed beside a value: the record is a grid of cells, each value cell preceded by its label cell
        /// (Grid (2)/Cell (6) "EVIDENCE LEVEL", Cell (7) the value). Falls back to the mod's label.
        /// </summary>
        private static string LabelOf(TMP_Text value, string langKey)
        {
            try
            {
                var cell = value.transform.parent;
                var grid = cell != null ? cell.parent : null;
                if (grid != null)
                {
                    int i = cell.GetSiblingIndex();
                    if (i > 0)
                        foreach (var t in grid.GetChild(i - 1).GetComponentsInChildren<TMP_Text>(false))
                        {
                            string s = UiWalk.Read(t);
                            if (!string.IsNullOrEmpty(s)) return s;
                        }
                }
            }
            catch { }
            return Loc.T(langKey);
        }

        /// <summary>The printed profile grid ("PROFILE", then name / value cells in pairs), as one line.</summary>
        private static void Profile(GameObject go, NavSection sec, string kp)
        {
            var grid = go.transform.Find("Grid");
            if (grid == null || !grid.gameObject.activeInHierarchy) return;
            sec.Add(new NavItem
            {
                Key = kp + "profile",
                Label = () =>
                {
                    var texts = new List<string>();
                    foreach (var t in grid.GetComponentsInChildren<TMP_Text>(false))
                    {
                        if (!UiWalk.TextVisible(t)) continue;
                        string s = UiWalk.Read(t);
                        if (!string.IsNullOrEmpty(s)) texts.Add(s);
                    }
                    if (texts.Count == 0) return Loc.T("record_profile");
                    string head = texts[0];
                    var pairs = new List<string>();
                    for (int i = 1; i + 1 < texts.Count; i += 2) pairs.Add(Loc.T("record_line", texts[i], texts[i + 1]));
                    if (texts.Count % 2 == 0) pairs.Add(texts[texts.Count - 1]);
                    return pairs.Count > 0 ? Loc.T("record_line", head, string.Join("; ", pairs)) : head;
                },
                IsText = true,
                Target = grid.gameObject,
            });
        }

        // ---------------------------------------------------------------- hooks

        private static bool _wasOpen;

        private static void OpenPre(RecordUIManager __instance)
        {
            try { _wasOpen = __instance.UIPanel != null && __instance.UIPanel.activeSelf; }
            catch { _wasOpen = false; }
        }

        /// <summary>Opening the record while it is open refreshes its texts silently: read it again.</summary>
        private static void OpenPost(RecordUIManager __instance)
        {
            try { if (_wasOpen) InspectionPanel.Refocus(__instance.UIPanel); }
            catch (Exception ex) { RateLimited.Warn("record:open", "Record refocus failed: " + ex.Message); }
        }
    }
}
