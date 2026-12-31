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
    /// The calendar panel (AdvCalendarUIManager): tabs Calendar, Nightly report and Status. Read from the game's own
    /// state: the two weeks of days with their events and price effects, the rent and property notices, the night's
    /// report, store attractiveness with what makes it up, wealth, credits and perks.
    /// </summary>
    internal static class CalendarPanel
    {
        public static void Install()
        {
            Panels.Titlers.Add(go => Is(go) ? Loc.T("panel_calendar") : null);
            Panels.Readers.Add(Read);
        }

        private static AdvCalendarUIManager M => AdvCalendarUIManager.Instance;

        public static bool Is(GameObject go) => M != null && M.UIPanel != null && go == M.UIPanel;

        private static string Weekday(int day)
        {
            switch (((day % 7) + 7) % 7)
            {
                case 0: return LocHelper.GetLocalizedMechanic("mech_calendar_sunday");
                case 1: return LocHelper.GetLocalizedMechanic("mech_calendar_monday");
                case 2: return LocHelper.GetLocalizedMechanic("mech_calendar_tuesday");
                case 3: return LocHelper.GetLocalizedMechanic("mech_calendar_wednesday");
                case 4: return LocHelper.GetLocalizedMechanic("mech_calendar_thursday");
                case 5: return LocHelper.GetLocalizedMechanic("mech_calendar_friday");
                default: return LocHelper.GetLocalizedMechanic("mech_calendar_saturday");
            }
        }

        private static bool Read(GameObject go, NavSection sec)
        {
            if (!Is(go)) return false;
            var m = M;
            string kp = sec.Key + "/";
            // Each tab is followed by its page when it is the open one.
            if (Tab(sec, kp, m.calendarButton, m.calendarSection, "tab_cal")) Calendar(m, sec, kp);
            if (Tab(sec, kp, m.nightlyReportButton, m.nightlyReportSection, "tab_night")) Nightly(m, sec, kp);
            if (Tab(sec, kp, m.statusButton, m.statusSection, "tab_status")) Status(m, sec, kp);
            // Since 1.0.2: the store's decorations, once a set of them was bought.
            var deco = m.decorationTab;
            if (deco?.tabButton != null && deco.tabButton.gameObject.activeSelf
                && Tab(sec, kp, deco.tabButton, deco.section, "tab_deco")) Decorations(deco, sec, kp);

            var close = m.UIPanel.transform.Find("CloseButton")?.GetComponent<Button>();
            if (close != null) sec.Add(UiWalk.ButtonItem(close, kp, () => Loc.T("ui_close")));
            return true;
        }

        /// <summary>The decorations by place: one choice per place, then the extras of the one shown. The page marks both by
        /// colour alone. What a choice looks like is in its details (Lang deco_ + the picture's name).</summary>
        private static void Decorations(CalendarDecorationTab tab, NavSection sec, string kp)
        {
            foreach (var slot in StoreDecorationHelper.Slots)
            {
                var owned = StoreDecorationHelper.GetUnlocked(slot.id);
                if (owned.Count == 0) continue;
                string id = slot.id;
                string place = TextClean.Clean(StoreDecorationHelper.GetSlotLabel(slot));
                Pill(tab, sec, kp, id, "None", place + ", " + TextClean.Clean(LocHelper.GetLocalizedUIOrDefault("ui_decoration_none", "None")),
                    () => StoreDecorationHelper.GetActive(id) == null ? Loc.T("state_selected") : null, null);
                foreach (var d in owned)
                {
                    var deco = d;
                    Pill(tab, sec, kp, id, "Choice_" + deco.Id, place + ", " + TextClean.Clean(StoreDecorationHelper.GetLabel(deco)),
                        () => StoreDecorationHelper.GetActive(id) == deco ? Loc.T("state_selected") : null, StoreDecorationHelper.GetSprite(deco));
                }
                var shown = StoreDecorationHelper.GetActive(id);
                if (shown == null) continue;
                foreach (var l in StoreDecorationHelper.GetLayers(shown))
                {
                    var layer = l;
                    Pill(tab, sec, kp, id, "Layer_" + layer.id, place + ", " + TextClean.Clean(StoreDecorationHelper.GetLayerLabel(layer)),
                        () => Loc.T(StoreDecorationHelper.IsLayerOn(shown, layer.id) ? "state_on" : "state_off"), StoreDecorationHelper.GetSprite(layer));
                }
            }
        }

        private static void Pill(CalendarDecorationTab tab, NavSection sec, string kp, string slot, string pill, string label, System.Func<string> state, Sprite picture)
        {
            string look = picture != null ? "deco_" + picture.name.ToLowerInvariant() : null;
            sec.Add(new NavItem
            {
                Key = kp + "deco:" + slot + "/" + pill,
                Label = () => { string s = state(); return s != null ? label + ", " + s : label; },
                Details = () => look != null && Loc.Has(look) ? new List<string> { Loc.T(look) } : null,
                Activate = () =>
                {
                    // The page rebuilds its buttons after every choice: look the button up at the time of the press.
                    foreach (var c in tab.cells)
                        if (c != null && c.name == "Slot_" + slot)
                            foreach (var b in c.GetComponentsInChildren<Button>(false))
                                if (b.name == pill) { UiWalk.Click(b); return; }
                },
            });
        }

        private static bool Tab(NavSection sec, string kp, Button b, GameObject page, string key)
        {
            if (b == null) return false;
            bool open = page != null && page.activeInHierarchy;
            if (open) sec.DefaultItemKey = kp + key;
            sec.Add(new NavItem
            {
                Key = kp + key,
                Label = () => UiWalk.ButtonLabel(b.gameObject) + ", " + Loc.T("role_tab") + (page != null && page.activeInHierarchy ? ", " + Loc.T("state_selected") : ""),
                Activate = () => UiWalk.Click(b),
            });
            return open;
        }

        private static string BarColour(StoreEvent e)
        {
            if (e.eventType == StoreEvent.EventType.INNATE) return "cal_bar_grey";
            if (e.IsShortage()) return "cal_bar_green";
            if (e.IsSurplus()) return "cal_bar_red";
            return "cal_bar_orange";
        }

        /// <summary>Where the bar starts and ends: the drawn shape of the event on that day.</summary>
        private static string Span(StoreEvent e, int dayNumber)
        {
            switch (StoreEventManager.GetEventDayType(e, dayNumber))
            {
                case StoreEventManager.EventDayType.StartAndFinish: return " (" + Loc.T("cal_span_one") + ")";
                case StoreEventManager.EventDayType.FirstDay: return " (" + Loc.T("cal_span_first") + ")";
                case StoreEventManager.EventDayType.LastDay: return " (" + Loc.T("cal_span_last") + ")";
                case StoreEventManager.EventDayType.MiddleDay: return " (" + Loc.T("cal_span_middle") + ")";
                default: return "";
            }
        }

        private static void Calendar(AdvCalendarUIManager m, NavSection sec, string kp)
        {
            if (m.landlordNoticeBox != null && m.landlordNoticeBox.activeInHierarchy) sec.Add(UiWalk.TextItem(m.landlordTMP, kp + "landlord"));
            if (m.mentorNoticeBox != null && m.mentorNoticeBox.activeInHierarchy) sec.Add(UiWalk.TextItem(m.mentorTMP, kp + "mentor"));
            if (m.dayElements == null) return;
            int today = StoreStation.Instance.dayCounter;
            foreach (var d in m.dayElements)
            {
                var day = d;
                sec.Add(new NavItem
                {
                    Key = kp + "day:" + day.dayNumber,
                    Label = () =>
                    {
                        string l = TextClean.Clean(LocHelper.GetLocalizedMechanic("mech_day_label", day.dayNumber)) + " " + TextClean.Clean(Weekday(day.dayNumber));
                        if (day.dayNumber == today) l += ", " + Loc.T("cal_today");
                        else if (day.dayNumber < today) l += ", " + Loc.T("cal_past");
                        var names = new List<string>();
                        if (day.events != null) foreach (var e in day.events) { string n = TextClean.Clean(e.GetDisplayName()); if (!string.IsNullOrEmpty(n)) names.Add(n + Span(e, day.dayNumber)); }
                        l += names.Count == 0 ? ", " + Loc.T("cal_no_events") : ": " + string.Join(", ", names);
                        return l;
                    },
                    Details = () =>
                    {
                        var lines = new List<string>();
                        if (day.events == null) return lines;
                        foreach (var e in day.events)
                        {
                            string n = TextClean.Clean(e.GetDisplayName());
                            if (string.IsNullOrEmpty(n)) continue;
                            // The bar's top strip is coloured by kind (CalendarEventElement.HandleColor). The news text
                            // is left out: the game prints it only in the newspaper, for running events.
                            lines.Add(n + ", " + Loc.T(BarColour(e)) + Span(e, day.dayNumber));
                            if (e.negociationDatas != null && e.negociationDatas.Count > 0) lines.AddRange(TextClean.Lines(e.GetEventPriceEffect()));
                        }
                        return lines;
                    },
                    IsText = true,
                });
            }
        }

        /// <summary>The night log colours (PlayerStore.AddNightLog): 9c3738 harm, cc7755 warning, 5c6f46 good.</summary>
        public static string Severity(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string r = raw.ToLowerInvariant();
            if (r.Contains("9c3738")) return Loc.T("sev_bad") + " ";
            if (r.Contains("cc7755")) return Loc.T("sev_warn") + " ";
            if (r.Contains("5c6f46")) return Loc.T("sev_good") + " ";
            return "";
        }

        private static void Nightly(AdvCalendarUIManager m, NavSection sec, string kp)
        {
            var content = m.nightlyReportSection.transform.Find("ContentGroup");
            if (content != null)
            {
                int i = 0;
                foreach (var t in content.GetComponentsInChildren<TMP_Text>(false))
                {
                    var item = UiWalk.TextItem(t, kp + "rep" + (i++));
                    if (item == null) continue;
                    // The report colours its lines: red for harm, orange for warnings, green for good news.
                    var tt = t; var baseLabel = item.Label;
                    // The game prints each log as "-" + text: the dash is a bullet, not something to say.
                    item.Label = () => { string b = baseLabel().TrimStart(); return Severity(tt.text) + (b.StartsWith("-") ? b.Substring(1).TrimStart() : b); };
                    sec.Add(item);
                }
            }
            // The notes pinned under the report (stock the display case, rent or mortgage due): any other shown text
            // of the tab outside the log and the attractiveness meter.
            int n = 0;
            foreach (Transform child in m.nightlyReportSection.transform)
            {
                if (!child.gameObject.activeInHierarchy || child == content) continue;
                if (m.storeAttractivenessTMP != null && m.storeAttractivenessTMP.transform.IsChildOf(child)) continue;
                foreach (var t in child.GetComponentsInChildren<TMP_Text>(false))
                {
                    var item = UiWalk.TextItem(t, kp + "note" + (n++));
                    if (item != null) sec.Add(item);
                }
            }
            sec.Add(new NavItem
            {
                Key = kp + "attract",
                Label = () => Loc.T("cal_attract", PlayerStore.Instance.GetCurrentStoreAttractiveness()),
                Details = () =>
                {
                    var p = PlayerStore.Instance;
                    var lines = new List<string> { Loc.T("cal_attract_base", p.GetBaseStoreAttractiveness()) };
                    int trash = p.GetTrashAttPenalty();
                    if (trash != 0) lines.Add(Loc.T("cal_attract_trash", trash));
                    if (p.projectorAttractivenessBonus != 0) lines.Add(Loc.T("cal_attract_projector", p.projectorAttractivenessBonus));
                    lines.AddRange(TextClean.Lines(LocHelper.GetLocalizedUI("ui_info_store_attractiveness")));
                    foreach (var mk in Markers(m)) lines.Add(mk);
                    return lines;
                },
                IsText = true,
            });
        }

        /// <summary>The marks along the 0 to 1000 attractiveness bar: each has a tooltip; its value is where it sits on the bar.</summary>
        private static List<string> Markers(AdvCalendarUIManager m)
        {
            var list = new List<(float v, string t)>();
            var group = m.storeAttractivenessTMP != null ? m.storeAttractivenessTMP.transform.parent : null;
            var bar = group?.Find("AttractivenessMeter") as RectTransform;
            if (group == null || bar == null) return new List<string>();
            var corners = new Vector3[4];
            bar.GetWorldCorners(corners);
            float x0 = corners[0].x, x1 = corners[2].x;
            foreach (var tc in group.GetComponentsInChildren<TooltipContainer>(false))
            {
                if (string.IsNullOrWhiteSpace(tc.content)) continue;
                var rt = tc.transform as RectTransform;
                if (rt == null || x1 <= x0) continue;
                rt.GetWorldCorners(corners);
                float cx = (corners[0].x + corners[2].x) / 2f;
                float v = Mathf.Round((cx - x0) / (x1 - x0) * 1000f / 10f) * 10f;
                list.Add((v, TextClean.Clean(tc.content)));
            }
            list.Sort((a, b) => a.v.CompareTo(b.v));
            var res = new List<string>();
            int now = PlayerStore.Instance.GetCurrentStoreAttractiveness();
            foreach (var (v, t) in list)
            {
                // The game's text starts with the mark's value ("250: +2 customers ..."); use it when present.
                int at = (int)v;
                int colon = t.IndexOf(':');
                if (colon > 0 && int.TryParse(t.Substring(0, colon).Trim(), out int parsed)) at = parsed;
                string line = colon > 0 && int.TryParse(t.Substring(0, colon).Trim(), out _) ? t : Loc.T("cal_marker", at, t);
                res.Add(line + ", " + Loc.T(now >= at ? "cal_reached" : "cal_not_reached"));
            }
            return res;
        }

        private static void Status(AdvCalendarUIManager m, NavSection sec, string kp)
        {
            var p = PlayerStore.Instance;
            sec.Add(new NavItem { Key = kp + "wealth", Label = () => Loc.T("cal_wealth", p.GetTotalEstimatedValue()), IsText = true });
            sec.Add(new NavItem { Key = kp + "cash", Label = () => Loc.T("credits_amount", p.playerCash), IsText = true });
            if (m.redeemedTokenTMP != null && m.redeemedTokenTMP.gameObject.activeInHierarchy) sec.Add(UiWalk.TextItem(m.redeemedTokenTMP, kp + "tokens"));
            if (p.startingPerks != null)
                foreach (var perk in p.startingPerks)
                {
                    var pk = perk;
                    sec.Add(new NavItem
                    {
                        Key = kp + "perk:" + pk.id,
                        Label = () => Loc.T("cal_perk", TextClean.Clean(pk.GetLocalizedDisplayName())),
                        Details = () => TextClean.Lines(pk.GetLocalizedDescription()),
                        IsText = true,
                    });
                }
        }
    }
}
