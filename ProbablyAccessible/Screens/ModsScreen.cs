using System.Collections.Generic;
using System.Linq;
using ProbablyAccessible.Core;
using ProbablyAccessible.Game;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Speech;
using TMPro;
using UnityEngine;

namespace ProbablyAccessible.Screens
{
    /// <summary>
    /// The game's Modding page (ModUIManager). On screen: two columns of mods, the chosen mod's facts beside them and
    /// buttons that act on the chosen mod. Here: one list (active mods in load order, then the inactive ones), each mod's
    /// facts in its details, Enter for what can be done with it; then the search, then the page's own buttons.
    /// Focusing a mod chooses it in the game too, so the page shows what is being read.
    /// </summary>
    internal sealed class ModsScreen : NavScreen
    {
        private static readonly Dictionary<string, bool> Was = new Dictionary<string, bool>();
        private static List<string> _notes = new List<string>();
        // Where focus was: a dialog opened from here brings the player back to it.
        private static string _sec, _item;

        private static ModUIManager M => ModUIManager.Instance;
        private static bool Open => M != null && Windows.Active(M.panel);

        public override string Key => "mods";
        public override string Name => Loc.T("scr_mods");
        public override bool IsActive() => Open && M.handle != null && M.handle.IsAlive;

        public override string Message()
        {
            int all = M.rows.Count;
            var l = new List<string> { all == 0 ? Loc.T("mods_none") : Loc.T("mods_count", all, M.rows.Count(r => IsOn(r.mod))) };
            l.AddRange(Notes());
            return string.Join(" ", l);
        }

        public override string DefaultSection() => _sec ?? (M.rows.Count == 0 ? "actions" : null);
        public override string DefaultItem() => _item;

        public override void OnEnter() => _notes = Notes();
        public override void OnExit() { if (!Open) { _sec = _item = null; Was.Clear(); } }

        private static bool IsOn(LoadedMod m) => ModUIManager.IsActive(m);
        private static string NameOf(LoadedMod m) => TextClean.Clean(string.IsNullOrEmpty(m.Manifest.Name) ? m.Manifest.ID : m.Manifest.Name);

        /// <summary>The page's own notes, when shown: restart needed, downloads running, the state of the safety list.</summary>
        private static List<string> Notes()
        {
            var l = new List<string>();
            foreach (var id in new[] { "restart_note", "downloads_note", "trust_note" })
            {
                var e = M?.handle?.Get(id);
                if (e == null || !e.IsAlive || e.text == null || !e.root.activeSelf) continue;
                string s = TextClean.Clean(e.text.text);
                if (s.Length > 0) l.Add(s);
            }
            return l;
        }

        private static List<ModUIManager.Row> Shown()
        {
            var on = M.activeModLayoutObject != null ? M.activeModLayoutObject.transform : null;
            return M.rows.Where(r => r.element != null && r.element.gameObject.activeSelf)
                .OrderBy(r => r.element.transform.parent == on ? 0 : 1).ThenBy(r => r.element.transform.GetSiblingIndex()).ToList();
        }

        /// <summary>Every active mod in load order, the search ignored.</summary>
        private static List<ModUIManager.Row> Order()
            => M.rows.Where(r => r.element != null && r.element.transform.parent == M.activeModLayoutObject.transform)
                .OrderBy(r => r.element.transform.GetSiblingIndex()).ToList();

        public override void Build(List<NavSection> sections)
        {
            Watch();
            var list = new NavSection("list", () => Loc.T("sec_mods")) { EmptyText = Loc.T(M.rows.Count == 0 ? "mods_none_short" : "mods_no_match") };
            foreach (var r in Shown())
            {
                var row = r;
                string id = row.mod.Manifest.ID;
                list.Add(new NavItem
                {
                    Key = "mod:" + id,
                    Label = () => Label(row),
                    Details = () => Facts(row.mod),
                    OnFocus = () => { Remember("list", "mod:" + id); if (M.selectedModID != id) M.SelectMod(id); },
                    Activate = () => OpenMenu(row),
                    Target = row.element.gameObject,
                });
            }
            sections.Add(list);

            var search = M.handle.Get("search");
            if (search?.input != null)
            {
                var s = new NavSection("search", () => Loc.T("sec_mods_search"));
                var field = s.Add(UiWalk.InputItem(search.input));
                field.Label = () => Read(search.input.placeholder as TMP_Text) + ", " + Loc.T("role_edit") + ", " + (search.input.text.Length == 0 ? Loc.T("state_blank") : search.input.text);
                field.Details = () => new List<string> { M.IsFiltering ? Loc.T("mods_matches", Shown().Count, M.rows.Count) : Loc.T("mods_search_help") };
                field.OnFocus = () => Remember("search", field.Key);
                sections.Add(s);
            }

            var act = new NavSection("actions", () => Loc.T("sec_actions"));
            AddButton(act, "open_folder", "mods_folder_help");
            AddButton(act, "workshop", "mods_workshop_help");
            AddButton(act, "autosort", "mods_autosort_help");
            act.Add(new NavItem { Key = "close", Label = () => Loc.T("ui_close"), Activate = Close });
            sections.Add(act);
        }

        public override string TypingResult(TMP_InputField field) => M.IsFiltering ? Loc.T("mods_matches", Shown().Count, M.rows.Count) : null;

        private static void Remember(string sec, string item) { _sec = sec; _item = item; }
        private static string Read(TMP_Text t) => t != null ? TextClean.Clean(t.text) : "";

        private static void AddButton(NavSection sec, string id, string help)
        {
            var e = M.handle.Get(id);
            if (e?.button == null || !e.IsAlive) return;
            var i = UiWalk.ButtonItem(e.button);
            i.Key = id;
            i.Details = () => new List<string> { Loc.T(help) };
            i.OnFocus = () => Remember("actions", id);
            sec.Add(i);
        }

        private static string Label(ModUIManager.Row r)
        {
            var parts = new List<string> { NameOf(r.mod) };
            if (IsOn(r.mod))
            {
                var order = Order();
                parts.Add(order.Count > 1 ? Loc.T("mods_active_at", order.IndexOf(r) + 1, order.Count) : Loc.T("mods_active"));
            }
            else parts.Add(Loc.T("mods_inactive"));
            parts.Add(Loc.T(ModUIManager.IsWorkshopMod(r.mod) ? "mods_from_workshop" : "mods_from_folder"));
            if (ModUIManager.GetModIssue(r.mod) != null) parts.Add(Loc.T("mods_has_warning"));
            return string.Join(", ", parts);
        }

        /// <summary>What the row's warning icon and the panel beside the list say about a mod.</summary>
        private static List<string> Facts(LoadedMod mod)
        {
            var l = new List<string>();
            var m = mod.Manifest;
            string issue = ModUIManager.GetModIssue(mod);
            if (issue != null) foreach (var s in TextClean.Lines(issue)) l.Add(Loc.T("mods_warning", s));
            l.Add(TextClean.Clean(ModUIManager.InfoLine("ui_mods_author", m.Author)));
            l.Add(TextClean.Clean(ModUIManager.InfoLine("ui_mods_mod_version", m.ModVersion)));
            l.Add(TextClean.Clean(ModUIManager.InfoLine("ui_mods_game_versions", m.GameVersions.Count == 0 ? "-" : string.Join(", ", m.GameVersions))));
            // The same lines ModUIManager.ShowMod / ShowTrust write, made here: the details are read before the page turns to this mod.
            if (m.Builds.Count > 0)
                l.Add(TextClean.Clean(m.ActiveBuild != null
                    ? ModUIManager.InfoLineOrDefault("ui_mods_build_version", "Build in use: for game {0} and later", m.ActiveBuild.MinGameVersion)
                    : ModUIManager.InfoLineOrDefault("ui_mods_build_default", "Build in use: default, with another one ready for game {0}", ModUIManager.LowestBuildVersion(m))));
            if (!ModUIManager.IsWorkshopMod(mod) && mod.ShadowedWorkshopId != 0) l.Add(TextClean.Clean(LocHelper.GetLocalizedUI("ui_mods_local_override")));
            l.Add(TextClean.Clean(ModUIManager.InfoLineOrDefault("ui_mods_capabilities", "Capabilities: {0}", m.Capabilities.Count == 0
                ? LocHelper.GetLocalizedUIOrDefault("ui_mods_capabilities_none", "none")
                : string.Join(", ", ModCapability.Order(m.Capabilities).Select(ModCapability.DisplayName)))));
            var needed = ModUIManager.PrerequisiteCapabilities(m);
            if (needed.Count > 0)
                l.Add(TextClean.Clean(ModUIManager.InfoLineOrDefault("ui_mods_capabilities_required", "Capabilities of its dependencies: {0}",
                    string.Join(", ", needed.Select(ModCapability.DisplayName)))));
            string trust = TextClean.Clean(ModUIManager.TrustLine(mod) ?? "");
            if (trust.Length > 0 && !l.Any(x => x.Contains(trust))) l.Add(trust);
            foreach (var p in m.Prerequisites)
            {
                var dep = ModLoader.Mods.Find(x => x.Manifest.ID == p);
                string state = dep == null ? "mods_dep_missing" : dep.LoadError != null ? "mods_dep_failed" : IsOn(dep) ? "mods_active" : "mods_inactive";
                l.Add(Loc.T("mods_needs", dep != null ? NameOf(dep) : p, Loc.T(state)));
            }
            l.AddRange(TextClean.Lines(m.Description));
            if (ModUIManager.IsWorkshopMod(mod) || (mod.Sprites != null && mod.Sprites.ContainsKey("preview"))
                || (!string.IsNullOrEmpty(mod.FolderPath) && System.IO.File.Exists(System.IO.Path.Combine(mod.FolderPath, "preview.png")))) l.Add(Loc.T("mods_picture"));
            return l;
        }

        private static void OpenMenu(ModUIManager.Row row)
        {
            var mod = row.mod;
            string id = mod.Manifest.ID;
            M.SelectMod(id);
            OverlayMenu.Open(NameOf(mod), () =>
            {
                var l = new List<NavItem>();
                AddEntry(l, id, "review");
                AddEntry(l, id, "activate");
                if (IsOn(mod))
                {
                    l.Add(OverlayMenu.Entry("earlier", () => Loc.T("mods_earlier"), () => Move(row, -1), () => !M.IsFiltering && Order().IndexOf(row) > 0));
                    l.Add(OverlayMenu.Entry("later", () => Loc.T("mods_later"), () => Move(row, 1), () => !M.IsFiltering && Order().IndexOf(row) < Order().Count - 1));
                }
                AddEntry(l, id, "settings", () => Loc.T("mods_settings"));
                AddEntry(l, id, "workshop_page", () => Loc.T("mods_page"));
                AddEntry(l, id, "devmode");
                if (ModUIManager.SubscriptionId(mod) != 0) AddEntry(l, id, "unsubscribe", () => Loc.T("mods_unsubscribe"));
                return l;
            }, () => Open && M.selectedModID == id && row.element != null);
        }

        /// <summary>One of the page's buttons for the chosen mod, as a menu entry. Left out while the page hides it.</summary>
        private static void AddEntry(List<NavItem> l, string modId, string id, System.Func<string> label = null)
        {
            var e = M.handle.Get(id);
            if (e?.button == null || !e.IsAlive || !e.root.activeSelf) return;
            l.Add(OverlayMenu.Entry(id, label ?? (() => UiWalk.ButtonLabel(e.button.gameObject)), () =>
            {
                if (M.selectedModID != modId) M.SelectMod(modId);
                // Turning developer mode on takes the player's own click; turning it off does not.
                if (id == "devmode" && ModTrust.Get(modId)?.developerMode == false) { RealClick.Ask(e.button.transform as RectTransform); return; }
                UiWalk.Click(e.button);
            }, () => e.button != null && e.button.interactable));
        }

        /// <summary>Dragging a mod up or down the active column.</summary>
        private static void Move(ModUIManager.Row row, int dir)
        {
            var order = Order();
            int i = order.IndexOf(row), j = i + dir;
            if (i < 0 || j < 0 || j >= order.Count) return;
            row.element.transform.SetSiblingIndex(order[j].element.transform.GetSiblingIndex());
            M.OnModOrderChanged();
            SpeechOut.Focus(Loc.T("mods_moved", NameOf(row.mod), j + 1, order.Count));
        }

        /// <summary>Changes the page only shows: a mod changing columns, a note appearing under the buttons.</summary>
        private static void Watch()
        {
            foreach (var r in M.rows)
            {
                string id = r.mod.Manifest.ID;
                bool on = IsOn(r.mod);
                if (Was.TryGetValue(id, out bool was) && was != on) SpeechOut.Event(Loc.T(on ? "mods_now_active" : "mods_now_inactive", NameOf(r.mod)));
                Was[id] = on;
            }
            var now = Notes();
            foreach (var n in now) if (!_notes.Contains(n)) SpeechOut.Event(n);
            _notes = now;
        }

        private static void Close()
        {
            if (MainMenuUIController.Instance != null) MainMenuUIController.Instance.CloseModPanel();
            else M.ClosePanel();
        }

        public override bool Back() { Close(); return true; }

        public override List<string> HelpLines() => new List<string> { Loc.T("help_mods") };
    }

    /// <summary>A mod's settings window (ModConfigWindow): the same rows as the game's options, then its two buttons.</summary>
    internal sealed class ModSettingsScreen : CustomWindowScreen
    {
        protected override bool Claim(CustomUIWindow w) => w.id.StartsWith(ModConfigWindow.WINDOW_ID_PREFIX);
        public override string Name => Loc.T("mods_settings_of", Windows.Title(W));

        public override void Build(List<NavSection> sections)
        {
            var scroll = W.root.GetComponentInChildren<UnityEngine.UI.ScrollRect>(false);
            if (scroll != null) OptionsScreen.ReadRows(scroll.content, sections, () => Name);
            var act = new NavSection("actions", () => Loc.T("sec_actions"));
            AddButton(act, "apply", () => Note() ?? Loc.T("mods_applied"));
            AddButton(act, "reset", () => Loc.T("mods_reset"));
            act.Add(new NavItem { Key = "close", Label = () => Loc.T("ui_close"), Activate = Close });
            sections.Add(act);
        }

        private string Note()
        {
            var e = W?.Get("restart_note");
            return e != null && e.IsAlive && e.text != null && e.root.activeSelf ? Loc.T("mods_applied") + " " + TextClean.Clean(e.text.text) : null;
        }

        private void AddButton(NavSection sec, string id, System.Func<string> result)
        {
            var e = W.Get(id);
            if (e?.button == null || !e.IsAlive) return;
            var i = UiWalk.ButtonItem(e.button);
            i.Key = id;
            i.Activate = () => { UiWalk.Click(e.button); Later.Run(0.1f, () => SpeechOut.Focus(result())); };
            sec.Add(i);
        }
    }

    /// <summary>
    /// The boxes the game lays over a menu outside its window system: the warning when the Modding page opens, the
    /// question before a mod with capabilities is activated, the refusal, and the beta branch notice at startup.
    /// The box's texts are the message; its controls are the items, with the texts before them to read again.
    /// </summary>
    internal sealed class MenuDialogScreen : NavScreen
    {
        private GameObject _root;
        private string _kind;
        private List<string> _said;

        public override string Key => "menudialog:" + _kind;
        public override string Name { get { var t = Title(); return t != null ? UiWalk.Read(t) : Loc.T("scr_notice"); } }

        public override bool IsActive()
        {
            _root = null;
            if (ModRefusalUI.IsOpen) { _root = ModRefusalUI.backdrop; _kind = "refusal"; }
            else if (ModEnablePromptUI.IsOpen) { _root = ModEnablePromptUI.backdrop; _kind = "prompt"; }
            else if (ModWarningUI.IsOpen) { _root = ModWarningUI.backdrop; _kind = "warning"; }
            else if (BetaNotice.root != null) { _root = BetaNotice.root; _kind = "beta"; }
            return _root != null && _root.activeInHierarchy;
        }

        private TMP_Text Title()
        {
            if (_root == null) return null;
            foreach (var t in _root.GetComponentsInChildren<TMP_Text>(false)) if (t.name.StartsWith("header")) return t;
            return null;
        }

        private List<NavItem> Items()
        {
            var tmp = new NavSection("box", () => Name);
            var title = Title();
            UiWalk.Collect(_root, tmp, true, go => title != null && go == title.gameObject);
            // The box is built anew when the Workshop answers: keys by place, so focus stays where it was.
            int t = 0, c = 0;
            var approve = ModEnablePromptUI.IsOpen ? ModEnablePromptUI.activateButton : null;
            foreach (var i in tmp.Items)
            {
                i.Key = i.IsText ? "text:" + t++ : "ctl:" + c++;
                if (approve != null && i.Target as GameObject == approve.gameObject) i.Activate = () => RealClick.Ask(approve);
            }
            return tmp.Items;
        }

        private static List<string> Texts(List<NavItem> items) => items.Where(i => i.IsText).Select(i => i.SafeLabel()).ToList();

        public override void OnEnter() => _said = null;

        public override string Message()
        {
            _said = Texts(Items());
            // Separate lines on screen: a line without its own full stop gets one, or they run together in speech.
            return string.Join(" ", _said.Select(x => x.Length > 0 && (char.IsLetterOrDigit(x[x.Length - 1]) || x[x.Length - 1] == ')') ? x + "." : x));
        }

        public override void Build(List<NavSection> sections)
        {
            var items = Items();
            if (_said != null)
            {
                var now = Texts(items);
                foreach (var s in now) if (!_said.Contains(s)) SpeechOut.Event(s);
                _said = now;
            }
            var sec = new NavSection("box", () => Loc.T("sec_answers"));
            foreach (var i in items) sec.Add(i);
            sections.Add(sec);
        }

        public override string DefaultSection() => "box";
        public override string DefaultItem() => "ctl:0";

        public override bool Back()
        {
            if (_kind == "refusal") { ModRefusalUI.Close(); return true; }
            if (_kind == "prompt") { ModEnablePromptUI.Close(); return true; }
            if (_kind == "beta") { BetaNotice.Close(); return true; }
            // The warning can only be accepted.
            SpeechOut.Focus(Loc.T("dialog_must_answer"));
            return true;
        }
    }
}
