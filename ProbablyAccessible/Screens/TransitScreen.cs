using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Game;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Speech;

namespace ProbablyAccessible.Screens
{
    /// <summary>
    /// The rapid transit map (TransitUI), going out at night. Every discovered place, whether it can be reached
    /// tonight, and the events running there (what they do and for how long). Enter picks a place and moves to Travel.
    /// </summary>
    internal sealed class TransitScreen : NavScreen
    {
        /// <summary>The colour of an event's title on its card (TransitUI.ToneColor): green, red or amber.</summary>
        private static string Tone(AfterhourEventDefinition e)
        {
            try
            {
                switch (e.GetTone())
                {
                    case AfterhourEventTone.Good: return Loc.T("transit_tone_good");
                    case AfterhourEventTone.Bad: return Loc.T("transit_tone_bad");
                    default: return Loc.T("transit_tone_mixed");
                }
            }
            catch { return Loc.T("transit_tone_mixed"); }
        }

        public TransitScreen()
        {
            CustomWindowScreen.Dedicated.Add(TransitUI.WINDOW_ID);
        }

        public override string Key => "transit";
        public override string Name => TransitUI.frame != null ? UiWalk.Read(TransitUI.frame.title) : Loc.T("scr_transit");

        public override bool IsActive() => TransitUI.IsOpen && TransitUI.frame != null && SpecializationScreen.IsTop(TransitUI.window);

        public override void Build(List<NavSection> sections)
        {
            var f = TransitUI.frame;
            var dest = new NavSection("dest", () => Loc.T("sec_destinations")) { EmptyText = Loc.T("transit_none") };
            foreach (var l in TransitUI.listed)
            {
                var loc = l;
                dest.Add(new NavItem
                {
                    Key = "loc:" + loc.Id,
                    Label = () =>
                    {
                        string s = TextClean.Clean(loc.GetTitle());
                        if (!loc.IsAvailable()) s += ", " + TextClean.Clean(LocHelper.GetLocalizedUI("ui_transit_unavailable"));
                        if (TransitUI.selected == loc) s += ", " + Loc.T("state_selected");
                        var ev = loc.ActiveEvents;
                        if (ev != null && ev.Count > 0)
                        {
                            var names = new List<string>();
                            foreach (var e in ev) names.Add(TextClean.Clean(e.GetTitle()) + " (" + Tone(e) + ")");
                            s += ". " + Loc.T("transit_events", string.Join(", ", names));
                        }
                        return s;
                    },
                    Details = () =>
                    {
                        var d = new List<string>();
                        foreach (var e in loc.ActiveEvents ?? new List<AfterhourEventDefinition>())
                        {
                            d.Add(TextClean.Clean(e.GetTitle()) + ", " + Tone(e));
                            string desc = TextClean.Clean(e.GetDescription());
                            if (!string.IsNullOrEmpty(desc)) d.Add(desc);
                            string dur = TextClean.Clean(TransitUI.DurationText(e.id));
                            if (!string.IsNullOrEmpty(dur)) d.Add(dur);
                            foreach (var fx in e.GetEffectTexts()) d.Add(TextClean.Clean(fx));
                        }
                        return d;
                    },
                    Activate = () =>
                    {
                        if (!loc.IsAvailable()) { SpeechOut.Focus(TextClean.Clean(LocHelper.GetLocalizedUI("ui_transit_unavailable"))); return; }
                        int page = TransitUI.listed.IndexOf(loc) / 5;
                        if (page != TransitUI.page) TransitUI.ShowPage(page);
                        if (TransitUI.selected != loc) TransitUI.Select(loc);
                        Navigator.FocusItem("actions", "travel");
                    },
                });
            }
            sections.Add(dest);

            var act = new NavSection("actions", () => Loc.T("sec_actions"));
            act.Add(new NavItem
            {
                Key = "travel",
                Label = () =>
                {
                    string s = UiWalk.Read(f.travelLabel);
                    if (TransitUI.selected != null) s += ", " + TextClean.Clean(TransitUI.selected.GetTitle());
                    else s += ", " + Loc.T("transit_pick_first");
                    return s;
                },
                Activate = () =>
                {
                    if (TransitUI.selected == null || !TransitUI.selected.IsAvailable()) { SpeechOut.Focus(Loc.T("transit_pick_first")); return; }
                    TransitUI.OnTravelClicked();
                },
            });
            act.Add(new NavItem { Key = "close", Label = () => Loc.T("transit_stay"), Activate = () => TransitUI.OnCloseClicked() });
            sections.Add(act);
        }

        public override List<string> HelpLines() => new List<string> { Loc.T("help_transit") };

        public override bool Back()
        {
            TransitUI.OnCloseClicked();
            return true;
        }
    }
}
