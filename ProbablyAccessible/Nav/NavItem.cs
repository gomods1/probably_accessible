using System;
using System.Collections.Generic;

namespace ProbablyAccessible.Nav
{
    /// <summary>
    /// One focusable thing: a button, a text line, an item in an inventory, a store object.
    /// Labels and details are providers, read when spoken, so they always show current state.
    /// </summary>
    internal sealed class NavItem
    {
        /// <summary>Stable identity within its section, used to keep focus across rebuilds.</summary>
        public string Key;
        public Func<string> Label;
        /// <summary>Extra lines for the details buffer (line 0, the label, is added by the navigator).</summary>
        public Func<List<string>> Details;
        /// <summary>Enter. Null: the item is read-only (Enter says so).</summary>
        public Action Activate;
        /// <summary>Left/Right on value controls (dropdowns, sliders): +1/-1. Returns true when handled.</summary>
        public Func<int, bool> Adjust;
        /// <summary>Adjust says its own result (a page turned and what it shows): the navigator stays quiet.</summary>
        public bool AdjustSpeaks;
        /// <summary>What Enter does is said by the action itself or by the event it starts (a customer comes in): the navigator
        /// does not read the label again when it changes.</summary>
        public bool ActivateSpeaks;
        /// <summary>Ctrl+Enter / Shift+Enter / Ctrl+Shift+Enter on items (quick moves). Argument: 0 ctrl, 1 shift, 2 ctrl+shift (the game's alt).</summary>
        public Func<int, bool> Modified;
        /// <summary>A reading that moves by itself (a temperature): while focused, each new value is spoken.</summary>
        public Func<string> Live;
        /// <summary>Called when focus lands here (hover sync).</summary>
        public Action OnFocus;
        /// <summary>The underlying object (GameItem, GameObject, element).</summary>
        public object Target;
        /// <summary>Spoken instead of nothing when Enter is pressed on a read-only item.</summary>
        public bool IsText;

        public string SafeLabel()
        {
            try { return Label?.Invoke() ?? ""; }
            catch (Exception ex) { Core.RateLimited.Warn("label:" + Key, "Label failed for " + Key + ": " + ex.Message); return ""; }
        }
    }

    internal sealed class NavSection
    {
        public string Key;
        public Func<string> Name;
        public readonly List<NavItem> Items = new List<NavItem>();
        /// <summary>Spoken when the section is empty and focused.</summary>
        public string EmptyText;
        /// <summary>Optional extra text spoken after the section name on entry (a panel's message).</summary>
        public Func<string> Intro;
        /// <summary>Backspace inside this section (close the panel it belongs to). Null: the screen's Back.</summary>
        public Action Back;
        /// <summary>Item focus starts on when the section is first focused (a selected tab, a selected choice).</summary>
        public string DefaultItemKey;

        public int StartItem()
        {
            if (DefaultItemKey == null) return 0;
            int i = Items.FindIndex(x => x.Key == DefaultItemKey);
            return i < 0 ? 0 : i;
        }

        public NavSection(string key, Func<string> name) { Key = key; Name = name; }

        public NavItem Add(NavItem i) { if (i != null) Items.Add(i); return i; }

        public string SafeName()
        {
            try { return Name?.Invoke() ?? Key; }
            catch { return Key; }
        }
    }
}
