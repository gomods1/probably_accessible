using System;
using System.Collections.Generic;
using ProbablyAccessible.Core;
using UnityEngine;

namespace ProbablyAccessible.Speech
{
    /// <summary>
    /// The only entry point for speech. Main thread only (Prism backends are not thread safe); a call from
    /// another thread is queued and spoken on the next frame.
    ///
    /// Focus    focus echoes while navigating (may interrupt the previous focus echo if the player enabled it).
    /// Say      on-demand reads (buffers, HUD keys). Queued.
    /// Event    unsolicited announcements (notifications, clients, screen changes); also recorded in the Events buffer.
    /// Story    dialogue lines; recorded in the Story buffer.
    /// </summary>
    internal static class SpeechOut
    {
        private static PrismSpeech _prism;
        private static int _mainThread;
        private static readonly Queue<KeyValuePair<string, bool>> _offThread = new Queue<KeyValuePair<string, bool>>();

        /// <summary>Recently spoken events, so one game message reported by two hooks is said once.</summary>
        private static readonly Dictionary<string, float> _recentEvents = new Dictionary<string, float>();

        public static string Last { get; private set; } = "";
        public static bool Ready => _prism != null && _prism.Ready;
        public static string BackendName => _prism?.BackendName ?? "";

        public static void Init(string pluginDir)
        {
            _mainThread = System.Threading.Thread.CurrentThread.ManagedThreadId;
            _prism = new PrismSpeech();
            _prism.Initialize(pluginDir, Settings.SpeechBackend);
        }

        public static void Shutdown()
        {
            _prism?.Shutdown();
            _prism = null;
        }

        /// <summary>Focus echo while navigating.</summary>
        public static void Focus(string text)
        {
            text = TextClean.Clean(text);
            if (string.IsNullOrEmpty(text)) return;
            Log.Speech("focus", text);
            Output(text, Settings.InterruptOnFocus);
        }

        /// <summary>On-demand read.</summary>
        public static void Say(string text)
        {
            text = TextClean.Clean(text);
            if (string.IsNullOrEmpty(text)) return;
            Log.Speech("say", text);
            Output(text, false);
        }

        /// <summary>Unsolicited announcement, recorded in the Events buffer. Duplicates within 1.5 s are dropped.</summary>
        public static void Event(string text, bool speak = true)
        {
            text = TextClean.Clean(text);
            if (string.IsNullOrEmpty(text)) return;
            float now = Time.unscaledTime;
            if (_recentEvents.TryGetValue(text, out float at) && now - at < 1.5f) return;
            _recentEvents[text] = now;
            if (_recentEvents.Count > 64)
            {
                var stale = new List<string>();
                foreach (var kv in _recentEvents) if (now - kv.Value > 5f) stale.Add(kv.Key);
                foreach (var k in stale) _recentEvents.Remove(k);
            }
            Buffers.AddEvent(text);
            Log.Event(text);
            Log.Speech(speak ? "event" : "event(silent)", text);
            if (speak) Output(text, false);
        }

        /// <summary>Dialogue: Story buffer, and spoken when <paramref name="speak"/>.</summary>
        public static void Story(string text, bool speak = true)
        {
            text = TextClean.Clean(text);
            if (string.IsNullOrEmpty(text)) return;
            Buffers.AddStory(text);
            Log.Event("[story] " + text);
            Log.Speech(speak ? "story" : "story(silent)", text);
            if (speak) Output(text, false);
        }

        public static void Stop()
        {
            try { _prism?.Stop(); } catch { }
        }

        /// <summary>Called every frame from the controller.</summary>
        public static void Tick()
        {
            _prism?.Poll();
            lock (_offThread)
                while (_offThread.Count > 0)
                {
                    var p = _offThread.Dequeue();
                    Output(p.Key, p.Value);
                }
        }

        public static void Repeat()
        {
            if (!string.IsNullOrEmpty(Last)) Output(Last, false);
        }

        private static void Output(string text, bool interrupt)
        {
            if (_prism == null) return;
            if (System.Threading.Thread.CurrentThread.ManagedThreadId != _mainThread)
            {
                lock (_offThread) _offThread.Enqueue(new KeyValuePair<string, bool>(text, interrupt));
                return;
            }
            Last = text;
            try { _prism.Speak(text, interrupt, braille: true); }
            catch (Exception ex) { Log.Warn("Speak failed: " + ex.Message); }
        }
    }
}
