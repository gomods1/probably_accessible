using System;
using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Speech;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ProbablyAccessible.Nav
{
    /// <summary>
    /// The keyboard navigation layer (base 10.4) for a mouse-only game. One key grammar everywhere:
    /// Tab / Shift+Tab sections (wrap), Up / Down items (no wrap), Left / Right values or items, Home / End,
    /// Enter activates (Ctrl / Shift / Alt + Enter: the game's quick moves on items), Backspace goes back or closes
    /// the focused panel. Escape is left to the game, which closes the topmost window or opens its pause menu.
    /// The active screen is chosen every frame from game state; sections are rebuilt every refresh and focus is kept
    /// by key.
    /// </summary>
    internal static class Navigator
    {
        private static readonly List<NavScreen> Screens = new List<NavScreen>();
        private static NavScreen _screen;
        private static List<NavSection> _sections = new List<NavSection>();
        private static int _sec, _item;
        private static string _secKey, _itemKey;
        private static float _nextRefresh, _graceUntil, _announceAt;
        private static bool _pendingAnnounce;
        private static string _lastLabel;
        private static string _watchLabelKey;
        private static float _watchUntil;
        private static readonly HashSet<string> _seenSections = new HashSet<string>();
        private static readonly List<(string Grabbed, string Sec, string Item)> _returnTo = new List<(string, string, string)>();

        public static NavScreen Current => _screen;
        public static NavItem FocusedItem => Valid() ? _sections[_sec].Items.Count > _item && _item >= 0 ? _sections[_sec].Items[_item] : null : null;
        public static NavSection FocusedSection => Valid() ? _sections[_sec] : null;

        public static void Register(NavScreen s) => Screens.Add(s);

        private static bool Valid() => _sec >= 0 && _sec < _sections.Count;

        public static void Tick()
        {
            NavScreen active = null;
            foreach (var s in Screens)
            {
                bool on = false;
                try { on = s.IsActive(); }
                catch (Exception ex) { RateLimited.Warn("active:" + s.Key, "IsActive failed for " + s.Key + ": " + ex.Message); }
                if (on) { active = s; break; }
            }

            if (active == null || _screen == null || active.Key != _screen.Key)
                SwitchScreen(active);
            InputGate.NavActive = _screen != null && !TextFieldFocused();
            if (_screen == null) return;

            if (Time.unscaledTime >= _nextRefresh)
            {
                Rebuild(false);
                _nextRefresh = Time.unscaledTime + _screen.RefreshInterval;
            }

            if (_pendingAnnounce && Time.unscaledTime >= _announceAt && LocalizationReady() && !ScreenBusy())
            {
                _pendingAnnounce = false;
                AnnounceScreen();
            }

            if (!InputGate.Typing) WatchLabel(); // a half-typed word is not news
            WatchLive();
            if (Time.unscaledTime < _graceUntil || _pendingAnnounce) return; // keys wait for the screen's announcement
            if (TextFieldFocused()) { HandleTextField(); return; }
            if (TypingJustEnded()) { EndTyping(); return; }
            HandleKeys();
        }

        // The screen under a mod overlay (an item's action menu), kept as it was so closing the overlay returns to it.
        private static NavScreen _under;
        private static string _underSec, _underItem;
        private static HashSet<string> _underSeen;

        private static void SwitchScreen(NavScreen s)
        {
            var prev = _screen;
            bool toOverlay = s != null && s.IsOverlay && prev != null && !prev.IsOverlay;
            bool fromOverlay = prev != null && prev.IsOverlay && s != null && _under != null && s.Key == _under.Key;
            // One mod menu opened from another (an item's positions from its actions): the screen below is still below.
            bool overToOver = prev != null && prev.IsOverlay && s != null && s.IsOverlay && _under != null;
            if (prev != null && !toOverlay)
            {
                try { prev.OnExit(); } catch (Exception ex) { Log.Warn("OnExit " + prev.Key + ": " + ex.Message); }
            }
            if (prev != null && prev.IsOverlay && _under != null && !fromOverlay && !overToOver)
            {
                try { _under.OnExit(); } catch (Exception ex) { Log.Warn("OnExit " + _under.Key + ": " + ex.Message); }
                _under = null;
            }
            if (toOverlay)
            {
                _under = prev;
                _underSec = _secKey; _underItem = _itemKey;
                _underSeen = new HashSet<string>(_seenSections);
            }
            _screen = s;
            if (fromOverlay)
            {
                // Back where we were: no screen announcement; new panels still take focus, a vanished item moves it.
                _under = null;
                _secKey = _underSec; _itemKey = _underItem;
                _seenSections.Clear();
                foreach (var k in _underSeen) _seenSections.Add(k);
                _pendingAnnounce = false;
                Log.Info("Screen: " + s.Key + " (back from overlay)");
                Rebuild(false);
                // The details buffer still holds the overlay's last item: give it back to the item focus returns to.
                var back = FocusedItem;
                if (back != null) { string l = back.SafeLabel(); FillDetails(back, l); _lastLabel = l; }
                else Buffers.ClearDetails();
                _nextRefresh = Time.unscaledTime + s.RefreshInterval;
                _graceUntil = Time.unscaledTime + 0.1f;
                return;
            }
            _sections = new List<NavSection>();
            _sec = 0; _item = 0; _secKey = null; _itemKey = null;
            _held = false; _pendingFocusAnnounce = false; // the screen's own announcement says where focus is
            _seenSections.Clear();
            _returnTo.Clear();
            Buffers.ClearDetails();
            if (s == null) return;
            Log.Info("Screen: " + s.Key);
            try { s.OnEnter(); } catch (Exception ex) { Log.Warn("OnEnter " + s.Key + ": " + ex.Message); }
            Rebuild(true);
            _nextRefresh = Time.unscaledTime + s.RefreshInterval;
            _graceUntil = Time.unscaledTime + 0.2f;
            // Give the UI a moment to fill its texts before the opening announcement.
            _pendingAnnounce = true;
            _announceAt = Time.unscaledTime + 0.15f;
        }

        /// <summary>Force a rebuild now (after an action that changes the screen) and re-announce focus if it moved.</summary>
        public static void RefreshSoon(float delay = 0.1f) => _nextRefresh = Time.unscaledTime + delay;

        /// <summary>The same screen, somewhere else (back home from a night out): enter it again, announcement included.</summary>
        public static void Reenter()
        {
            if (_screen == null || _screen.IsOverlay) return;
            Log.Info("Screen: " + _screen.Key + " (re-entered)");
            SwitchScreen(_screen);
        }

        private static bool ScreenBusy()
        {
            try { return _screen != null && _screen.Busy; } catch { return false; }
        }

        private static void Rebuild(bool entering)
        {
            var fresh = new List<NavSection>();
            try { _screen.Build(fresh); }
            catch (Exception ex) { RateLimited.Warn("build:" + _screen.Key, "Build failed for " + _screen.Key + ": " + ex); }
            fresh.RemoveAll(x => x == null);

            // New sections that ask for focus (a panel that just opened, dialogue choices) take it.
            NavSection grab = null;
            foreach (var sec in fresh)
            {
                bool isNew = !_seenSections.Contains(sec.Key);
                if (isNew && !entering && grab == null && AutoFocus.Contains(sec.Key.Split(':')[0]) && !(StayPut != null && SafeStay(sec))) grab = sec;
            }
            _seenSections.Clear();
            foreach (var sec in fresh) _seenSections.Add(sec.Key);

            _sections = fresh;
            if (entering)
            {
                string def = null;
                try { def = _screen.DefaultSection(); } catch { }
                _sec = def != null ? Math.Max(0, _sections.FindIndex(x => x.Key == def)) : FirstNonEmpty();
                _item = Valid() ? _sections[_sec].StartItem() : 0;
                string defItem = null;
                try { defItem = _screen.DefaultItem(); } catch { }
                if (defItem != null && Valid())
                {
                    int di = _sections[_sec].Items.FindIndex(x => x.Key == defItem);
                    if (di >= 0) _item = di;
                }
                Remember();
                return;
            }
            if (grab != null)
            {
                // Remember where the player was, so closing this panel brings them back there.
                if (_secKey != null && _secKey != grab.Key)
                {
                    _returnTo.RemoveAll(r => r.Grabbed == grab.Key);
                    _returnTo.Add((grab.Key, _secKey, _itemKey));
                    if (_returnTo.Count > 8) _returnTo.RemoveAt(0);
                }
                _pendingFocusAnnounce = false;
                _sec = _sections.IndexOf(grab);
                _item = grab.StartItem();
                Remember();
                if (Held()) return;
                AnnounceSection(true);
                return;
            }
            // Keep focus by key.
            int si = _secKey != null ? _sections.FindIndex(x => x.Key == _secKey) : -1;
            if (si < 0)
            {
                if (_pendingFocusAnnounce && !_held && Time.unscaledTime < _pendingFocusUntil) return;
                _pendingFocusAnnounce = false;
                _held = false;
                if (_sections.Count == 0) { _sec = 0; _item = 0; return; }
                // Back to what was focused when this panel took focus (the object that opened it).
                int back = _returnTo.FindLastIndex(r => r.Grabbed == _secKey);
                if (back >= 0)
                {
                    var r = _returnTo[back];
                    _returnTo.RemoveAt(back);
                    int bs = _sections.FindIndex(x => x.Key == r.Sec);
                    if (bs >= 0)
                    {
                        _sec = bs;
                        int bi = r.Item != null ? _sections[bs].Items.FindIndex(x => x.Key == r.Item) : -1;
                        _item = bi >= 0 ? bi : _sections[bs].StartItem();
                        Remember();
                        if (!Held()) AnnounceSection(true);
                        return;
                    }
                }
                _sec = Mathf.Clamp(_sec, 0, _sections.Count - 1);
                _item = 0;
                Remember();
                // The section we were in disappeared (a panel closed): say where focus landed.
                if (_secKey != null && !Held()) AnnounceSection(true);
                return;
            }
            _sec = si;
            var items = _sections[_sec].Items;
            int ii = _itemKey != null ? items.FindIndex(x => x.Key == _itemKey) : -1;
            if (_pendingFocusAnnounce)
            {
                if (_held && (ScreenBusy() || (HoldAnnouncements != null && SafeHold())) && Time.unscaledTime < _pendingFocusUntil) { if (ii >= 0) _item = ii; return; }
                _held = false;
                _pendingFocusAnnounce = false;
                _item = ii >= 0 ? ii : 0;
                Remember();
                AnnounceSection(true);
                return;
            }
            if (ii >= 0) { _item = ii; return; }
            if (items.Count == 0) { _item = 0; _itemKey = null; return; }
            bool moved = _itemKey != null;
            _item = Mathf.Clamp(_item, 0, items.Count - 1);
            Remember();
            if (moved && !Held()) AnnounceFocus(false);
        }

        /// <summary>A panel that just opened does not take focus when this says so (the player is sending goods to the
        /// counter one after another, and the next key is meant for the list they are in).</summary>
        public static Func<NavSection, bool> StayPut;

        private static bool SafeStay(NavSection s)
        {
            try { return StayPut(s); } catch { return false; }
        }

        /// <summary>While this says so (a customer changing over at the counter), focus moves made by the screen itself
        /// are not spoken at once: they wait until it clears, so the arrival line comes before the panels' news.</summary>
        public static Func<bool> HoldAnnouncements;
        private static bool _held;

        private static bool SafeHold()
        {
            try { return HoldAnnouncements(); } catch { return false; }
        }

        private static bool Held()
        {
            if (!ScreenBusy() && (HoldAnnouncements == null || !SafeHold())) return false;
            _held = true;
            _pendingFocusAnnounce = true;
            _pendingFocusUntil = Time.unscaledTime + 15f;
            return true;
        }

        private static bool LocalizationReady()
        {
            bool done = true;
            try { done = UnityEngine.Localization.Settings.LocalizationSettings.InitializationOperation.IsDone; }
            catch { }
            if (!done) { _localeReadyAt = -1f; return false; }
            // Labels with LocalizeStringEvent refresh a few frames after the locale is ready.
            if (_localeReadyAt < 0f) _localeReadyAt = Time.unscaledTime;
            return Time.unscaledTime - _localeReadyAt > 0.4f;
        }
        private static float _localeReadyAt = -1f;

        /// <summary>Section key prefixes that take focus when they appear.</summary>
        public static readonly HashSet<string> AutoFocus = new HashSet<string>();

        private static int FirstNonEmpty()
        {
            for (int i = 0; i < _sections.Count; i++) if (_sections[i].Items.Count > 0) return i;
            return 0;
        }

        private static void Remember()
        {
            if (!Valid()) { _secKey = null; _itemKey = null; return; }
            _secKey = _sections[_sec].Key;
            var items = _sections[_sec].Items;
            _itemKey = _item >= 0 && _item < items.Count ? items[_item].Key : null;
        }

        // ---------------------------------------------------------------- announcements

        private static bool _modAnnounced;

        private static void AnnounceScreen()
        {
            // The mod's startup line waits for the first screen: before that the game has not applied its saved
            // language yet (the locale follows the system's), so the line would come out in the wrong language.
            if (!_modAnnounced) { _modAnnounced = true; SpeechOut.Say(Loc.T("mod_loaded", Plugin.Version)); }
            // A mod menu whose only section repeats its name: the section announcement says it all.
            if (_screen.IsOverlay && Valid() && _sections[_sec].SafeName() == _screen.Name) { AnnounceSection(true); return; }
            var parts = new List<string>();
            parts.Add(_screen.Name);
            string msg = null;
            try { msg = _screen.Message(); } catch (Exception ex) { Log.Warn("Message " + _screen.Key + ": " + ex.Message); }
            if (!string.IsNullOrEmpty(msg)) parts.Add(msg);
            SpeechOut.Event(string.Join(". ", parts.ToArray()));
            AnnounceSection(false);
        }

        private static void AnnounceSection(bool withName)
        {
            if (_held) { _held = false; _pendingFocusAnnounce = false; } // spoken now: nothing left to say later
            if (!Valid())
            {
                SpeechOut.Focus(Loc.T("nav_nothing"));
                return;
            }
            var sec = _sections[_sec];
            string intro = null;
            try { intro = sec.Intro?.Invoke(); } catch { }
            string head = sec.SafeName();
            if (sec.Items.Count == 0)
            {
                string empty = sec.EmptyText ?? Loc.T("nav_empty");
                SpeechOut.Focus(head + ". " + (string.IsNullOrEmpty(intro) || intro == empty ? "" : intro + ". ") + empty);
                Buffers.SetDetails(new List<string> { head + ". " + (sec.EmptyText ?? Loc.T("nav_empty")) });
                return;
            }
            string label = sec.Items[_item].SafeLabel();
            string text = head + ", " + Loc.N("nav_items", sec.Items.Count) + ". " + (string.IsNullOrEmpty(intro) ? "" : intro + ". ") + label;
            SpeechOut.Focus(text);
            FillDetails(sec.Items[_item], label);
            _lastLabel = label;
            try { sec.Items[_item].OnFocus?.Invoke(); } catch { }
        }

        private static void AnnounceFocus(bool edge)
        {
            var it = FocusedItem;
            if (_held) { _held = false; _pendingFocusAnnounce = false; }
            if (it == null) { AnnounceSection(true); return; }
            string label = it.SafeLabel();
            int count = Valid() ? _sections[_sec].Items.Count : 0;
            string said = edge ? label + ". " + Loc.T(count == 1 ? "nav_only" : _item == 0 ? "nav_first" : "nav_last") : label;
            SpeechOut.Focus(Settings.SayPosition && count > 1 ? said + ". " + Loc.T("nav_of", _item + 1, count) : said);
            FillDetails(it, label);
            _lastLabel = label;
            try { it.OnFocus?.Invoke(); } catch (Exception ex) { RateLimited.Warn("onfocus", "OnFocus failed: " + ex.Message); }
        }

        private static void FillDetails(NavItem it, string label)
        {
            var lines = new List<string> { TextClean.Clean(label) };
            if (it.Details != null)
            {
                try
                {
                    var d = it.Details();
                    if (d != null)
                        foreach (var l in d)
                        {
                            string c = TextClean.Clean(l);
                            if (!string.IsNullOrEmpty(c) && c != lines[0] && !lines.Contains(c)) lines.Add(c);
                        }
                }
                catch (Exception ex) { RateLimited.Warn("details", "Details failed: " + ex.Message); }
            }
            var sec = FocusedSection;
            if (sec != null && sec.Items.Count > 1) lines.Add(Loc.T("nav_position", _item + 1, sec.Items.Count, sec.SafeName()));
            Buffers.SetDetails(lines);
        }

        /// <summary>After Enter, speak the focused item again if its label changed (a toggle flipped, a value moved).</summary>
        private static void WatchLabel()
        {
            if (_watchLabelKey == null) return;
            if (Time.unscaledTime > _watchUntil) { _watchLabelKey = null; return; }
            var it = FocusedItem;
            if (it == null || it.Key != _watchLabelKey) { _watchLabelKey = null; return; }
            string now = it.SafeLabel();
            if (!string.IsNullOrEmpty(now) && now != _lastLabel)
            {
                _lastLabel = now;
                _watchLabelKey = null;
                SpeechOut.Focus(now);
                FillDetails(it, now);
            }
        }

        private static string _liveKey, _liveValue;
        private static float _liveNext;

        /// <summary>The focused reading's new values, at most one every two seconds so they never pile up.</summary>
        private static void WatchLive()
        {
            var it = FocusedItem;
            if (it?.Live == null || !Settings.LiveReadings) { _liveKey = null; return; }
            string now = null;
            try { now = it.Live(); } catch { }
            if (it.Key != _liveKey) { _liveKey = it.Key; _liveValue = now; _liveNext = Time.unscaledTime + 2f; return; }
            if (string.IsNullOrEmpty(now) || now == _liveValue || Time.unscaledTime < _liveNext) return;
            _liveValue = now;
            _liveNext = Time.unscaledTime + 2f;
            _lastLabel = it.SafeLabel();
            SpeechOut.Focus(now);
        }

        public static void Reannounce() => AnnounceFocus(false);

        // ---------------------------------------------------------------- keys

        private static void HandleKeys()
        {
            if (Keys.Alt) return; // Alt+Enter toggles fullscreen; Alt combinations are not the mod's
            if (Keys.Ctrl && !(Keys.Down(KeyCode.Return) || Keys.Down(KeyCode.KeypadEnter))) return; // Ctrl+arrows belong to the buffers
            bool handled = false;
            // Read before: a screen that closes itself on Escape no longer owns the key, and the game, which may look at it
            // later this frame, would close the window below as well (or open its pause menu).
            bool escape = Keys.Down(KeyCode.Escape);
            try { handled = _screen.HandleKeys(); }
            catch (Exception ex) { RateLimited.Warn("keys:" + _screen.Key, "HandleKeys failed: " + ex.Message); }
            if (handled) { if (escape) InputGate.Claim(KeyCode.Escape); return; }

            if (Keys.Down(KeyCode.Tab)) { MoveSection(Keys.Shift ? -1 : 1); return; }
            if (Keys.Repeat(KeyCode.DownArrow)) { MoveItem(1); return; }
            if (Keys.Repeat(KeyCode.UpArrow)) { MoveItem(-1); return; }
            if (Keys.Repeat(KeyCode.RightArrow)) { if (!Adjust(1)) MoveItem(1); return; }
            if (Keys.Repeat(KeyCode.LeftArrow)) { if (!Adjust(-1)) MoveItem(-1); return; }
            if (Keys.Down(KeyCode.Home)) { Jump(true); return; }
            if (Keys.Down(KeyCode.End)) { Jump(false); return; }
            if (Keys.Down(KeyCode.PageDown)) { MoveItem(10); return; }
            if (Keys.Down(KeyCode.PageUp)) { MoveItem(-10); return; }
            if (Keys.Down(KeyCode.Return) || Keys.Down(KeyCode.KeypadEnter)) { Activate(); return; }
            if (Keys.Down(KeyCode.Backspace)) { Back(); return; }
        }

        private static void MoveSection(int dir)
        {
            if (_sections.Count == 0) { SpeechOut.Focus(Loc.T("nav_nothing")); return; }
            int n = _sections.Count;
            _sec = ((_sec + dir) % n + n) % n;
            _item = 0;
            Remember();
            AnnounceSection(true);
        }

        private static void MoveItem(int delta)
        {
            if (!Valid()) { SpeechOut.Focus(Loc.T("nav_nothing")); return; }
            var items = _sections[_sec].Items;
            if (items.Count == 0) { AnnounceSection(true); return; }
            int target = Mathf.Clamp(_item + delta, 0, items.Count - 1);
            bool edge = target == _item;
            _item = target;
            Remember();
            AnnounceFocus(edge);
        }

        private static void Jump(bool first)
        {
            if (!Valid() || _sections[_sec].Items.Count == 0) { AnnounceSection(true); return; }
            _item = first ? 0 : _sections[_sec].Items.Count - 1;
            Remember();
            AnnounceFocus(false);
        }

        private static bool Adjust(int dir)
        {
            var it = FocusedItem;
            if (it?.Adjust == null) return false;
            bool ok;
            try { ok = it.Adjust(dir); }
            catch (Exception ex) { Log.Warn("Adjust failed: " + ex.Message); return true; }
            if (!ok) return false;
            Later.Run(0.05f, () =>
            {
                var f = FocusedItem;
                if (f != it) return;
                string l = f.SafeLabel();
                _lastLabel = l;
                if (!f.AdjustSpeaks) SpeechOut.Focus(l);
                FillDetails(f, l);
            });
            return true;
        }

        private static void Activate()
        {
            var it = FocusedItem;
            if (_held) { _held = false; _pendingFocusAnnounce = false; }
            if (it == null) { AnnounceSection(true); return; }
            // Alt+Enter is Unity's fullscreen toggle, so the third quick move (the game's Alt+click) is Ctrl+Shift+Enter.
            int mod = Keys.Ctrl && Keys.Shift ? 2 : Keys.Ctrl ? 0 : Keys.Shift ? 1 : -1;
            if (mod >= 0)
            {
                if (it.Modified == null) { SpeechOut.Focus(Loc.T("nav_no_quick")); return; }
                try { if (!it.Modified(mod)) return; }
                catch (Exception ex) { Log.Warn("Quick action failed: " + ex); SpeechOut.Focus(Loc.T("nav_failed")); }
                RefreshSoon();
                return;
            }
            if (it.Activate == null)
            {
                SpeechOut.Focus(it.IsText ? it.SafeLabel() : Loc.T("nav_not_actionable"));
                return;
            }
            _lastLabel = it.SafeLabel();
            _watchLabelKey = it.ActivateSpeaks ? null : it.Key;
            _watchUntil = Time.unscaledTime + 1.5f;
            Log.Debug("Activate " + it.Key);
            try { it.Activate(); }
            catch (Exception ex) { Log.Warn("Activate failed for " + it.Key + ": " + ex); SpeechOut.Focus(Loc.T("nav_failed")); }
            RefreshSoon();
        }

        private static void Back()
        {
            var sec = FocusedSection;
            try
            {
                if (sec?.Back != null) { sec.Back(); RefreshSoon(); return; }
                if (_screen.Back()) { RefreshSoon(); return; }
            }
            catch (Exception ex) { Log.Warn("Back failed: " + ex.Message); }
            SpeechOut.Focus(Loc.T("nav_no_back"));
        }

        /// <summary>Move focus to a section by key (a screen asks for it after opening something).</summary>
        public static void FocusSection(string key, bool announce = true)
        {
            int i = _sections.FindIndex(x => x.Key == key);
            // The screen's own announcement is still to come (just entered, or entered again at a new place): it says
            // where focus is, so moving focus now stays quiet.
            if (_pendingAnnounce) announce = false;
            if (i < 0) { _secKey = key; _itemKey = null; _pendingFocusAnnounce = announce; _pendingFocusUntil = Time.unscaledTime + 1.5f; return; }
            _sec = i; _item = 0;
            Remember();
            if (announce && !Held()) AnnounceSection(true);
        }

        /// <summary>Move focus to an item by key, in a section by key; if they do not exist yet, the next rebuild lands there.</summary>
        public static void FocusItem(string sectionKey, string itemKey, bool announce = true)
        {
            int i = _sections.FindIndex(x => x.Key == sectionKey);
            int j = i >= 0 ? _sections[i].Items.FindIndex(x => x.Key == itemKey) : -1;
            if (_pendingAnnounce) announce = false;
            if (j < 0) { _secKey = sectionKey; _itemKey = itemKey; _pendingFocusAnnounce = announce; _pendingFocusUntil = Time.unscaledTime + 1.5f; RefreshSoon(0.05f); return; }
            _sec = i; _item = j;
            Remember();
            if (announce && !Held()) AnnounceSection(true);
        }

        private static bool _pendingFocusAnnounce;
        private static float _pendingFocusUntil;

        // ---------------------------------------------------------------- text fields

        private static TMP_InputField _editing;
        private static bool _capturing;

        private static bool TextFieldFocused()
        {
            var es = EventSystem.current;
            var go = es != null ? es.currentSelectedGameObject : null;
            var f = go != null ? go.GetComponent<TMP_InputField>() : null;
            bool on = f != null && f.isFocused;
            if (on) { _editing = f; _typingFrame = Time.frameCount; }
            // A key binding waiting for its new key takes every key, like a text field.
            bool capture = false;
            try { capture = KeyBindHelper.IsCapturing; } catch { }
            if (_capturing && !capture) Later.Run(0.1f, () => SpeechOut.Focus(FocusedItem?.SafeLabel() ?? ""));
            _capturing = capture;
            // The storage coordinator waiting for a preset's hotkey reads every key itself (it announces the result).
            bool coord = Game.LatePickers.CoordinatorCapturing;
            InputGate.PassThrough = on || capture || coord;
            InputGate.Typing = on && !capture && !coord;
            // Anything left selected (the field typed in, a control clicked with the mouse) would take the arrows and Enter
            // too, through Unity's own navigation: unseen focus walking the game's buttons and pressing them. Nothing stays
            // selected. A field gets a few frames, since it takes the keyboard a frame after it is selected.
            if (on || go == null) _selectedFrames = 0;
            else if (f == null || ++_selectedFrames > 10) { es.SetSelectedGameObject(null); _selectedFrames = 0; }
            return on || capture || coord;
        }

        private static void HandleTextField()
        {
            try { if (KeyBindHelper.IsCapturing || Game.LatePickers.CoordinatorCapturing) return; } catch { }
            // Typing belongs to the field; Enter or Escape ends editing (the field handles both itself).
            if (EndKey()) EndTyping();
        }

        private static int _selectedFrames;
        private static int _typingFrame = -10;
        private static bool EndKey() => Keys.Down(KeyCode.Return) || Keys.Down(KeyCode.KeypadEnter) || Keys.Down(KeyCode.Escape);

        /// <summary>The field let go on this very press: the EventSystem runs before the mod, so by now nothing is focused and
        /// the Enter that ended typing would start it again.</summary>
        private static bool TypingJustEnded() => Time.frameCount - _typingFrame == 1 && EndKey();

        private static void EndTyping()
        {
            _typingFrame = -10;
            if (Keys.Down(KeyCode.Escape)) InputGate.Claim(KeyCode.Escape); // it left the field, not the page
            Later.Run(0.1f, () =>
            {
                string l = Loc.T("nav_edit_done", _editing != null && _editing.text.Length > 0 ? _editing.text : Loc.T("state_blank"));
                string more = null;
                try { more = _screen?.TypingResult(_editing); } catch { }
                SpeechOut.Focus(string.IsNullOrEmpty(more) ? l : l + ". " + more);
                _lastLabel = FocusedItem?.SafeLabel();
                RefreshSoon();
            });
        }
    }
}
