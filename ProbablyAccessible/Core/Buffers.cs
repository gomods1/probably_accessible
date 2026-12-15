using System;
using System.Collections.Generic;
using ProbablyAccessible.Speech;

namespace ProbablyAccessible.Core
{
    /// <summary>
    /// A named list with a review cursor. Index 0 is the top item (newest event / the focused thing's name).
    /// No wrap.
    /// </summary>
    internal sealed class ReviewBuffer
    {
        private readonly List<string> _items = new List<string>();
        private readonly int _max;
        private int _cursor = -1;
        private readonly string _key;

        /// <summary>Resolved on every use, so it follows the game's language.</summary>
        public string Name => Loc.T(_key);
        public bool FollowLatest;
        /// <summary>Rebuilds content on demand (status, help). Returning null marks the buffer unavailable.</summary>
        public Func<List<string>> Refresher;

        public ReviewBuffer(string key, int max = 300)
        {
            _key = key;
            _max = max;
        }

        public int Count => _items.Count;
        public int Cursor => _cursor;

        public void Add(string item)
        {
            if (string.IsNullOrEmpty(item)) return;
            _items.Insert(0, item);
            if (_cursor >= 0) _cursor++;
            while (_items.Count > _max) _items.RemoveAt(_items.Count - 1);
            if (_cursor >= _items.Count) _cursor = _items.Count - 1;
        }

        /// <summary>Replaces the content; the cursor resets only when the content changed.</summary>
        public bool SetItems(IList<string> items, int cursor = -1)
        {
            bool same = items != null && items.Count == _items.Count;
            if (same)
                for (int i = 0; i < items.Count; i++)
                    if (items[i] != _items[i]) { same = false; break; }
            if (same) return false;
            _items.Clear();
            if (items != null)
                foreach (var i in items)
                    if (!string.IsNullOrEmpty(i)) _items.Add(i);
            _cursor = Math.Min(cursor, _items.Count - 1);
            return true;
        }

        public void Refresh()
        {
            if (Refresher == null) return;
            List<string> content = null;
            try { content = Refresher(); }
            catch (Exception ex) { Log.Warn("Buffer " + Name + " refresh failed: " + ex.Message); }
            SetItems(content ?? new List<string>());
        }

        public void ResetCursor(int to = -1) => _cursor = Math.Min(to, _items.Count - 1);

        /// <summary>Further down the list (Ctrl+Up: older events, next detail line).</summary>
        public string Deeper(out bool atEnd)
        {
            atEnd = false;
            if (_items.Count == 0) return null;
            if (_cursor < _items.Count - 1) _cursor++;
            else atEnd = true;
            return _items[_cursor];
        }

        /// <summary>Back toward the top (Ctrl+Down).</summary>
        public string TowardTop(out bool atTop)
        {
            atTop = false;
            if (_items.Count == 0) return null;
            if (_cursor > 0) _cursor--;
            else { _cursor = 0; atTop = true; }
            return _items[_cursor];
        }

        public string First() { if (_items.Count == 0) return null; _cursor = 0; return _items[0]; }
        public string LastItem() { if (_items.Count == 0) return null; _cursor = _items.Count - 1; return _items[_cursor]; }
        public IList<string> Items => _items;
    }

    /// <summary>
    /// Review buffers (base section 11). Ctrl+Up reads further (the focused thing's next detail line, an older
    /// event), Ctrl+Down comes back toward the top, Ctrl+Home/End jump to the ends, Ctrl+Left/Right switch buffers
    /// (skipping empty ones). Every focus change fills Details with that thing only (line 0 = its name) and makes
    /// it current, so Ctrl+Up right after focusing a thing reads its first detail line.
    /// </summary>
    internal static class Buffers
    {
        public static ReviewBuffer Details, Events, Story, Status, Help;
        private static readonly List<ReviewBuffer> All = new List<ReviewBuffer>();
        private static int _current;

        public static void Init(Func<List<string>> status, Func<List<string>> help)
        {
            Details = new ReviewBuffer("buf_details", 200);
            Events = new ReviewBuffer("buf_events", 300) { FollowLatest = true };
            Story = new ReviewBuffer("buf_story", 500) { FollowLatest = true };
            Status = new ReviewBuffer("buf_status", 80) { Refresher = status };
            Help = new ReviewBuffer("buf_help", 200) { Refresher = help };
            All.Clear();
            All.AddRange(new[] { Details, Events, Story, Status, Help });
            _current = 1;
        }

        public static ReviewBuffer Current => All.Count > 0 ? All[_current] : null;

        public static void AddEvent(string t) => Events?.Add(t);
        public static void AddStory(string t) => Story?.Add(t);

        /// <summary>A focus change: the focused thing's lines (line 0 its summary) become the current buffer.</summary>
        public static void SetDetails(IList<string> lines)
        {
            if (Details == null) return;
            Details.SetItems(lines, 0);
            Details.ResetCursor(0);
            if (lines != null && lines.Count > 0) _current = All.IndexOf(Details);
        }

        public static void ClearDetails()
        {
            Details?.SetItems(new List<string>());
            if (Current == Details) _current = All.IndexOf(Events);
        }

        public static void Deeper()
        {
            var b = Current;
            if (b == null) return;
            if (b.Refresher != null && b.Count == 0) b.Refresh();
            string s = b.Deeper(out bool end);
            if (s == null) { SpeechOut.Say(Loc.T("buf_empty", b.Name)); return; }
            SpeechOut.Say(end ? Loc.T("buf_end") + ". " + s : s);
        }

        public static void TowardTop()
        {
            var b = Current;
            if (b == null) return;
            string s = b.TowardTop(out bool top);
            if (s == null) { SpeechOut.Say(Loc.T("buf_empty", b.Name)); return; }
            SpeechOut.Say(top ? Loc.T("buf_top") + ". " + s : s);
        }

        public static void Home() => Speak(Current?.First());
        public static void End() => Speak(Current?.LastItem());

        public static void Switch(int dir)
        {
            int n = All.Count;
            for (int step = 1; step <= n; step++)
            {
                int idx = ((_current + dir * step) % n + n) % n;
                var b = All[idx];
                b.Refresh();
                if (b.Count == 0) continue;
                _current = idx;
                b.ResetCursor(-1);
                SpeechOut.Say(Loc.T("buf_summary", b.Name, b.Count));
                return;
            }
            SpeechOut.Say(Loc.T("buf_all_empty"));
        }

        /// <summary>Make a buffer current (used by HUD keys outside menus).</summary>
        public static void Select(ReviewBuffer b)
        {
            int i = All.IndexOf(b);
            if (i >= 0) _current = i;
        }

        private static void Speak(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                SpeechOut.Say(Loc.T("buf_empty", Current?.Name ?? ""));
                return;
            }
            SpeechOut.Say(text);
        }
    }
}
