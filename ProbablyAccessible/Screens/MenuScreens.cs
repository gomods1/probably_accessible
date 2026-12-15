using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Game;
using ProbablyAccessible.Nav;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProbablyAccessible.Screens
{
    /// <summary>The title screen: its column of buttons, then the language choice and the Discord link.</summary>
    internal sealed class MainMenuScreen : NavScreen
    {
        public override string Name => Loc.T("scr_main_menu");

        public override bool IsActive()
        {
            var m = MainMenuUIController.Instance;
            // The black fade before a scene load: the menu is still alive but is going away.
            return m != null && m.isActiveAndEnabled && EmporiumEntry.Instance == null && !(m.blackscreen != null && m.blackscreen.gameObject.activeInHierarchy);
        }

        public override string Message()
        {
            var m = MainMenuUIController.Instance;
            return m != null && m.versionTMP != null ? UiWalk.Read(m.versionTMP) : null;
        }

        public override void Build(List<NavSection> sections)
        {
            var m = MainMenuUIController.Instance;
            var canvas = m.localeDropdown != null ? m.localeDropdown.transform.parent : null;
            var menu = new NavSection("menu", () => Loc.T("sec_menu"));
            var other = new NavSection("lang", () => Loc.T("sec_language"));
            if (canvas != null)
            {
                foreach (var b in canvas.GetComponentsInChildren<Button>(false))
                {
                    if (!UiWalk.Visible(b.gameObject)) continue;
                    if (b.GetComponentInParent<TMP_Dropdown>() != null) continue;
                    // The Discord link sits in its own group; it is an outside link, so it goes last.
                    if (b.transform.parent != null && b.transform.parent.name.Contains("Demo")) continue;
                    menu.Add(UiWalk.ButtonItem(b));
                }
                if (m.localeDropdown != null && UiWalk.Visible(m.localeDropdown.gameObject))
                {
                    var dd = UiWalk.DropdownItem(m.localeDropdown);
                    var baseLabel = dd.Label;
                    dd.Label = () => Loc.T("sec_language") + ", " + baseLabel();
                    other.Add(dd);
                }
                foreach (var b in canvas.GetComponentsInChildren<Button>(false))
                    if (UiWalk.Visible(b.gameObject) && b.transform.parent != null && b.transform.parent.name.Contains("Demo"))
                        other.Add(UiWalk.ButtonItem(b));
            }
            sections.Add(menu);
            if (other.Items.Count > 0) sections.Add(other);
            var pic = new NavSection("picture", () => Loc.T("sec_picture"));
            pic.Add(new NavItem { Key = "picture", Label = () => Loc.T("menu_picture"), IsText = true });
            sections.Add(pic);
        }
    }

    /// <summary>The welcome panel of the very first start: its text is the message, then the data sharing choice, the
    /// privacy policy link the game puts inside that choice, Discord and Close.</summary>
    internal sealed class WelcomeScreen : NavScreen
    {
        private static MainMenuUIController M => MainMenuUIController.Instance;

        public override string Key => "welcome";
        public override string Name => Text("WelcomeTitle") ?? Loc.T("scr_welcome");
        public override bool IsActive() => M != null && Windows.Active(M.welcomePanel);
        public override string Message() => Text("WelcomeBody");

        private static string Text(string name)
        {
            foreach (var t in M.welcomePanel.GetComponentsInChildren<TMP_Text>(false)) if (t.name == name) return UiWalk.Read(t);
            return null;
        }

        public override void Build(List<NavSection> sections)
        {
            var sec = new NavSection("welcome", () => Loc.T("sec_options"));
            var toggle = M.welcomePanelDataConsentToggle;
            Button policy = null;
            foreach (var b in toggle.GetComponentsInChildren<Button>(false)) policy = b;
            var consent = UiWalk.ToggleItem(toggle);
            var texts = toggle.GetComponentsInChildren<TMP_Text>(false);
            consent.Label = () => (texts.Length > 0 ? UiWalk.Read(texts[0]) : "") + ", " + Loc.T("role_checkbox") + ", " + Loc.T(toggle.isOn ? "state_checked" : "state_unchecked");
            sec.Add(consent);
            if (policy != null) sec.Add(UiWalk.ButtonItem(policy, "", () => Loc.T("welcome_privacy")));
            foreach (var b in M.welcomePanel.GetComponentsInChildren<Button>(false))
                if (b != policy && b.name != "XButton") sec.Add(UiWalk.ButtonItem(b)); // the corner X repeats Close
            var body = new NavItem { Key = "body", Label = () => Text("WelcomeBody") ?? "", IsText = true };
            sec.Items.Insert(0, body);
            sec.DefaultItemKey = consent.Key;
            sections.Add(sec);
        }

        public override bool Back() { M.CloseWelcomePanel(); return true; }
    }

    /// <summary>
    /// Yes/no style confirmations: GenericConfirmationUIManager, the ConfirmPanelUIManager instances of the main menu
    /// and the store. The question is the screen's message; the answers are the items.
    /// </summary>
    internal sealed class ConfirmScreen : NavScreen
    {
        private GameObject _panel;
        private TMP_Text _body;

        public override string Key => "Confirm:" + (_panel != null ? _panel.GetInstanceID().ToString() : "");
        public override string Name => Loc.T("scr_confirm");

        public override bool IsActive()
        {
            _panel = null; _body = null;
            var g = GenericConfirmationUIManager.Instance;
            if (g != null && Windows.Active(g.panel)) { _panel = g.panel; _body = g.bodyTMP; return true; }
            var mm = MainMenuUIController.Instance;
            if (mm != null && mm.confirmPanelUIManager != null && Windows.Active(mm.confirmPanelUIManager.panel))
            { _panel = mm.confirmPanelUIManager.panel; _body = mm.confirmPanelUIManager.bodyTMP; return true; }
            var st = StoreUIManager.Instance;
            if (st != null && st.confirmPanelUIManager != null && Windows.Active(st.confirmPanelUIManager.panel))
            { _panel = st.confirmPanelUIManager.panel; _body = st.confirmPanelUIManager.bodyTMP; return true; }
            return false;
        }

        public override string Message() => _body != null ? UiWalk.Read(_body) : null;

        public override void Build(List<NavSection> sections)
        {
            var sec = new NavSection("answers", () => Loc.T("sec_answers"));
            sec.Intro = null;
            foreach (var b in _panel.GetComponentsInChildren<Button>(false))
                if (UiWalk.Visible(b.gameObject)) sec.Add(UiWalk.ButtonItem(b));
            if (_body != null)
            {
                var msg = UiWalk.TextItem(_body);
                sec.Items.Insert(0, msg);
            }
            sections.Add(sec);
        }

        public override string DefaultSection() => "answers";
    }

    /// <summary>
    /// Any CustomUI window on a modal layer (menu, meta, overlay) that no dedicated screen claims: the new-game steps,
    /// load game, options, credits, travel. Reads the window in hierarchy order, close button last; Backspace closes.
    /// </summary>
    internal class CustomWindowScreen : NavScreen
    {
        protected CustomUIWindow W;

        public override string Key => "Win:" + (W != null ? W.id : "");
        public override string Name => W != null ? Windows.Title(W) : "";

        public override bool IsActive()
        {
            W = Windows.TopCustom(w => Windows.IsModalLayer(w) && Claim(w));
            return W != null;
        }

        /// <summary>Subclasses claim specific windows; the generic screen takes every one not claimed elsewhere.</summary>
        protected virtual bool Claim(CustomUIWindow w) => !Dedicated.Contains(w.id);

        /// <summary>Window ids with a dedicated screen.</summary>
        public static readonly HashSet<string> Dedicated = new HashSet<string>();

        public override void Build(List<NavSection> sections)
        {
            var sec = new NavSection("content", () => Name);
            // Some window prefabs put their content beside the frame's content root, so walk the whole window.
            var close = W.frame != null ? W.frame.closeButton : null;
            var title = W.frame != null ? W.frame.titleText : null;
            UiWalk.Collect(W.root, sec, true, go => (close != null && go == close.gameObject) || (title != null && go == title.gameObject));
            // Frame buttons outside the content (close) go last.
            if (close != null && UiWalk.Visible(close.gameObject)) sec.Add(UiWalk.ButtonItem(close, "", () => Loc.T("ui_close")));
            sec.Back = () => Close();
            sections.Add(sec);
        }

        protected void Close()
        {
            if (W == null) return;
            if (W.frame != null && W.frame.closeButton != null && W.frame.closeButton.isActiveAndEnabled) UiWalk.Click(W.frame.closeButton);
            else if (W.closeOnEscape) W.Close();
        }

        public override bool Back() { Close(); return true; }
    }
}

namespace ProbablyAccessible.Screens
{
    /// <summary>A scene panel (a GameObject switched on and off) read generically; Backspace runs <see cref="CloseAction"/>.</summary>
    internal sealed class PanelScreen : NavScreen
    {
        private readonly string _key;
        private readonly System.Func<GameObject> _panel;
        private readonly System.Func<string> _name;
        public System.Action CloseAction;
        public System.Func<string> MessageFn;
        /// <summary>Objects of the panel left out (a duplicate of another button).</summary>
        public System.Func<GameObject, bool> Skip;
        /// <summary>Plain texts of the panel are its message, spoken when it opens, and not items.</summary>
        public bool TextsAreMessage;

        public PanelScreen(string key, System.Func<string> name, System.Func<GameObject> panel)
        {
            _key = key; _name = name; _panel = panel;
        }

        public override string Key => "Panel:" + _key;
        public override string Name => _name();

        public override bool IsActive()
        {
            var p = SafePanel();
            return p != null && p.activeInHierarchy;
        }

        private GameObject SafePanel()
        {
            try { return _panel(); } catch { return null; }
        }

        public override string Message()
        {
            if (MessageFn != null) return MessageFn();
            if (!TextsAreMessage) return null;
            var tmp = new NavSection("m", _name);
            UiWalk.Collect(SafePanel(), tmp, true, Skip);
            var parts = new List<string>();
            foreach (var i in tmp.Items) if (i.IsText && i.Activate == null) parts.Add(i.SafeLabel());
            return parts.Count > 0 ? string.Join(" ", parts) : null;
        }

        public override void Build(List<NavSection> sections)
        {
            var sec = new NavSection("content", _name);
            UiWalk.Collect(SafePanel(), sec, true, Skip);
            if (TextsAreMessage) sec.Items.RemoveAll(i => i.IsText && i.Activate == null);
            if (CloseAction != null) sec.Back = CloseAction;
            sections.Add(sec);
        }

        public override bool Back()
        {
            if (CloseAction == null) return false;
            CloseAction();
            return true;
        }
    }
}
