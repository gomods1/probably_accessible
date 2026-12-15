using System;
using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Speech;
using UnityEngine;

namespace ProbablyAccessible.Nav
{
    /// <summary>A small mod menu over the current screen (an inventory's sort options): a list of actions, Backspace or Escape closes it.</summary>
    internal sealed class OverlayMenu : NavScreen
    {
        private static string _title;
        private static Func<List<NavItem>> _items;
        private static Func<bool> _alive;

        public static bool IsOpen => _items != null;

        public static void Open(string title, Func<List<NavItem>> items, Func<bool> alive = null)
        {
            _title = title; _items = items; _alive = alive;
            Navigator.RefreshSoon(0f);
        }

        public static void Close() { _items = null; _alive = null; }

        public override string Key => "overlay_menu:" + _title;
        public override string Name => _title;
        public override bool IsOverlay => true;
        public override float RefreshInterval => 0.5f;

        public override bool IsActive()
        {
            if (_items == null) return false;
            if (_alive != null && !_alive()) { Close(); return false; }
            return true;
        }

        public override void Build(List<NavSection> sections)
        {
            var sec = new NavSection("menu", () => _title);
            foreach (var i in _items()) sec.Add(i);
            sections.Add(sec);
        }

        public override void OnEnter() => InputGate.ModalOpen = true;
        public override void OnExit() => InputGate.ModalOpen = false;

        public override bool Back() { Close(); SpeechOut.Focus(Loc.T("menu_closed")); return true; }

        public override bool HandleKeys()
        {
            if (Keys.Down(KeyCode.Escape)) { Back(); return true; }
            return false;
        }

        /// <summary>A menu entry that closes the menu, then runs.</summary>
        public static NavItem Entry(string key, Func<string> label, Action run, Func<bool> enabled = null)
        {
            return new NavItem
            {
                Key = key,
                Label = () => label() + (enabled == null || enabled() ? "" : ", " + Loc.T("state_unavailable")),
                Activate = () =>
                {
                    if (enabled != null && !enabled()) { SpeechOut.Focus(Loc.T("act_not_now")); return; }
                    Close();
                    run();
                },
            };
        }
    }
}
