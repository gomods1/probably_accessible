using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Game;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Speech;
using UnityEngine.UI;

namespace ProbablyAccessible.Screens
{
    /// <summary>
    /// New game, step 1: the specialization (starting scenario). The list comes from the game's own scenario list,
    /// not the paged strip, so every scenario is reachable. Enter picks one and moves focus to Continue.
    /// </summary>
    internal sealed class SpecializationScreen : NavScreen
    {
        public SpecializationScreen() { CustomWindowScreen.Dedicated.Add(NewGameSpecializationUI.WINDOW_ID); }

        public override string Name => Loc.T("scr_specialization");
        public override bool IsActive() => NewGameSpecializationUI.IsOpen && NewGameSpecializationUI.frame != null && IsTop(NewGameSpecializationUI.window);

        internal static bool IsTop(CustomUIWindow w) => w != null && Windows.TopCustom(Windows.IsModalLayer) == w;

        public override string Message()
        {
            var s = NewGameSpecializationUI.Selected;
            return s != null ? Loc.T("ng_current", s.GetTitle()) : null;
        }

        public override string DefaultItem()
        {
            var s = NewGameSpecializationUI.Selected;
            return s != null ? "sc:" + s.id : null;
        }

        public override void Build(List<NavSection> sections)
        {
            var list = new NavSection("scenarios", () => Loc.T("sec_specializations"));
            var scenarios = NewGameSpecializationUI.scenarios;
            for (int i = 0; i < scenarios.Count; i++)
            {
                var sc = scenarios[i];
                int idx = i;
                list.Add(new NavItem
                {
                    Key = "sc:" + sc.id,
                    Target = sc,
                    Label = () =>
                    {
                        string l = sc.GetTitle();
                        string tag = sc.GetTag();
                        if (!string.IsNullOrEmpty(tag)) l += ", " + tag;
                        if (NewGameSpecializationUI.selected == idx) l += ", " + Loc.T("state_selected");
                        if (!sc.CanStart()) l += ", " + Loc.T("state_unavailable");
                        return l;
                    },
                    Details = () =>
                    {
                        var d = new List<string>();
                        d.AddRange(TextClean.Lines(sc.GetDescription()));
                        var sw = sc.GetStartWith();
                        if (sw.Count > 0)
                        {
                            d.Add(Loc.T("ng_start_with"));
                            foreach (var s in sw) d.Add(s);
                        }
                        if (sc.skipIntro) d.Add(LocHelper.GetLocalizedMainMenu("new_intro_unavailable"));
                        return d;
                    },
                    Activate = () =>
                    {
                        NewGameSpecializationUI.OnSlotClicked(idx.ToString());
                        SpeechOut.Focus(Loc.T("ng_chosen", sc.GetTitle()));
                        Navigator.FocusSection("actions");
                    },
                });
            }
            sections.Add(list);

            var f = NewGameSpecializationUI.frame;
            var act = new NavSection("actions", () => Loc.T("sec_actions"));
            act.Add(UiWalk.ButtonItem(f.continueButton, "", () => Loc.T("ng_continue_with", NewGameSpecializationUI.Selected?.GetTitle() ?? "")));
            act.Add(UiWalk.ButtonItem(f.backButton, "", () => Loc.T("ui_back")));
            sections.Add(act);
        }

        public override bool Back() { UiWalk.Click(NewGameSpecializationUI.frame.backButton); return true; }
    }

    /// <summary>
    /// New game, step 2: starting perks. Two lists (chosen, available) from the game's data; Enter adds or removes a
    /// perk with the game's own rules (point budget, incompatible perks); the counters are the screen's message and
    /// are spoken after every change.
    /// </summary>
    internal sealed class PerksScreen : NavScreen
    {
        public PerksScreen() { CustomWindowScreen.Dedicated.Add(NewGamePerksUI.WINDOW_ID); }

        public override string Name => Loc.T("scr_perks");
        public override bool IsActive() => NewGamePerksUI.IsOpen && NewGamePerksUI.frame != null && SpecializationScreen.IsTop(NewGamePerksUI.window);

        private static string Counters()
        {
            var f = NewGamePerksUI.frame;
            return UiWalk.Read(f.pointsCounter) + ". " + UiWalk.Read(f.perksCounter);
        }

        public override string Message()
        {
            var f = NewGamePerksUI.frame;
            return UiWalk.Read(f.instruction) + ". " + Counters();
        }

        private static string Cost(StartingPerk p) => NewGamePerkTooltip.CostLabel(p.cost);

        private static List<string> PerkDetails(StartingPerk p)
        {
            var d = new List<string> { Cost(p) };
            foreach (var line in (p.GetLocalizedDescription() ?? "").Split('\n'))
                if (line.Trim().Length > 0) d.Add(line.Trim());
            var by = NewGamePerksUI.LockedBy(p);
            if (by != null && !NewGamePerksUI.IsSelected(p.id))
                d.Add(LocHelper.GetLocalizedOrDefault("MainMenu", "new_perk_locked_by", "Locked by perk: {0}", by.GetLocalizedDisplayName()));
            return d;
        }

        public override void Build(List<NavSection> sections)
        {
            var chosen = new NavSection("chosen", () => Loc.T("sec_perks_chosen")) { EmptyText = Loc.T("ng_no_perks") };
            foreach (var p in NewGamePerksUI.SelectedPerks)
            {
                var perk = p;
                chosen.Add(new NavItem
                {
                    Key = "c:" + perk.id,
                    Target = perk,
                    Label = () => perk.GetLocalizedDisplayName() + ", " + Cost(perk),
                    Details = () => PerkDetails(perk),
                    Activate = () => Toggle(perk),
                });
            }
            sections.Add(chosen);

            var avail = new NavSection("available", () => Loc.T("sec_perks_available"));
            foreach (var p in NewGamePerksUI.sorted)
            {
                var perk = p;
                avail.Add(new NavItem
                {
                    Key = "a:" + perk.id,
                    Target = perk,
                    Label = () =>
                    {
                        string l = perk.GetLocalizedDisplayName() + ", " + Cost(perk);
                        if (NewGamePerksUI.IsSelected(perk.id)) l += ", " + Loc.T("state_chosen");
                        else if (NewGamePerksUI.IsLocked(perk)) l += ", " + Loc.T("state_locked");
                        return l;
                    },
                    Details = () => PerkDetails(perk),
                    Activate = () => Toggle(perk),
                });
            }
            sections.Add(avail);

            var f = NewGamePerksUI.frame;
            var act = new NavSection("actions", () => Loc.T("sec_actions"));
            act.Add(new NavItem { Key = "counters", Label = Counters, IsText = true });
            act.Add(UiWalk.ButtonItem(f.continueButton, "", () => Loc.T("ng_continue")));
            act.Add(UiWalk.ButtonItem(f.backButton, "", () => Loc.T("ui_back")));
            sections.Add(act);
        }

        public override string DefaultSection() => NewGamePerksUI.firstRun ? "actions" : "available";
        public override string DefaultItem() => NewGamePerksUI.firstRun && NewGamePerksUI.frame?.continueButton != null ? "b:" + NewGamePerksUI.frame.continueButton.GetInstanceID() : null;

        private static void Toggle(StartingPerk perk)
        {
            if (NewGamePerksUI.firstRun)
            {
                SpeechOut.Focus(UiWalk.Read(NewGamePerksUI.frame.instruction));
                return;
            }
            var sel = NewGamePerksUI.SelectedPerks;
            if (NewGamePerksUI.IsSelected(perk.id))
            {
                sel.RemoveAll(p => p.id == perk.id);
                NewGameUIElements.PlayClick();
                NewGamePerksUI.HideTooltip();
                NewGamePerksUI.Rebuild();
                SpeechOut.Focus(Loc.T("ng_perk_removed", perk.GetLocalizedDisplayName()) + ". " + Counters());
                return;
            }
            var by = NewGamePerksUI.LockedBy(perk);
            if (by != null)
            {
                SpeechOut.Focus(Loc.T("ng_perk_locked", by.GetLocalizedDisplayName()));
                return;
            }
            sel.Add(perk);
            NewGameUIElements.PlayClick();
            NewGamePerksUI.HideTooltip();
            NewGamePerksUI.Rebuild();
            string warn = NewGamePerksUI.CanStart() ? "" : ". " + Loc.T("ng_perks_over");
            SpeechOut.Focus(Loc.T("ng_perk_added", perk.GetLocalizedDisplayName()) + ". " + Counters() + warn);
        }

        public override bool Back() { UiWalk.Click(NewGamePerksUI.frame.backButton); return true; }
    }

    /// <summary>New game, step 3: difficulty plates (with every effect line), the two options, Start.</summary>
    internal sealed class DifficultyScreen : NavScreen
    {
        public DifficultyScreen() { CustomWindowScreen.Dedicated.Add(NewGameDifficultyUI.WINDOW_ID); }

        public override string Name => Loc.T("scr_difficulty");
        public override bool IsActive() => NewGameDifficultyUI.IsOpen && NewGameDifficultyUI.frame != null && SpecializationScreen.IsTop(NewGameDifficultyUI.window);

        public override string Message()
        {
            var d = NewGameDifficultyUI.Selected;
            return d != null ? Loc.T("ng_current", d.GetTitle()) : null;
        }

        public override string DefaultItem()
        {
            var d = NewGameDifficultyUI.Selected;
            return d != null ? "d:" + d.id : null;
        }

        public override void Build(List<NavSection> sections)
        {
            var list = new NavSection("difficulties", () => Loc.T("sec_difficulties"));
            var all = NewGameDifficultyUI.difficulties;
            for (int i = 0; i < all.Count; i++)
            {
                var d = all[i];
                int idx = i;
                list.Add(new NavItem
                {
                    Key = "d:" + d.id,
                    Target = d,
                    Label = () =>
                    {
                        string l = d.GetTitle();
                        string sub = d.GetSubtitle();
                        if (!string.IsNullOrEmpty(sub)) l += ", " + sub;
                        if (NewGameDifficultyUI.selected == idx) l += ", " + Loc.T("state_selected");
                        return l;
                    },
                    Details = () => Difficulty.GetEffectLines(d),
                    Activate = () =>
                    {
                        NewGameDifficultyUI.OnPlateClicked(idx.ToString());
                        SpeechOut.Focus(Loc.T("ng_chosen", d.GetTitle()));
                        Navigator.FocusSection("actions");
                    },
                });
            }
            sections.Add(list);

            var f = NewGameDifficultyUI.frame;
            var opt = new NavSection("options", () => Loc.T("sec_options"));
            opt.Add(Checkbox(f.skipIntro, () => NewGameData.Instance.skipIntro, "skip", LocHelper.GetLocalizedMainMenu("main_skip_intro_tooltip")));
            opt.Add(Checkbox(f.endless, () => NewGameData.Instance.endlessMode, "endless", LocHelper.GetLocalizedMainMenu("main_endless_mode_tooltip")));
            sections.Add(opt);

            var act = new NavSection("actions", () => Loc.T("sec_actions"));
            act.Add(UiWalk.ButtonItem(f.continueButton, "", () => UiWalk.Read(f.continueLabel) + ", " + (NewGameDifficultyUI.Selected?.GetTitle() ?? "")));
            act.Add(UiWalk.ButtonItem(f.backButton, "", () => Loc.T("ui_back")));
            sections.Add(act);
        }

        private static NavItem Checkbox(NewGameCheckbox cb, System.Func<bool> on, string key, string tip)
        {
            return new NavItem
            {
                Key = "cb:" + key,
                Label = () => UiWalk.Read(cb.label) + ", " + Loc.T("role_checkbox") + ", " + Loc.T(on() ? "state_checked" : "state_unchecked")
                              + (cb.button.interactable ? "" : ", " + Loc.T("state_unavailable")),
                Details = () => TextClean.Lines(tip),
                Activate = () => UiWalk.Click(cb.button),
            };
        }

        public override bool Back() { UiWalk.Click(NewGameDifficultyUI.frame.backButton); return true; }
    }
}
