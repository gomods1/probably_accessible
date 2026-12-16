using System;
using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Game;
using ProbablyAccessible.Speech;
using UnityEngine;

namespace ProbablyAccessible.Nav
{
    /// <summary>
    /// Reader for the game's pixel-engine windows (container contents, machines, the store's inventories). Walks the
    /// window's render tree in order and maps each element to a navigable item: items in inventories, empty slots,
    /// buttons, radio buttons, sliders, tabs, push buttons, progress bars and texts. Controls are activated through
    /// their own public API (Select, SetValue, SetOn, Select(tab), Activate), with the game's disabled/hidden gates.
    /// </summary>
    internal static class PixelWalk
    {
        public static void Collect(PixelWindow w, NavSection sec, string kp)
        {
            if (w == null || w.handler == null) return;
            Walk(w.handler.transform, sec, kp, w, new HashSet<object>());
        }

        /// <summary>Items of one inventory, in the game's own list order.</summary>
        public static void CollectInventory(GameInventory inv, NavSection sec, string kp)
        {
            if (inv?.childItems == null) return;
            foreach (var it in inv.childItems)
                if (it != null) sec.Add(ItemNav.Make(it, kp));
        }

        /// <summary>Where the walk is: the machine panel it is inside (names its slots and controls) and the stack
        /// that holds the current element (a slider's caption sits next to it).</summary>
        private sealed class Ctx
        {
            public string Panel;
            /// <summary>The slot a panel consists of (a gun's "Stock"), when it holds nothing else.</summary>
            public GameSlotInventory Lone;
            /// <summary>The reading a panel consists of (the heating plate's "Temperature"), when it holds nothing else.</summary>
            public MachineryText LoneText;
            public MachineryStack Stack;
            public HashSet<object> Seen;
        }

        private static Ctx _ctx;

        private static void Walk(Transform t, NavSection sec, string kp, PixelWindow w, HashSet<object> seen)
        {
            var outer = _ctx;
            if (_ctx == null || _ctx.Seen != seen) _ctx = new Ctx { Seen = seen };
            try { WalkIn(t, sec, kp, w, seen); }
            finally { _ctx = outer; }
        }

        private static void WalkIn(Transform t, NavSection sec, string kp, PixelWindow w, HashSet<object> seen)
        {
            if (t == null || !t.gameObject.activeInHierarchy) return;
            var node = t.GetComponent<TreeNodeRender>();
            if (node != null && node.element != null && !seen.Contains(node.element))
            {
                var e = node.element;
                seen.Add(e);
                // A machine's panels in the order they are shown, each named, its content walked under that name.
                if (e is MachineryPanelRow row)
                {
                    foreach (var p in row.DisplayPanels())
                        if (p != null && !p.isHidden && p.handler != null) WalkIn(p.handler.transform, sec, kp, w, seen);
                    return;
                }
                if (e is MachineryPanel panel)
                {
                    if (panel.isHidden) return;
                    string name = PanelName(panel);
                    // A panel that is just one slot (a machine's battery, a gun's stock) is said by the slot itself
                    // ("Stock, empty", "Stock: Compact Stock"): a header would say the same thing first.
                    // The same for a panel that is one reading ("Temperature: N/A").
                    var lone = Lone(panel, out var loneText);
                    if (lone == null && loneText == null) sec.Add(PanelHeader(panel, name, kp));
                    if (panel.label != null)
                    {
                        seen.Add(panel.label);
                        // Its text nodes too: the header item already says the name.
                        if (panel.label.handler != null)
                            foreach (var n in panel.label.handler.GetComponentsInChildren<TreeNodeRender>(true)) { seen.Add(n); if (n.element != null) seen.Add(n.element); }
                    }
                    var save = _ctx.Panel;
                    var saveLone = _ctx.Lone;
                    var saveText = _ctx.LoneText;
                    _ctx.Panel = name;
                    _ctx.Lone = lone;
                    _ctx.LoneText = loneText;
                    try { for (int i = 0; i < t.childCount; i++) WalkIn(t.GetChild(i), sec, kp, w, seen); }
                    finally { _ctx.Panel = save; _ctx.Lone = saveLone; _ctx.LoneText = saveText; }
                    return;
                }
                if (e is MachineryStack st)
                {
                    var save = _ctx.Stack;
                    _ctx.Stack = st;
                    try { for (int i = 0; i < t.childCount; i++) WalkIn(t.GetChild(i), sec, kp, w, seen); }
                    finally { _ctx.Stack = save; }
                    return;
                }
                if (e is MachineryTabs tabs0)
                {
                    sec.Add(Tabs(tabs0, kp));
                    // The tab captions are drawn under the strip: the tab item already says them.
                    if (tabs0.strip != null) foreach (var n in tabs0.strip.GetComponentsInChildren<TreeNodeRender>(true)) seen.Add(n);
                }
                else if (Handle(e, node, sec, kp, w)) return;
            }
            else if (node != null && seen.Contains(node)) { }
            else if (node != null && node.element == null && node.text != null && node.text.enabled && node.text.gameObject.activeInHierarchy)
            {
                string s = TextClean.Clean(node.text.text);
                if (!string.IsNullOrEmpty(s) && HasWord(s)) sec.Add(new NavItem { Key = kp + "pt:" + node.GetInstanceID(), Label = () => TextClean.Clean(node.text.text), IsText = true });
            }
            for (int i = 0; i < t.childCount; i++) WalkIn(t.GetChild(i), sec, kp, w, seen);
        }

        // ---------------------------------------------------------------- machine panels

        /// <summary>The panel's caption, or for an icon-only panel (battery, manual) a name from its role.</summary>
        /// <summary>The caption over a machine's storage ("Input", "Container"), or null where there is none.</summary>
        public static string SlotName(GameInventory inv)
        {
            try
            {
                for (var t = (inv as PixelElement)?.rectTransform as Transform; t != null; t = t.parent)
                    if (t.GetComponent<TreeNodeRender>()?.element is MachineryPanel p) return PanelName(p);
            }
            catch { }
            return null;
        }

        private static string PanelName(MachineryPanel p)
        {
            string l = p.label != null ? TextClean.Clean(p.label.GetText()) : null;
            if (!string.IsNullOrEmpty(l) && HasWord(l)) return l;
            if (!string.IsNullOrEmpty(p.role)) return Loc.Has("mach_role_" + p.role) ? Loc.T("mach_role_" + p.role) : UiWalk.CleanName(p.role);
            return null;
        }

        /// <summary>The one slot, or the one text, a panel consists of; neither when it holds anything else to say or use
        /// (other storage, buttons, sliders, more texts besides its own label).</summary>
        private static GameSlotInventory Lone(MachineryPanel p, out MachineryText text)
        {
            GameSlotInventory slot = null;
            MachineryText mt = null;
            bool Only(Transform t)
            {
                if (t == null || !t.gameObject.activeInHierarchy) return true;
                var node = t.GetComponent<TreeNodeRender>();
                if (node != null)
                {
                    var e = node.element;
                    if (e != null && e == (PixelElement)p.label) return true;
                    if (e is GameItem) return true;
                    if (e is MachineryText one)
                    {
                        if (!HasWord(TextClean.Clean(one.GetText()) ?? "")) return true;
                        if (mt != null && mt != one) return false;
                        mt = one;
                        return true;
                    }
                    if (e is GameSlotInventory gs) { if (slot != null && slot != gs) return false; slot = gs; }
                    else if (e is SelectableElement hidden && hidden.isHidden) return true;
                    else if (e is GameInventory || e is SelectableElement || e is MachinerySlider || e is MachineryRangeSlider || e is MachineryRadioButton
                             || e is PushButtonElement || e is MachineryProgressBar || e is MachineryTabs || e is RichTextElement || e is MachineryLabel)
                        return false;
                    else if (e == null && node.text != null && node.text.enabled && HasWord(TextClean.Clean(node.text.text) ?? "")) return false;
                }
                for (int i = 0; i < t.childCount; i++) if (!Only(t.GetChild(i))) return false;
                return true;
            }
            bool only = p.handler != null && Only(p.handler.transform) && (slot == null || mt == null);
            text = only ? mt : null;
            return only ? slot : null;
        }

        private static int ItemsIn(PixelElement content)
        {
            int n = 0;
            try
            {
                foreach (var g in MachineryContainerUtils.Collect(content))
                    if (g is GameInventory inv && inv.childItems != null) foreach (var c in inv.childItems) if (c != null) n++;
            }
            catch { }
            return n;
        }

        private static NavItem PanelHeader(MachineryPanel p, string name, string kp)
        {
            return new NavItem
            {
                Key = kp + "panel:" + (p.role ?? "") + ":" + p.GetHashCode(),
                Label = () =>
                {
                    string l = name ?? Loc.T("mach_panel");
                    // Item storage only: the collector also returns layout grids (the vending machine's Control column).
                    bool storage = MachineryContainerUtils.Collect(p.content).Exists(g => g is GameInventory);
                    if (storage && ItemsIn(p.content) == 0) l += ", " + Loc.T("state_empty");
                    return l;
                },
                IsText = true,
            };
        }

        /// <summary>The text right before (else after) a control in its stack: its caption.</summary>
        private static string Caption(PixelElement e)
        {
            var st = _ctx?.Stack;
            if (st == null) return null;
            var els = st.elements;
            int i = -1;
            for (int k = 0; k < els.Count; k++) if (els[k] == e) { i = k; break; }
            if (i < 0) return null;
            foreach (int j in new[] { i - 1, i + 1 })
                if (j >= 0 && j < els.Count && els[j] is MachineryText mt)
                {
                    string c = TextClean.Clean(mt.GetText());
                    if (!string.IsNullOrEmpty(c) && HasWord(c)) return c;
                }
            return null;
        }

        private static bool HasWord(string s)
        {
            foreach (char c in s) if (char.IsLetterOrDigit(c)) return true;
            return false;
        }

        /// <summary>Returns true when the element's subtree is covered by the item it produced.</summary>
        private static bool Handle(PixelElement e, TreeNodeRender node, NavSection sec, string kp, PixelWindow w)
        {
            switch (e)
            {
                case GameItem item:
                    {
                        var ni = ItemNav.Make(item, kp);
                        string panel = _ctx?.Panel;
                        if (_ctx?.Lone != null && _ctx.Lone.childItem == item && !string.IsNullOrEmpty(panel))
                        {
                            var plain = ni.Label;
                            ni.Label = () => Loc.T("slot_holds", panel, plain());
                        }
                        sec.Add(ni);
                        return true;
                    }
                case GameSlotInventory slot:
                    if (slot.childItem == null) sec.Add(EmptySlot(slot, kp));
                    return false;
                case GameInventory inv:
                    if (Holding.Active && !Holding.Use) { sec.Add(ItemNav.PutHere(inv, kp)); sec.Add(PutAtNav.Make(inv, kp + inv.GetHashCode())); }
                    return false;
                case MachinerySlider sl:
                    sec.Add(Slider(sl, kp, Caption(sl) ?? _ctx?.Panel));
                    return true;
                case MachineryRangeSlider rs:
                    {
                        string cap = Caption(rs) ?? _ctx?.Panel;
                        sec.Add(Range(rs, kp, cap, low: true));
                        sec.Add(Range(rs, kp, cap, low: false));
                        return true;
                    }
                case MachineryRadioButton rb:
                    sec.Add(Radio(rb, kp));
                    return true;
                case SelectableElement se:
                    if (se.isHidden) return true;
                    sec.Add(Selectable(se, kp, w));
                    return true;
                case PushButtonElement pb:
                    sec.Add(Push(pb, kp));
                    return true;
                case MachineryProgressBar bar:
                    {
                        string cap = Caption(bar) ?? _ctx?.Panel;
                        sec.Add(new NavItem { Key = kp + "pb:" + bar.GetHashCode(), Label = () => (cap != null ? cap + ", " : "") + Loc.T("role_progress", Mathf.RoundToInt(bar.value * 100f)), IsText = true });
                        return true;
                    }
                case MachineryText mt:
                    {
                        string s = TextClean.Clean(mt.GetText());
                        if (!string.IsNullOrEmpty(s) && HasWord(s))
                        {
                            string panelName = _ctx.LoneText == mt ? _ctx.Panel : null;
                            sec.Add(new NavItem
                            {
                                Key = kp + "mt:" + mt.GetHashCode(),
                                Label = () => string.IsNullOrEmpty(panelName) ? TextClean.Clean(mt.GetText()) : Loc.T("slot_holds", panelName, TextClean.Clean(mt.GetText())),
                                IsText = true,
                                Live = string.IsNullOrEmpty(panelName) ? (Func<string>)null : () => TextClean.Clean(mt.GetText()),
                            });
                        }
                        return true;
                    }
                case MachineryLabel ml:
                    {
                        string s = TextClean.Clean(ml.GetText());
                        if (!string.IsNullOrEmpty(s) && HasWord(s)) sec.Add(new NavItem { Key = kp + "ml:" + ml.GetHashCode(), Label = () => TextClean.Clean(ml.GetText()), IsText = true });
                        return true;
                    }
                case RichTextElement rte:
                    {
                        var tn = rte.GetText();
                        if (tn != null && tn.text != null)
                        {
                            string s = TextClean.Clean(tn.text.text);
                            if (!string.IsNullOrEmpty(s) && HasWord(s)) sec.Add(new NavItem { Key = kp + "rt:" + rte.GetHashCode(), Label = () => TextClean.Clean(tn.text.text), IsText = true });
                        }
                        return true;
                    }
            }
            return false;
        }

        /// <summary>The faded picture in an empty machine slot (a battery, a note) says what goes there.</summary>
        private static string SlotBackground(GameSlotInventory slot)
        {
            try
            {
                var sp = slot.backgroundImage != null && slot.backgroundImage.image != null ? slot.backgroundImage.image.sprite : null;
                if (sp == null) return null;
                string k = "slot_bg_" + sp.name.ToLowerInvariant();
                return Loc.Has(k) ? Loc.T(k) : null;
            }
            catch { return null; }
        }

        private static NavItem EmptySlot(GameSlotInventory slot, string kp)
        {
            string panel = _ctx?.Panel;
            return new NavItem
            {
                Key = kp + "slot:" + slot.GetHashCode(),
                Target = slot,
                Label = () =>
                {
                    string n = TextClean.Clean(slot.tooltipName);
                    if (string.IsNullOrEmpty(n)) n = panel;
                    if (string.IsNullOrEmpty(n)) n = SlotBackground(slot);
                    string l = Loc.T("slot_empty", string.IsNullOrEmpty(n) ? Loc.T("slot") : n);
                    if (Holding.Active) l += ", " + (Items.CanAccept(slot, Holding.Item) ? Loc.T("drop_place") : Loc.T("drop_invalid"));
                    return l;
                },
                Activate = () =>
                {
                    if (Holding.Active) Holding.PlaceInto(slot);
                    else SpeechOut.Focus(Loc.T("slot_empty_hint"));
                },
            };
        }

        /// <summary>Every text of a window, to tell what a button press changed.</summary>
        private static List<string> Texts(PixelWindow w)
        {
            var l = new List<string>();
            try
            {
                if (w?.handler == null) return l;
                foreach (var n in w.handler.GetComponentsInChildren<TreeNodeRender>(false))
                {
                    string s = null;
                    if (n.element is MachineryText mt) s = mt.GetText();
                    else if (n.element is MachineryLabel ml) s = ml.GetText();
                    else if (n.element == null && n.text != null && n.text.enabled) s = n.text.text;
                    s = TextClean.Clean(s);
                    if (!string.IsNullOrEmpty(s) && HasWord(s)) l.Add(s);
                }
            }
            catch { }
            return l;
        }

        /// <summary>The window's texts, then everything lying in it as it would be read ("100ml Graduated Cylinder, 12 ml").</summary>
        private static List<string> State(PixelWindow w)
        {
            var l = Texts(w);
            try
            {
                foreach (var it in GraphUtils.FindChildrenType<GameItem>(w)) if (it != null) l.Add(ItemNav.Make(it, "chg/").Label());
            }
            catch { }
            return l;
        }

        private static void SayChanges(List<string> before, PixelWindow w, NavSection from)
        {
            // The button opened something else (a recipe list): that has just been announced.
            if (Navigator.FocusedSection?.Key != from?.Key) return;
            var after = State(w);
            var news = new List<string>();
            foreach (var a in after) if (!before.Contains(a) && !news.Contains(a)) news.Add(a);
            if (news.Count > 3) news.RemoveRange(3, news.Count - 3);
            // Nothing new to read: something went away (used up), or the press had no effect at all.
            SpeechOut.Focus(news.Count > 0 ? string.Join(". ", news) : Loc.T(after.Count != before.Count ? "mach_done" : "mach_nothing"));
        }

        private static NavItem Selectable(SelectableElement se, string kp, PixelWindow w = null)
        {
            string Text()
            {
                switch (se)
                {
                    case ButtonElement b: return b.text;
                    case AdvButtonElement a: return a.text;
                    case MachineryButton m: return m.text;
                }
                return null;
            }
            string Desc()
            {
                switch (se)
                {
                    case ButtonElement b: return b.description;
                    case AdvButtonElement a: return a.description;
                    case MachineryButton m: return m.description;
                }
                return null;
            }
            return new NavItem
            {
                Key = kp + "se:" + se.GetHashCode(),
                Target = se,
                Label = () =>
                {
                    string l = TextClean.Clean(Text());
                    if (string.IsNullOrEmpty(l)) l = FirstLine(Desc()) ?? FirstLine(TooltipText(se)) ?? IconName(se) ?? Loc.T("role_button");
                    if (se.isDisabled) l += ", " + Loc.T("state_unavailable");
                    return l;
                },
                Details = () =>
                {
                    var d = MouseWording.Lines(Desc());
                    d.AddRange(MouseWording.Lines(TooltipText(se)));
                    return d;
                },
                Activate = () =>
                {
                    if (se.isDisabled || se.isHidden) { SpeechOut.Focus(Loc.T("state_unavailable")); return; }
                    var before = State(w);
                    var from = Navigator.FocusedSection;
                    se.Select();
                    if (w != null) Later.Run(0.3f, () => SayChanges(before, w, from));
                },
            };
        }

        /// <summary>An icon-only button named after its sprite (play, pause, next...): Lang key icon_&lt;sprite&gt;.</summary>
        private static string IconName(SelectableElement se)
        {
            try
            {
                if (!(se is MachineryButton m)) return null;
                var sp = m.faceNormal ?? m.icon;
                if (sp == null) return null;
                string key = "icon_" + sp.name.ToLowerInvariant();
                return Loc.Has(key) ? Loc.T(key) : UiWalk.CleanName(sp.name);
            }
            catch { return null; }
        }

        private static string TooltipText(SelectableElement se)
        {
            try { return se.HasTooltip() ? (se.GetTooltip()?.richTextForeground ?? "") : null; } catch { return null; }
        }

        private static string FirstLine(string s)
        {
            var l = MouseWording.Lines(s);
            return l.Count > 0 ? l[0] : null;
        }

        private static NavItem Radio(MachineryRadioButton rb, string kp)
        {
            return new NavItem
            {
                Key = kp + "rb:" + rb.GetHashCode(),
                Label = () =>
                {
                    string t = TextClean.Clean(rb.text);
                    string l;
                    if (rb.group == null) l = t + ", " + Loc.T("role_checkbox") + ", " + Loc.T(rb.isOn ? "state_checked" : "state_unchecked");
                    else l = t + ", " + Loc.T("role_radio") + ", " + Loc.T(rb.isOn ? "state_on" : "state_off") + ", " + Loc.T("nav_of", rb.group.buttons.IndexOf(rb) + 1, rb.group.buttons.Count);
                    return l + (rb.isDisabled ? ", " + Loc.T("state_unavailable") : "");
                },
                Details = () => MouseWording.Lines(rb.description),
                Activate = () =>
                {
                    if (rb.isDisabled) { SpeechOut.Focus(Loc.T("state_unavailable")); return; }
                    rb.Select();
                },
            };
        }

        private static NavItem Range(MachineryRangeSlider rs, string kp, string cap, bool low)
        {
            string V(float v) => rs.step >= 1f || (rs.max - rs.min) > 2f ? v.ToString("0.##") : Mathf.RoundToInt((v - rs.min) / Mathf.Max(0.0001f, rs.max - rs.min) * 100f) + "%";
            return new NavItem
            {
                Key = kp + "rs:" + rs.GetHashCode() + (low ? ":lo" : ":hi"),
                Label = () => (string.IsNullOrEmpty(cap) ? "" : cap + ", ") + Loc.T(low ? "range_low" : "range_high") + ", " + Loc.T("role_slider") + ", "
                              + V(low ? rs.low : rs.high) + (rs.isDisabled ? ", " + Loc.T("state_unavailable") : ""),
                Details = () =>
                {
                    var d = MouseWording.Lines(rs.description);
                    d.Add(Loc.T("range_span", V(rs.min), V(rs.max)));
                    return d;
                },
                Adjust = dir =>
                {
                    if (rs.isDisabled) return false;
                    float step = rs.step > 0f ? rs.step : (rs.max - rs.min) / 20f;
                    if (low) rs.SetValues(Mathf.Clamp(rs.low + dir * step, rs.min, rs.high), rs.high, notify: true);
                    else rs.SetValues(rs.low, Mathf.Clamp(rs.high + dir * step, rs.low, rs.max), notify: true);
                    try { rs.onReleased?.Invoke(rs.low, rs.high); } catch { }
                    return true;
                },
            };
        }

        private static NavItem Slider(MachinerySlider sl, string kp, string cap = null)
        {
            return new NavItem
            {
                Key = kp + "sl:" + sl.GetHashCode(),
                Label = () =>
                {
                    string d = FirstLine(sl.description) ?? cap ?? "";
                    string v = sl.step >= 1f || (sl.max - sl.min) > 2f ? sl.value.ToString("0.##") : Mathf.RoundToInt(sl.normalized * 100f) + "%";
                    return (d.Length > 0 ? d + ", " : "") + Loc.T("role_slider") + ", " + v + (sl.isDisabled ? ", " + Loc.T("state_unavailable") : "");
                },
                Details = () => MouseWording.Lines(sl.description),
                Adjust = dir =>
                {
                    if (sl.isDisabled) return false;
                    float step = sl.step > 0f ? sl.step : (sl.max - sl.min) / 20f;
                    sl.SetValue(Mathf.Clamp(sl.value + dir * step, sl.min, sl.max), notify: true);
                    try { sl.onReleased?.Invoke(sl.value); } catch { }
                    return true;
                },
            };
        }

        private static NavItem Tabs(MachineryTabs tabs, string kp)
        {
            return new NavItem
            {
                Key = kp + "tabs:" + tabs.GetHashCode(),
                Label = () => Loc.T("role_tab") + ", " + TextClean.Clean(tabs.GetCaption(tabs.selected)) + ", " + Loc.T("nav_of", tabs.selected + 1, tabs.count),
                Details = () =>
                {
                    var d = new List<string> { Loc.T("hint_tabs") };
                    for (int i = 0; i < tabs.count; i++) d.Add(TextClean.Clean(tabs.GetCaption(i)));
                    return d;
                },
                Adjust = dir =>
                {
                    if (tabs.count < 2) return false;
                    int next = Mathf.Clamp(tabs.selected + dir, 0, tabs.count - 1);
                    if (next != tabs.selected) tabs.Select(next, notify: true);
                    return true;
                },
                // The game renames a tab on a double click of the selected one (storage bays with the expansion kit).
                Activate = () =>
                {
                    if (tabs.onRenameRequest != null) { tabs.onRenameRequest(tabs.selected); return; }
                    SpeechOut.Focus(Loc.T("hint_tabs"));
                },
            };
        }

        private static NavItem Push(PushButtonElement pb, string kp)
        {
            return new NavItem
            {
                Key = kp + "push:" + pb.GetHashCode(),
                Label = () =>
                {
                    string l = pb.hasText ? TextClean.Clean(pb.text) : Loc.T("role_button");
                    if (pb.IsToggle()) l += ", " + Loc.T(pb.IsDown() ? "state_on" : "state_off");
                    if (pb.IsLocked()) l += ", " + Loc.T("state_locked");
                    return l;
                },
                Activate = () =>
                {
                    if (pb.IsLocked()) { SpeechOut.Focus(Loc.T("state_locked")); return; }
                    pb.Activate();
                },
            };
        }
    }
}
