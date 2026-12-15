using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ProbablyAccessible.Core
{
    /// <summary>
    /// Hides keys the mod claims from the game. The game reads the keyboard only through UnityEngine.Input
    /// (KeyBindHelper, InputActionManager and a few direct reads), so prefixes on Input.GetKeyDown / GetKey /
    /// GetKeyUp and Input.anyKeyDown are the whole input path. The mod's own reads set <see cref="ModReading"/>
    /// and pass through.
    ///
    /// Claims are per key and last until released: a key the mod used this frame stays hidden from the game
    /// until it is let go, so the game never sees half a press.
    /// </summary>
    internal static class InputGate
    {
        [ThreadStatic] public static bool ModReading;

        /// <summary>Keys the mod owns for as long as they are held.</summary>
        private static readonly HashSet<KeyCode> Claimed = new HashSet<KeyCode>();

        /// <summary>Set by the navigation layer: while true, every key in <see cref="NavKeys"/> is hidden from the game.</summary>
        public static bool NavActive;

        /// <summary>A mod modal (context menu, help, mod list) owns the whole keyboard except modifiers.</summary>
        public static bool ModalOpen;

        /// <summary>The mod waits for a key that belongs to the game (rebinding in the game's options, typing).</summary>
        public static bool PassThrough;

        /// <summary>A text field has the keyboard: Escape leaves the field, so the game must not also close the page.</summary>
        public static bool Typing;

        /// <summary>While true, Escape belongs to the mod (an item in hand, a mod menu): the game must not also act on it.</summary>
        public static Func<bool> EscapeOwned;

        /// <summary>Keys a mod mode owns for as long as it is open (typed digits on the phone).</summary>
        public static readonly System.Collections.Generic.List<Func<KeyCode, bool>> AlsoOwned = new System.Collections.Generic.List<Func<KeyCode, bool>>();

        private static readonly HashSet<KeyCode> NavKeys = new HashSet<KeyCode>
        {
            KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow,
            KeyCode.Tab, KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Backspace,
            KeyCode.Home, KeyCode.End, KeyCode.PageUp, KeyCode.PageDown,
        };

        public static void Claim(KeyCode k)
        {
            if (k != KeyCode.None) Claimed.Add(k);
        }

        /// <summary>Per frame: forget claims on keys that are no longer held.</summary>
        public static void Tick()
        {
            if (Claimed.Count == 0) return;
            ModReading = true;
            try
            {
                Claimed.RemoveWhere(k => !Input.GetKey(k) && !Input.GetKeyUp(k));
            }
            finally { ModReading = false; }
        }

        public static bool Hidden(KeyCode k)
        {
            if (ModReading) return false;
            if (Typing && k == KeyCode.Escape) return true;
            if (PassThrough) return false;
            if (Claimed.Contains(k)) return true;
            if (k == KeyCode.Escape && EscapeOwned != null)
            {
                ModReading = true;
                try { if (EscapeOwned()) return true; }
                catch { }
                finally { ModReading = false; }
            }
            if (AlsoOwned.Count > 0)
            {
                ModReading = true;
                try { foreach (var f in AlsoOwned) if (f(k)) return true; }
                catch { }
                finally { ModReading = false; }
            }
            if (ModalOpen)
                return k < KeyCode.Mouse0 && k != KeyCode.LeftShift && k != KeyCode.RightShift && k != KeyCode.LeftControl
                       && k != KeyCode.RightControl && k != KeyCode.LeftAlt && k != KeyCode.RightAlt;
            if (NavActive && NavKeys.Contains(k)) return true;
            return false;
        }

        public static bool AnyHidden()
        {
            if (ModReading || PassThrough) return false;
            if (ModalOpen) return true;
            return Claimed.Count > 0;
        }

        public static void Install(Harmony h)
        {
            TryPatch(h, typeof(Input), "GetKeyDown", new[] { typeof(KeyCode) }, nameof(KeyPrefix));
            TryPatch(h, typeof(Input), "GetKey", new[] { typeof(KeyCode) }, nameof(KeyPrefix));
            TryPatch(h, typeof(Input), "GetKeyUp", new[] { typeof(KeyCode) }, nameof(KeyUpPrefix));
            try
            {
                var any = AccessTools.PropertyGetter(typeof(Input), "anyKeyDown");
                h.Patch(any, prefix: new HarmonyMethod(typeof(InputGate), nameof(AnyKeyDownPrefix)));
                Log.Info("Patched Input.anyKeyDown");
            }
            catch (Exception ex) { Log.Error("Input.anyKeyDown patch failed: " + ex.Message); }
        }

        private static void TryPatch(Harmony h, Type t, string name, Type[] args, string prefix)
        {
            try
            {
                var m = AccessTools.Method(t, name, args);
                h.Patch(m, prefix: new HarmonyMethod(typeof(InputGate), prefix));
                Log.Info("Patched Input." + name);
            }
            catch (Exception ex) { Log.Error("Input." + name + " patch failed: " + ex.Message); }
        }

        private static bool KeyPrefix(KeyCode key, ref bool __result)
        {
            if (!Hidden(key)) return true;
            __result = false;
            return false;
        }

        /// <summary>Key-up is let through for claimed keys only when the game never saw the press (it did not), so hide it too.</summary>
        private static bool KeyUpPrefix(KeyCode key, ref bool __result)
        {
            if (!Hidden(key)) return true;
            __result = false;
            return false;
        }

        /// <summary>
        /// anyKeyDown drives "press any key" checks (tooltips closing, machine preset hotkeys). When the only keys
        /// down this frame are ones the mod hides, report no key.
        /// </summary>
        private static bool AnyKeyDownPrefix(ref bool __result)
        {
            if (ModReading || PassThrough) return true;
            if (ModalOpen) { __result = false; return false; }
            if (!NavActive && Claimed.Count == 0) return true;
            ModReading = true;
            try
            {
                if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2)) return true;
                foreach (KeyCode k in AllKeyboard)
                {
                    if (!Input.GetKeyDown(k)) continue;
                    if (Claimed.Contains(k) || (NavActive && NavKeys.Contains(k))) continue;
                    return true; // a key the game may see is down: let the original answer
                }
            }
            finally { ModReading = false; }
            __result = false;
            return false;
        }

        private static KeyCode[] _all;
        private static KeyCode[] AllKeyboard
        {
            get
            {
                if (_all != null) return _all;
                var list = new List<KeyCode>();
                foreach (KeyCode k in Enum.GetValues(typeof(KeyCode)))
                    if (k != KeyCode.None && k < KeyCode.Mouse0 && !list.Contains(k)) list.Add(k);
                return _all = list.ToArray();
            }
        }
    }
}
