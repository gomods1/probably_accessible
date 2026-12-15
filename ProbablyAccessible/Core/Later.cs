using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProbablyAccessible.Core
{
    /// <summary>
    /// Runs an action a little later on the main thread (unscaled time). Hooks capture what they need and
    /// schedule the reading here, because many widgets fill or fade in their texts after the method returns.
    /// A keyed action replaces an earlier pending one with the same key.
    /// </summary>
    internal static class Later
    {
        private struct Job { public float At; public string Key; public Action Run; }
        private static readonly List<Job> Jobs = new List<Job>();

        public static void Run(float seconds, Action a, string key = null)
        {
            if (key != null) Jobs.RemoveAll(j => j.Key == key);
            Jobs.Add(new Job { At = Time.unscaledTime + seconds, Key = key, Run = a });
        }

        public static void Tick()
        {
            if (Jobs.Count == 0) return;
            float now = Time.unscaledTime;
            for (int i = 0; i < Jobs.Count; i++)
            {
                if (Jobs[i].At > now) continue;
                var j = Jobs[i];
                Jobs.RemoveAt(i--);
                try { j.Run(); }
                catch (Exception ex) { Log.Warn("Deferred action failed: " + ex.Message); }
            }
        }
    }
}
