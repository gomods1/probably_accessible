using System;
using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Game;
using ProbablyAccessible.Nav;
using UnityEngine;
using UnityEngine.UI;

namespace ProbablyAccessible.Screens
{
    /// <summary>
    /// The mod's "Extra help" page, opened from its group in the game's options: aids that do some of the player's
    /// searching, all off unless turned on (the game is about spotting things; nobody gets these without asking).
    /// A real window made with the game's own builder and controls, so it looks like the options and works with the mouse.
    /// Changes apply at once. It sits on top of the options window and goes away with it.
    /// </summary>
    internal sealed class ExtraHelpScreen : NavScreen
    {
        private const string Id = "probably_accessible_help";
        private static CustomUIWindow _w;

        private sealed class Aid
        {
            public string Key, Text;
            public Func<bool> Get;
            public Action<bool> Set;
        }

        private static readonly Aid[] Aids =
        {
            new Aid { Key = "flagged", Text = "xh_flagged", Get = () => Settings.ListFlagged, Set = v => Settings.ListFlagged = v },
            new Aid { Key = "counts", Text = "xh_counts", Get = () => Settings.CountFlagged, Set = v => Settings.CountFlagged = v },
            new Aid { Key = "buyer", Text = "xh_buyer", Get = () => Settings.ListBuyerGoods, Set = v => Settings.ListBuyerGoods = v },
        };

        public ExtraHelpScreen() { CustomWindowScreen.Dedicated.Add(Id); }

        public static bool IsOpen => _w != null && _w.IsAlive && _w.IsVisible;

        public static int On { get { int n = 0; foreach (var a in Aids) if (a.Get()) n++; return n; } }
        public static int Count => Aids.Length;

        public static void Open()
        {
            var m = CustomUIManager.Instance;
            if (m == null || IsOpen) return;
            // The same layer, frame and row layout as the game's options (GameOptionUIManager.OpenUI / BuildEntry).
            // Escape closes this page only: the mod handles it (InputGate.EscapeOwned), or the game would close the options below.
            var b = m.CreateWindow(Id, Loc.T("xh_page"), StoreUIManager.Instance != null ? "meta" : "menu", m.optionUIPrefab)
                .SetCloseOnEscape(false).OnClose(() => _w = null);
            b.BeginScrollFlexible();
            b.AddLabel(Loc.T("xh_note"), "note");
            b.AddSeparator(null, 2);
            foreach (var a in Aids)
            {
                var aid = a;
                string link = "pahelp:" + aid.Key;
                TMPIconHover.CustomLinks[link] = () => Loc.T(aid.Text + "_help");
                b.BeginRow(4f, TextAnchor.MiddleLeft);
                b.AddLabel(Loc.T(aid.Text) + " <link=\"" + link + "\"><sprite name=\"info\" tint=1></link>", "label_" + aid.Key);
                b.AddFlexibleSpace();
                b.AddToggle("", aid.Get(), v => { aid.Set(v); Settings.Save(); }, aid.Key);
                b.End();
            }
            b.End();
            _w = b.Show();
        }

        public static void Close()
        {
            OptionsScreen.ReturnToHelp();
            var w = _w;
            _w = null;
            if (w != null && w.IsAlive) w.Close();
        }

        public override string Key => "extrahelp";
        public override string Name => Loc.T("xh_page");
        public override string Message() => Loc.T("xh_note");

        public override bool IsActive()
        {
            if (!IsOpen) return false;
            // The options below closed some other way (their key, a scene change): this page goes with them.
            if (GameOptionUIManager.Instance == null || !GameOptionUIManager.Instance.IsOpen) { var w = _w; _w = null; w.Close(); return false; }
            return SpecializationScreen.IsTop(_w);
        }

        public override void Build(List<NavSection> sections)
        {
            var sec = new NavSection("aids", () => Name);
            foreach (var sr in _w.root.GetComponentsInChildren<ScrollRect>(false))
            {
                var rows = new List<NavSection>();
                OptionsScreen.ReadRows(sr.content, rows, () => Name);
                foreach (var r in rows) foreach (var i in r.Items) sec.Add(i);
                break;
            }
            sec.Add(new NavItem { Key = "close", Label = () => Loc.T("ui_close"), Activate = Close });
            sections.Add(sec);
        }

        public override bool HandleKeys()
        {
            if (Keys.Down(KeyCode.Escape)) { Close(); return true; }
            return false;
        }

        public override bool Back() { Close(); return true; }

        public override List<string> HelpLines() => new List<string> { Loc.T("help_extra") };
    }
}
