using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;

namespace ProbablyAccessible.Core
{
    /// <summary>
    /// Mod logging. Everything goes to the BepInEx log; every spoken line goes to
    /// ProbablyAccessible-speech.log next to the plugin (overwritten each launch), so a report of "it said this wrong"
    /// can be matched against exactly what was said, in order. Events also go to ProbablyAccessible-events.log.
    /// </summary>
    internal static class Log
    {
        private static ManualLogSource _src;
        private static StreamWriter _speech;
        private static StreamWriter _events;
        private static readonly object Lock = new object();
        public static string PluginDir { get; private set; }

        public static void Init(ManualLogSource src, string pluginDir)
        {
            _src = src;
            PluginDir = pluginDir;
            try
            {
                _speech = new StreamWriter(Path.Combine(pluginDir, "ProbablyAccessible-speech.log"), false) { AutoFlush = true };
                _events = new StreamWriter(Path.Combine(pluginDir, "ProbablyAccessible-events.log"), false) { AutoFlush = true };
            }
            catch (Exception ex)
            {
                Warn("Could not open the speech log: " + ex.Message);
            }
        }

        public static void Info(string msg) => _src?.LogInfo(msg);
        public static void Warn(string msg) => _src?.LogWarning(msg);
        public static void Error(string msg) => _src?.LogError(msg);
        public static void Debug(string msg)
        {
            if (Settings.DebugLog) _src?.LogInfo("[dbg] " + msg);
        }

        /// <summary>One line per spoken item, with the wall time.</summary>
        public static void Speech(string kind, string text)
        {
            if (_speech == null) return;
            lock (Lock)
            {
                try { _speech.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + " " + kind + ": " + text); }
                catch { }
            }
        }

        public static void Event(string text)
        {
            if (_events == null) return;
            lock (Lock)
            {
                try { _events.WriteLine(DateTime.Now.ToString("HH:mm:ss") + " " + text); }
                catch { }
            }
        }

        public static void Close()
        {
            try { _speech?.Close(); } catch { }
            try { _events?.Close(); } catch { }
            _speech = null;
            _events = null;
        }
    }

    /// <summary>Logs a repeating failure a few times, then only every 100th time.</summary>
    internal static class RateLimited
    {
        private static readonly Dictionary<string, int> Counts = new Dictionary<string, int>();

        public static void Warn(string key, string msg)
        {
            Counts.TryGetValue(key, out int n);
            Counts[key] = ++n;
            if (n <= 3 || n % 100 == 0) Log.Warn(msg + (n > 3 ? " (x" + n + ")" : ""));
        }
    }
}
