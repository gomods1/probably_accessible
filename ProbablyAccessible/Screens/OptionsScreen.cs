using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Game;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Speech;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProbablyAccessible.Screens
{
    /// <summary>
    /// The game's options window (GameOptionUIManager): one section per heading (Gameplay, Audio, Display, Dialogue,
    /// Key binds), each setting read as its label with the control's value, its info icon in the details. A key binding
    /// waits for the next key while it captures: the mod lets every key through then. The mod's own settings are the
    /// last section (rule: mod settings live in the game's options).
    /// </summary>
    internal sealed class OptionsScreen : NavScreen
    {
        public OptionsScreen()
        {
            CustomWindowScreen.Dedicated.Add(GameOptionUIManager.WINDOW_ID);
        }

        private static CustomUIWindow W => GameOptionUIManager.Instance != null ? GameOptionUIManager.Instance.window : null;

        public override string Key => "options";
        public override string Name => Windows.Title(W);
        public override bool IsActive() => W != null && W.IsAlive && W.IsVisible && SpecializationScreen.IsTop(W);

        public override void Build(List<NavSection> sections)
        {
            var root = W.root.transform;
            Transform content = null;
            foreach (var sr in root.GetComponentsInChildren<ScrollRect>(false)) { content = sr.content; break; }
            if (content != null) ReadRows(content, sections, () => Name);

            // Apply and close.
            var act = new NavSection("actions", () => Loc.T("sec_actions"));
            foreach (var b in root.GetComponentsInChildren<Button>(false))
            {
                if (content != null && b.transform.IsChildOf(content)) continue;
                if (W.frame != null && b == W.frame.closeButton) continue;
                if (b.name == "CloseButton") continue;
                act.Add(UiWalk.ButtonItem(b, "act"));
            }
            var close = W.frame != null ? W.frame.closeButton : null;
            if (close == null) foreach (var b in root.GetComponentsInChildren<Button>(false)) if (b.name == "CloseButton") close = b;
            if (close != null) act.Add(UiWalk.ButtonItem(close, "act", () => Loc.T("ui_close")));
            sections.Add(act);

            sections.Add(ModSettings());
        }

        /// <summary>Rows of an options window: a header starts a section, each other row is a label and its control.</summary>
        internal static void ReadRows(Transform content, List<NavSection> sections, System.Func<string> topName)
        {
            NavSection sec = null;
            for (int i = 0; i < content.childCount; i++)
            {
                var row = content.GetChild(i);
                if (!row.gameObject.activeInHierarchy) continue;
                TMP_Text header = null, label = null;
                GameObject control = null;
                foreach (Transform c in row)
                {
                    if (!c.gameObject.activeInHierarchy) continue;
                    if (c.name.StartsWith("header_")) header = c.GetComponent<TMP_Text>();
                    else if (c.name.StartsWith("label_value_")) continue; // a slider's value display; the slider reads its value
                    else if (c.name.StartsWith("label_")) label = c.GetComponent<TMP_Text>();
                    else if (c.GetComponent<Toggle>() != null || c.GetComponent<Slider>() != null || c.GetComponent<TMP_Dropdown>() != null || c.GetComponent<TMP_InputField>() != null || c.GetComponent<Button>() != null) control = c.gameObject;
                }
                if (header != null)
                {
                    var h = header;
                    sec = new NavSection("opt:" + h.name, () => UiWalk.Read(h));
                    sections.Add(sec);
                    continue;
                }
                if (control == null) continue;
                if (sec == null) { sec = new NavSection("opt:top", topName); sections.Add(sec); }
                sec.Add(Row(control, label));
            }
        }

        private static NavItem Row(GameObject control, TMP_Text label)
        {
            var item = UiWalk.ControlItem(control, "row:");
            if (item == null) return null;
            var baseLabel = item.Label;
            var lab = label;
            bool keybind = control.name.StartsWith("button_key_");
            item.Label = () =>
            {
                string name = lab != null ? UiWalk.Read(lab) : "";
                if (keybind)
                {
                    string id = control.name.Substring("button_".Length);
                    if (KeyBindHelper.IsCapturing && KeyBindHelper.CapturingOptionId == id) return name + ", " + Loc.T("opt_press_key");
                    var t = control.GetComponentInChildren<TMP_Text>();
                    return name + ", " + Loc.T("opt_key", t != null ? UiWalk.Read(t) : "");
                }
                // A slider with a value display: say what the game shows (3 days, 50%).
                var valueText = control.transform.parent != null ? control.transform.parent.Find("label_value_" + control.name.Substring(control.name.IndexOf('_') + 1)) : null;
                if (control.GetComponent<Slider>() != null && valueText != null && valueText.gameObject.activeInHierarchy)
                    return name + ", " + Loc.T("role_slider") + ", " + UiWalk.Read(valueText.GetComponent<TMP_Text>())
                           + (control.GetComponent<Slider>().interactable ? "" : ", " + Loc.T("state_unavailable"));
                // The control's own reading starts with the text nearest to it: replace that with the row's label.
                string v = baseLabel();
                string near = UiWalk.LabelNear(control);
                if (!string.IsNullOrEmpty(near) && v.StartsWith(near)) v = v.Substring(near.Length).TrimStart(',', ' ');
                return string.IsNullOrEmpty(name) ? v : name + ", " + v;
            };
            var baseDetails = item.Details;
            item.Details = () =>
            {
                var d = new List<string>();
                if (lab != null) d.AddRange(UiWalk.Tip(lab.gameObject));
                var bd = baseDetails?.Invoke();
                if (bd != null) foreach (var x in bd) if (!d.Contains(x)) d.Add(x);
                return d;
            };
            return item;
        }

        // ---------------------------------------------------------------- the mod's own settings

        private static NavSection ModSettings()
        {
            var sec = new NavSection("mod", () => Loc.T("opt_mod_section"));
            sec.Add(Toggle("interrupt", "opt_interrupt", () => Settings.InterruptOnFocus, v => Settings.InterruptOnFocus = v));
            sec.Add(Toggle("position", "opt_position", () => Settings.SayPosition, v => Settings.SayPosition = v));
            sec.Add(Toggle("dialogue", "opt_read_dialogue", () => Settings.ReadDialogue, v => Settings.ReadDialogue = v));
            sec.Add(Toggle("clients", "opt_announce_clients", () => Settings.AnnounceClients, v => Settings.AnnounceClients = v));
            sec.Add(Toggle("looks", "opt_describe_clients", () => Settings.DescribeClients, v => Settings.DescribeClients = v));
            sec.Add(Toggle("notes", "opt_read_notifications", () => Settings.ReadNotifications, v => Settings.ReadNotifications = v));
            sec.Add(Toggle("hints", "opt_read_hints", () => Settings.ReadHints, v => Settings.ReadHints = v));
            sec.Add(Toggle("money", "opt_money", () => Settings.AnnounceMoney, v => Settings.AnnounceMoney = v));
            sec.Add(Toggle("live", "opt_live", () => Settings.LiveReadings, v => Settings.LiveReadings = v));
            sec.Add(Toggle("worth", "opt_worth", () => Settings.WorthOnFocus, v => Settings.WorthOnFocus = v));
            sec.Add(new NavItem
            {
                Key = "mod:help",
                Label = () => Loc.T("xh_open", ExtraHelpScreen.On, ExtraHelpScreen.Count) + ", " + Loc.T("role_button"),
                Details = () => new List<string> { Loc.T("xh_note") },
                Activate = ExtraHelpScreen.Open,
            });
            return sec;
        }

        // Back from the Extra help page: to its button, not to the top of the options.
        private static float _returnUntil = -1f;
        internal static void ReturnToHelp() => _returnUntil = Time.unscaledTime + 2f;
        public override string DefaultSection() => Time.unscaledTime < _returnUntil ? "mod" : null;
        public override string DefaultItem() => Time.unscaledTime < _returnUntil ? "mod:help" : null;

        private static NavItem Toggle(string key, string loc, System.Func<bool> get, System.Action<bool> set)
        {
            return new NavItem
            {
                Key = "mod:" + key,
                Label = () => Loc.T(loc) + ", " + Loc.T("role_checkbox") + ", " + Loc.T(get() ? "state_checked" : "state_unchecked"),
                Details = () => Loc.Has(loc + "_help") ? new List<string> { Loc.T(loc + "_help") } : null,
                Activate = () => { set(!get()); Settings.Save(); }, // the navigator says the changed label
            };
        }

        public override List<string> HelpLines() => new List<string> { Loc.T("help_options") };

        public override bool Back()
        {
            if (KeyBindHelper.IsCapturing) return true;
            W?.Close();
            return true;
        }
    }
}
