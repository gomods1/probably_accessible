using ProbablyAccessible.Core;
using ProbablyAccessible.Nav;
using UnityEngine;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// The conversation recorder (RecorderUIManager): today's dialogue, read from PlayerStore.dialogHistory, one line
    /// per item, a marker between conversations. Focus starts on the first line of the latest conversation.
    /// </summary>
    internal static class RecorderPanel
    {
        public static void Install() => Panels.Readers.Add(Read);

        private static bool Read(GameObject go, NavSection sec)
        {
            var m = RecorderUIManager.Instance;
            if (m == null || go != m.UIPanel) return false;
            string kp = sec.Key + "/";
            sec.EmptyText = Loc.T("recorder_empty");
            var hist = PlayerStore.Instance.dialogHistory;
            int n = 0;
            string lastStart = null;
            bool startNext = true;
            foreach (var h in hist)
            {
                if (h == "---")
                {
                    if (n > 0) sec.Add(new NavItem { Key = kp + "sep" + n, Label = () => Loc.T("recorder_sep"), IsText = true });
                    n++;
                    startNext = true;
                    continue;
                }
                string line = TextClean.Clean(h);
                if (string.IsNullOrEmpty(line)) continue;
                string key = kp + "l" + n++;
                if (startNext) { lastStart = key; startNext = false; }
                sec.Add(new NavItem { Key = key, Label = () => line, IsText = true });
            }
            sec.DefaultItemKey = lastStart;
            // Only the close button would remain: say the recorder is empty first.
            if (lastStart == null) sec.Add(new NavItem { Key = kp + "empty", Label = () => Loc.T("recorder_empty"), IsText = true });
            // The panel's own buttons (dock, close), after the lines.
            foreach (var b in go.GetComponentsInChildren<UnityEngine.UI.Button>(false))
                if (b.name.Contains("Close")) sec.Add(UiWalk.ButtonItem(b, kp, () => Loc.T("ui_close")));
            return true;
        }
    }
}
