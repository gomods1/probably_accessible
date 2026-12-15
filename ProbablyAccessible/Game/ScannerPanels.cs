using System;
using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Speech;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// The labeler (one label per editable feature, named after the feature; changing it says the new label and price)
    /// and the three testers (aquascan, chem scanner, water strip): what the test found, what the label says, then
    /// the rest of the panel. Each closes through its manager's own method, so the labeler's Repeat keeps working.
    /// </summary>
    internal static class ScannerPanels
    {
        public static void Install()
        {
            Panels.Titlers.Add(Title);
            Panels.Readers.Add(ReadLabeler);
            Panels.Readers.Add(ReadScanner);
            Panels.Closers.Add(Close);
        }

        private static LabelerUIManager Lab => LabelerUIManager.Instance;
        private static WaterScannerUIManager Aqua => WaterScannerUIManager.Instance;
        private static ChemScannerUIManager Chem => ChemScannerUIManager.Instance;
        private static WaterStripUIManager Strip => WaterStripUIManager.Instance;

        private static bool IsLab(GameObject go) => Lab != null && go == Lab.panel;
        private static bool IsAqua(GameObject go) => Aqua != null && go == Aqua.panel;
        private static bool IsChem(GameObject go) => Chem != null && go == Chem.panel;
        private static bool IsStrip(GameObject go) => Strip != null && go == Strip.panel;

        private static string Title(GameObject go)
        {
            try
            {
                if (IsLab(go)) return Loc.T("panel_labeler", Lab.curItem != null ? Items.Name(Lab.curItem) : "");
                GameItem it = IsAqua(go) ? Aqua.currentWaterContainer : IsChem(go) ? Chem.currentScannedItem : IsStrip(go) ? Strip.currentWaterContainer : null;
                if (it != null) return Loc.T("panel_scan", Items.Name(it));
            }
            catch { }
            return null;
        }

        private static bool Close(GameObject go)
        {
            if (IsLab(go)) { Lab.CloseUI(); return true; }
            if (IsAqua(go)) { Aqua.Close(); return true; }
            if (IsChem(go)) { Chem.Close(); return true; }
            if (IsStrip(go)) { Strip.Close(); return true; }
            return false;
        }

        // ---------------------------------------------------------------- labeler

        private static bool ReadLabeler(GameObject go, NavSection sec)
        {
            if (!IsLab(go)) return false;
            string kp = sec.Key + "/";
            var els = go.GetComponentsInChildren<LabelerElement>(false);
            for (int i = 0; i < els.Length; i++)
            {
                var el = els[i];
                string cat = el.GetCategory();
                sec.Add(new NavItem
                {
                    Key = kp + "lab:" + cat,
                    Label = () => UiWalk.Read(el.featureName) + ": " + Caption(el) + ", " + Loc.T("role_dropdown") + ", "
                                  + Loc.T("nav_of", el.dropdown.value + 1, el.dropdown.options.Count),
                    Details = () =>
                    {
                        var d = new List<string>();
                        string cur = UiWalk.Read(el.currentFeatureDisplay);
                        if (!string.IsNullOrEmpty(cur)) d.Add(Loc.T("lab_was", cur));
                        try
                        {
                            var f = el.thisFeature;
                            if (f != null && f.IsFeatureDiscovered()) d.Add(Loc.T("lab_truth", TextClean.Clean(f.GetBaseRealDisplay())));
                        }
                        catch { }
                        d.Add(Loc.T("lab_options"));
                        foreach (var o in el.dropdown.options) d.Add(TextClean.Clean(o.text));
                        return d;
                    },
                    AdjustSpeaks = true,
                    Adjust = dir =>
                    {
                        int next = Mathf.Clamp(el.dropdown.value + dir, 0, el.dropdown.options.Count - 1);
                        if (next == el.dropdown.value) return true;
                        // The game's own handler sets the label, clears an exposure and plays the sound.
                        el.dropdown.SetValueWithoutNotify(next);
                        el.OnDropdownValueChanged();
                        var item = Lab.curItem;
                        SpeechOut.Focus(Caption(el) + (item != null ? ". " + Items.Summary(item) : ""));
                        return true;
                    },
                });
            }
            if (Lab.repeatButton != null && Lab.repeatButton.activeInHierarchy)
            {
                var b = Lab.repeatButton.GetComponent<Button>();
                if (b != null) sec.Add(UiWalk.ButtonItem(b, kp, () => Loc.T("lab_repeat")));
            }
            foreach (var b in go.GetComponentsInChildren<Button>(false))
                if (b.name.Contains("Close")) sec.Add(UiWalk.ButtonItem(b, kp, () => Loc.T("ui_close")));
            return true;
        }

        private static string Caption(LabelerElement el)
        {
            var o = el.dropdown.options;
            int v = el.dropdown.value;
            return v >= 0 && v < o.Count ? TextClean.Clean(o[v].text) : "";
        }

        // ---------------------------------------------------------------- testers

        private static bool ReadScanner(GameObject go, NavSection sec)
        {
            TMP_Text name = null, tested, label, cont = null, vol = null, purity = null;
            if (IsAqua(go)) { tested = Aqua.testedTMP; label = Aqua.labelTMP; cont = Aqua.contaminantTMP; }
            else if (IsChem(go)) { name = Chem.productNameTMP; tested = Chem.testedTMP; label = Chem.labelTMP; cont = Chem.contaminantTMP; vol = Chem.totalVolumeTMP; }
            else if (IsStrip(go)) { tested = Strip.testedTMP; label = Strip.labelTMP; purity = Strip.purityTMP; }
            else return false;
            string kp = sec.Key + "/";
            var used = new HashSet<GameObject>();
            void Joined(string key, TMP_Text t)
            {
                if (t == null) return;
                used.Add(t.gameObject);
                var tt = t;
                sec.Add(new NavItem
                {
                    Key = kp + key,
                    // "[Tested]\n80.00%\nHigh quality water" reads as one line: "Tested: 80.00%, High quality water".
                    Label = () =>
                    {
                        var lines = TextClean.Lines(tt.text);
                        if (lines.Count == 0) return Loc.T("scan_blank", key);
                        string head = lines[0].Trim('[', ']', ' ');
                        lines.RemoveAt(0);
                        return lines.Count == 0 ? head : head + ": " + string.Join(", ", lines);
                    },
                    IsText = true,
                });
            }
            if (name != null) { used.Add(name.gameObject); var n = name; sec.Add(new NavItem { Key = kp + "name", Label = () => UiWalk.Read(n), IsText = true }); }
            // An empty container leaves the screen blank: say so once instead of reading empty fields.
            if (tested != null && label != null && TextClean.Lines(tested.text).Count == 0 && TextClean.Lines(label.text).Count == 0)
            {
                used.Add(tested.gameObject); used.Add(label.gameObject);
                sec.Add(new NavItem { Key = kp + "blank", Label = () => Loc.T("scan_screen_blank"), IsText = true });
            }
            else
            {
                Joined("tested", tested);
                Joined("label", label);
            }
            if (purity != null) { used.Add(purity.gameObject); var p = purity; sec.Add(new NavItem { Key = kp + "purity", Label = () => { string s = UiWalk.Read(p); return string.IsNullOrEmpty(s) ? s : Loc.T("scan_purity", s); }, IsText = true }); }
            if (cont != null)
            {
                used.Add(cont.gameObject);
                int i = 0;
                foreach (var l in TextClean.Lines(cont.text)) { string line = l; sec.Add(new NavItem { Key = kp + "cont" + (i++), Label = () => line, IsText = true }); }
            }
            if (vol != null) { used.Add(vol.gameObject); var v = vol; sec.Add(new NavItem { Key = kp + "vol", Label = () => UiWalk.Read(v), IsText = true }); }
            // Effect rows, Confront, Match and Close, as the panel shows them.
            UiWalk.Collect(go, sec, true, g => used.Contains(g), kp + "rest");
            return true;
        }
    }
}
