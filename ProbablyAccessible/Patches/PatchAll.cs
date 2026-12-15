using System;
using System.Reflection;
using HarmonyLib;
using ProbablyAccessible.Core;

namespace ProbablyAccessible.Patches
{
    /// <summary>
    /// Installs every hook by name. Each hook is optional: a missing target logs a warning and the rest of the mod
    /// keeps working (base 9.1). Verified targets are listed in PATCH_TARGETS.md.
    /// </summary>
    internal static class PatchAll
    {
        private static Harmony _h;
        public static int Ok, Failed;

        public static void Install(Harmony h)
        {
            _h = h;
            foreach (var t in typeof(PatchAll).Assembly.GetTypes())
            {
                if (t.Namespace != typeof(PatchAll).Namespace || t == typeof(PatchAll)) continue;
                var m = t.GetMethod("Install", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (m == null) continue;
                try { m.Invoke(null, null); }
                catch (Exception ex) { Log.Error("Hook group " + t.Name + " failed: " + (ex.InnerException ?? ex).Message); }
            }
            Log.Info("Hooks installed: " + Ok + " ok, " + Failed + " failed");
        }

        /// <summary>Patch type.method (by name; optional parameter types) with prefix/postfix methods of <paramref name="host"/>.</summary>
        public static bool Hook(Type type, string method, Type host, string prefix = null, string postfix = null, Type[] args = null)
        {
            if (type == null) { Failed++; Log.Warn("Hook target type missing for " + method); return false; }
            try
            {
                MethodBase m = method == ".ctor" ? (MethodBase)AccessTools.Constructor(type, args)
                    : args != null ? AccessTools.Method(type, method, args) : AccessTools.Method(type, method);
                if (m == null)
                {
                    Failed++;
                    Log.Warn("Hook target not found: " + type.Name + "." + method);
                    return false;
                }
                _h.Patch(m,
                    prefix: prefix != null ? new HarmonyMethod(host, prefix) : null,
                    postfix: postfix != null ? new HarmonyMethod(host, postfix) : null);
                Ok++;
                Log.Debug("Hooked " + type.Name + "." + method);
                return true;
            }
            catch (Exception ex)
            {
                Failed++;
                Log.Error("Hook " + type.Name + "." + method + " failed: " + ex.Message);
                return false;
            }
        }

        /// <summary>Patch one step (MoveNext) of a coroutine, found by the method that starts it.</summary>
        public static bool HookSteps(Type type, string method, Type host, string prefix, string postfix)
        {
            var start = AccessTools.Method(type, method);
            var step = start != null ? AccessTools.EnumeratorMoveNext(start) : null;
            if (step == null) { Failed++; Log.Warn("Hook target not found: " + type.Name + "." + method + " (coroutine)"); return false; }
            return Hook(step.DeclaringType, step.Name, host, prefix, postfix);
        }

        public static bool Hook(string typeName, string method, Type host, string prefix = null, string postfix = null, Type[] args = null)
            => Hook(AccessTools.TypeByName(typeName), method, host, prefix, postfix, args);
    }
}
