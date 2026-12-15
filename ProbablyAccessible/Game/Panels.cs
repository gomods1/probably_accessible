using System;
using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Speech;
using UnityEngine;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// Everything open on top of the store scene that is not a modal: scene panels and CustomUI windows on the
    /// store canvases (tablet, phone, PC, notebook, calendar...), and the pixel windows the player opened
    /// (containers, machines). Ordered newest first with the game's own focus stamps, the same ones its Escape
    /// key uses to find the topmost thing (StoreUIManager.CloseTopmostEscapeTarget).
    /// </summary>
    internal static class Panels
    {
        public sealed class Open
        {
            public string Key;
            public Func<string> Title;
            public long Stamp;
            public Action<NavSection> Fill;
            public Action Close;
            public object Target;
        }

        /// <summary>Panels with their own screen or handled elsewhere (by GameObject).</summary>
        public static readonly List<Func<GameObject>> Excluded = new List<Func<GameObject>>();

        /// <summary>Per-panel readers, tried in order; return true when the panel was filled.</summary>
        public static readonly List<Func<GameObject, NavSection, bool>> Readers = new List<Func<GameObject, NavSection, bool>>();

        /// <summary>Titles for scene panels, by the manager that owns them.</summary>
        public static readonly List<Func<GameObject, string>> Titlers = new List<Func<GameObject, string>>();

        /// <summary>Close a panel through its manager's own method; return true when this closer handled it.
        /// Without one, Backspace just hides the panel (SetActive false).</summary>
        public static readonly List<Func<GameObject, bool>> Closers = new List<Func<GameObject, bool>>();

        public static List<Open> All()
        {
            var list = new List<Open>();
            var seen = new HashSet<GameObject>();
            var excluded = new HashSet<GameObject>();
            foreach (var f in Excluded)
            {
                try { var g = f(); if (g != null) excluded.Add(g); } catch { }
            }

            // Scene panels and CustomUI windows on the store canvases.
            foreach (var anchor in UnityEngine.Object.FindObjectsOfType<CustomUICanvasAnchor>())
            {
                if (anchor == null || !anchor.isActiveAndEnabled) continue;
                var root = anchor.Root;
                if (root == null) continue;
                foreach (Transform child in root)
                {
                    var go = child.gameObject;
                    if (!go.activeInHierarchy || seen.Contains(go) || excluded.Contains(go)) continue;
                    if (!UiWalk.Visible(go)) continue;
                    if (IsDialogueBubble(go)) continue; // the conversation section reads those
                    var cw = CustomWindowOf(go);
                    if (cw != null && Windows.IsModalLayer(cw)) continue; // modal screens handle those
                    seen.Add(go);
                    list.Add(PanelEntry(go, cw));
                }
            }
            var store = StoreUIManager.Instance;
            if (store != null && store.paperUICanvasObject != null)
            {
                try
                {
                    foreach (var go in UIDragHandler.GetActiveDockedPanels(store.paperUICanvasObject.transform))
                    {
                        if (go == null || seen.Contains(go) || excluded.Contains(go)) continue;
                        seen.Add(go);
                        list.Add(PanelEntry(go, CustomWindowOf(go)));
                    }
                }
                catch { }
            }

            // Pixel windows: containers and machines the player opened.
            foreach (var w in Items.OpenContainers())
            {
                var win = w;
                list.Add(new Open
                {
                    Key = "win:" + win.GetHashCode(),
                    Title = () => Items.WindowName(win),
                    Stamp = win.focusStamp,
                    Fill = sec =>
                    {
                        if (Items.IsResponseWindow(win)) { ResponseChoices(win, sec); return; }
                        PixelWalk.Collect(win, sec, sec.Key + "/");
                        // The title bar's text is the section name already.
                        string title = Items.WindowName(win);
                        sec.Items.RemoveAll(i => i.IsText && i.SafeLabel() == title);
                        bool hasItems = sec.Items.Exists(i => i.Target is GameItem);
                        bool hasInventory = false;
                        try { foreach (var inv in GraphUtils.FindChildrenType<GameInventory>(win)) { hasInventory = true; break; } } catch { }
                        // An empty slot already says "Empty <slot>" (the Aug Scanner's battery): no second "Empty."
                        bool emptySlot = sec.Items.Exists(i => i.Target is GameSlotInventory);
                        if (hasInventory && !hasItems && !emptySlot) sec.Items.Insert(0, new NavItem { Key = sec.Key + "/empty", Label = () => Loc.T("place_empty"), IsText = true });
                        if (win.canMove) sec.Add(new NavItem { Key = sec.Key + "/close", Label = () => Loc.T("ui_close"), Activate = () => CloseWindow(win) });
                    },
                    Close = () => CloseWindow(win),
                    Target = win,
                });
            }
            list.Sort((a, b) => b.Stamp.CompareTo(a.Stamp));
            return list;
        }

        /// <summary>The game's choice window (going out at night, scanned crate contents...): each choice is an item; activating it chooses.</summary>
        private static void ResponseChoices(PixelWindow win, NavSection sec)
        {
            var e = EmporiumEntry.Instance;
            var inv = win == e.responseWindowClosable ? e.responseInventoryClosable : e.responseInventory;
            foreach (var c in e.choices ?? new List<(GameItem, System.Action)>())
            {
                var it = c.Item1;
                if (it == null || it.parentInventory != (GameInventory)inv) continue;
                sec.Add(new NavItem
                {
                    Key = sec.Key + "/choice:" + it.GetHashCode(),
                    Target = it,
                    Label = () =>
                    {
                        string l = Items.Name(it);
                        string d = TextClean.Clean(it.shortDescription);
                        if (!string.IsNullOrEmpty(d)) l += ", " + d;
                        long v = 0;
                        try { v = it.GetCurrentValue(false, true, true, false, 0L); } catch { }
                        if (v > 0) l += ", " + Loc.N("item_value", v);
                        return l;
                    },
                    Details = () => Items.TooltipLines(it),
                    Activate = () =>
                    {
                        var a = EmporiumEntry.Instance.FindChoiceAction(it);
                        if (a == null) { SpeechOut.Focus(Loc.T("state_unavailable")); return; }
                        a();
                    },
                });
            }
            if (win.canMove) sec.Add(new NavItem { Key = sec.Key + "/close", Label = () => Loc.T("ui_close"), Activate = () => CloseWindow(win) });
        }

        public static void CloseWindow(PixelWindow w)
        {
            try
            {
                foreach (var it in w.parentItems)
                    if (it != null && it.contentWindow == w) { it.CloseContentWindow(); AudioManager.Instance.TryPlayOne(it.soundContainerClose, it.soundContainerOpen); return; }
            }
            catch { }
            WindowsHandler.CloseWindow(w);
        }

        private static bool IsDialogueBubble(GameObject go)
            => go.GetComponent<TextBubble>() != null || go.GetComponent<DialogBubbleClickAdvance>() != null || go.GetComponent<DialogChoiceBubble>() != null
               || go.GetComponentInChildren<DialogChoiceBubble>() != null && go.GetComponentsInChildren<UnityEngine.UI.Button>().Length == go.GetComponentsInChildren<DialogChoiceBubble>().Length;

        private static CustomUIWindow CustomWindowOf(GameObject go)
        {
            foreach (var w in Windows.CustomVisible())
                if (w.root == go) return w;
            return null;
        }

        private static Open PanelEntry(GameObject go, CustomUIWindow cw)
        {
            long stamp = 0;
            try { stamp = PaperPanelFocusStamp.GetStamp(go); } catch { }
            return new Open
            {
                Key = "panel:" + (cw != null ? cw.id : go.name + go.GetInstanceID()),
                Title = () => Titled(go) ?? (cw != null ? CustomTitle(cw, go) : PanelTitle(go)),
                Stamp = stamp,
                Fill = sec =>
                {
                    foreach (var r in Readers)
                    {
                        try { if (r(go, sec)) return; }
                        catch (Exception ex) { RateLimited.Warn("reader:" + go.name, "Panel reader failed for " + go.name + ": " + ex.Message); }
                    }
                    var close = cw?.frame != null ? cw.frame.closeButton : null;
                    var title = cw?.frame != null ? cw.frame.titleText : null;
                    UiWalk.Collect(go, sec, true, g => (close != null && g == close.gameObject) || (title != null && g == title.gameObject), sec.Key + "/");
                    // The panel's heading is the section name: do not list it again.
                    string head = Titled(go) ?? (cw != null ? CustomTitle(cw, go) : PanelTitle(go));
                    // Unless it carries an info tip: then it stays, so the tip is reachable in its details.
                    sec.Items.RemoveAll(i => i.IsText && i.SafeLabel() == head && !HasDetails(i));
                    // A close button is the last thing in a panel, wherever the prefab put it.
                    int ci = sec.Items.FindIndex(i => i.Activate != null && i.SafeLabel() == Loc.T("ui_close"));
                    if (ci >= 0 && ci < sec.Items.Count - 1) { var c = sec.Items[ci]; sec.Items.RemoveAt(ci); sec.Items.Add(c); }
                    // Leaving a place outside is the last choice too.
                    string ret = OutsidePanels.ReturnLabel();
                    int ri = string.IsNullOrEmpty(ret) ? -1 : sec.Items.FindIndex(i => i.Activate != null && i.SafeLabel() == ret);
                    if (ri >= 0 && ri < sec.Items.Count - 1) { var r = sec.Items[ri]; sec.Items.RemoveAt(ri); sec.Items.Add(r); }
                    // Closing the panel of a place outside would take its Return button away: not offered.
                    if (close != null && !OutsidePanels.IsPlacePanel(go) && UiWalk.Visible(close.gameObject)) sec.Add(UiWalk.ButtonItem(close, sec.Key + "/", () => Loc.T("ui_close")));
                },
                Close = () => ClosePanel(go, cw),
                Target = go,
            };
        }

        private static bool HasDetails(NavItem i)
        {
            try { var d = i.Details?.Invoke(); return d != null && d.Count > 0; } catch { return false; }
        }

        /// <summary>A CustomUI window's title bar text, else its first heading, else its id.</summary>
        private static string CustomTitle(CustomUIWindow cw, GameObject go)
        {
            try
            {
                if (cw.frame != null && cw.frame.titleText != null && !string.IsNullOrEmpty(cw.frame.titleText.text)) return TextClean.Clean(cw.frame.titleText.text);
            }
            catch { }
            return Heading(go) ?? Windows.Title(cw);
        }

        private static string Titled(GameObject go)
        {
            foreach (var t in Titlers)
            {
                try { var s = t(go); if (!string.IsNullOrEmpty(s)) return s; } catch { }
            }
            return null;
        }

        public static string PanelTitle(GameObject go)
        {
            string titled = Titled(go);
            if (titled != null) return titled;
            var su = go.GetComponent<StoreUI>();
            string key = "panel_" + (su != null && !string.IsNullOrEmpty(su.identifier) ? su.identifier : go.name).ToLowerInvariant().Replace(' ', '_');
            if (Loc.Has(key)) return Loc.T(key);
            string heading = Heading(go);
            if (!string.IsNullOrEmpty(heading)) return heading;
            return UiWalk.CleanName(go.name);
        }

        /// <summary>
        /// The panel's own heading: the first visible text in it, when that text is short, is not a button's or a
        /// control's label, and comes before any control (prefabs put the title at the top).
        /// </summary>
        public static string Heading(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<TMPro.TMP_Text>())
            {
                if (t == null || !UiWalk.TextVisible(t)) continue;
                if (t.GetComponentInParent<UnityEngine.UI.Selectable>() != null) continue; // a button's text
                if (UiWalk.LabelsAControl(t.gameObject)) return null; // the first text is a control's label: no heading
                string s = UiWalk.Read(t);
                if (string.IsNullOrEmpty(s)) continue;
                return s.Length <= 60 && !s.EndsWith(".") ? s : null;
            }
            return null;
        }

        /// <summary>Close a panel the way the game's Escape does for the topmost one.</summary>
        public static void ClosePanel(GameObject go, CustomUIWindow cw)
        {
            // The managers' own closes come first, custom windows included: the negotiation tablet is a custom window
            // whose manager must close it (closing only the window left the tablet thinking it was open, so the next
            // click "closed" it and it never came back).
            if (NegociationUIManager.Instance != null && go == NegociationUIManager.Instance.uiObject) { NegociationUIManager.Instance.CloseUI(); return; }
            if (PhoneUIManager.Instance != null && go == PhoneUIManager.Instance.phonePanel) { PhoneUIManager.Instance.CloseUI(); return; }
            // Panels whose manager must run its own close (state, tutorial steps, Repeat buttons): see Closers.
            foreach (var c in Closers)
            {
                try { if (c(go)) return; }
                catch (Exception ex) { RateLimited.Warn("closer:" + go.name, "Panel closer failed for " + go.name + ": " + ex.Message); }
            }
            if (cw != null)
            {
                if (cw.frame != null && cw.frame.closeButton != null && cw.frame.closeButton.isActiveAndEnabled) { UiWalk.Click(cw.frame.closeButton); return; }
                // A window built from a game prefab with its own frame (StoreUI): the game's close for its identifier.
                var sui = go != null ? go.GetComponent<StoreUI>() : null;
                if (sui != null && !string.IsNullOrEmpty(sui.identifier) && StoreUIManager.Instance != null) { go.SetActive(false); return; }
                cw.Close();
                return;
            }
            go.SetActive(false);
        }
    }
}
