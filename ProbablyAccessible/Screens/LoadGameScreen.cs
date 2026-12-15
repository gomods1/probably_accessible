using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Game;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Speech;

namespace ProbablyAccessible.Screens
{
    /// <summary>
    /// Load Game (LoadGameUI, a virtualized list of save plates). Read from the game's own entry list and save
    /// previews, so every save is reachable whether or not its plate is on screen. Enter on a save opens its
    /// choices: load the latest, load an earlier day, duplicate, delete (the game asks to confirm).
    /// </summary>
    internal sealed class LoadGameScreen : NavScreen
    {
        public LoadGameScreen()
        {
            CustomWindowScreen.Dedicated.Add(LoadGameUI.WINDOW_ID);
            Navigator.AutoFocus.Add("dialog");
        }

        public override string Key => "load_game";
        public override string Name => LoadGameUI.frame != null && LoadGameUI.frame.headerTitle != null ? UiWalk.Read(LoadGameUI.frame.headerTitle) : Loc.T("scr_load_game");

        public override bool IsActive() => LoadGameUI.IsOpen && LoadGameUI.frame != null && SpecializationScreen.IsTop(LoadGameUI.window);

        public override string Message() => LoadGameUI.entries.Count == 0 ? Loc.T("no_saves") : null;

        private static string Mm(string key, string def, params object[] args)
        {
            try { return TextClean.Clean(LocHelper.GetLocalizedOrDefault("MainMenu", key, def, args)); } catch { return def; }
        }

        public override void Build(List<NavSection> sections)
        {
            var f = LoadGameUI.frame;
            if (f.dialogRoot != null && f.dialogRoot.activeInHierarchy)
            {
                var d = new NavSection("dialog:" + UiWalk.Read(f.dialogTitle), () => UiWalk.Read(f.dialogTitle));
                d.Add(UiWalk.TextItem(f.dialogText, "dlg"));
                if (f.dialogConfirm?.button != null && f.dialogConfirm.button.gameObject.activeInHierarchy) d.Add(UiWalk.ButtonItem(f.dialogConfirm.button, "dlg"));
                if (f.dialogCancel?.button != null && f.dialogCancel.button.gameObject.activeInHierarchy) d.Add(UiWalk.ButtonItem(f.dialogCancel.button, "dlg"));
                d.Back = () => LoadGameUI.OnDialogCancel();
                sections.Add(d);
                return; // the dialog is modal inside the window
            }

            var saves = new NavSection("saves", () => Loc.T("sec_saves")) { EmptyText = Loc.T("no_saves") };
            foreach (int id in LoadGameUI.entries)
            {
                int slot = id;
                saves.Add(new NavItem
                {
                    Key = "slot:" + slot,
                    Label = () => SlotLabel(slot),
                    Activate = () => OpenSlotMenu(slot),
                });
            }
            sections.Add(saves);

            var act = new NavSection("actions", () => Loc.T("sec_actions"));
            if (f.discoverButton != null && f.discoverButton.gameObject.activeInHierarchy) act.Add(UiWalk.ButtonItem(f.discoverButton, "", () => UiWalk.ButtonLabel(f.discoverButton.gameObject)));
            if (f.backButton != null && f.backButton.gameObject.activeInHierarchy) act.Add(UiWalk.ButtonItem(f.backButton, "", () => Loc.T("ui_back")));
            sections.Add(act);
        }

        private static string SlotLabel(int slot)
        {
            var p = SaveUIManager.GetPreview(slot);
            if (p == null) return Loc.T("save_unreadable", slot);
            try
            {
                return TextClean.Clean(p.GetDisplayName()) + ", " + TextClean.Clean(LoadGameUI.DayAndMoney(p.dayCount, p.credit)) + ", " + p.lastSaveDateTime.ToString(LoadGameUI.DATE_FORMAT);
            }
            catch { return Loc.T("save_unreadable", slot); }
        }

        private static void OpenSlotMenu(int slot)
        {
            OverlayMenu.Open(SlotLabel(slot), () =>
            {
                var list = new List<NavItem>
                {
                    OverlayMenu.Entry("latest", () => Mm("load_latest", "Load Latest"), () => LoadGameUI.OnLoadClicked(slot, null)),
                };
                List<SaveHistoryEntry> history = null;
                try { history = SaveFiles.LoadHistory(slot); } catch { }
                if (history != null)
                    foreach (var h in history)
                    {
                        var e = h;
                        list.Add(OverlayMenu.Entry("h:" + e.file, () => Loc.T("load_earlier", TextClean.Clean(LoadGameUI.DayAndMoney(e.dayCount, e.credit)), e.saveDateTime.ToString(LoadGameUI.DATE_FORMAT)),
                            () => LoadGameUI.OnLoadClicked(slot, e.file, e.version)));
                    }
                list.Add(OverlayMenu.Entry("dup", () => Loc.T("save_duplicate"), () => LoadGameUI.OnDuplicateClicked(slot)));
                list.Add(OverlayMenu.Entry("del", () => Loc.T("save_delete"), () => LoadGameUI.OnDeleteClicked(slot)));
                return list;
            }, () => LoadGameUI.IsOpen);
        }

        public override List<string> HelpLines() => new List<string> { Loc.T("help_load") };

        public override bool Back()
        {
            var f = LoadGameUI.frame;
            if (f?.backButton != null && f.backButton.isActiveAndEnabled) { UiWalk.Click(f.backButton); return true; }
            LoadGameUI.Close();
            return true;
        }
    }
}
