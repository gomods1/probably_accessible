using System.Collections.Generic;
using UnityEngine;

namespace ProbablyAccessible.Core
{
    /// <summary>
    /// Keyboard polling for the mod's own keys (Unity legacy Input, the same path the game reads).
    /// Reading sets <see cref="InputGate.ModReading"/> so the suppression patch lets the mod see keys it hides
    /// from the game.
    /// </summary>
    internal static class Keys
    {
        private const float RepeatDelay = 0.4f;
        private const float RepeatRate = 0.07f;
        private static readonly Dictionary<KeyCode, float> NextRepeat = new Dictionary<KeyCode, float>();

        public static bool Held(KeyCode k)
        {
            InputGate.ModReading = true;
            try { return Input.GetKey(k); }
            finally { InputGate.ModReading = false; }
        }

        public static bool Down(KeyCode k)
        {
            if (k == KeyCode.None) return false;
            InputGate.ModReading = true;
            try { return Input.GetKeyDown(k); }
            finally { InputGate.ModReading = false; }
        }

        public static bool Ctrl => Held(KeyCode.LeftControl) || Held(KeyCode.RightControl);
        public static bool Shift => Held(KeyCode.LeftShift) || Held(KeyCode.RightShift);
        public static bool Alt => Held(KeyCode.LeftAlt) || Held(KeyCode.RightAlt);

        /// <summary>A key pressed with no modifier held.</summary>
        public static bool Plain(KeyCode k) => Down(k) && !Ctrl && !Alt && !Shift;

        /// <summary>True on press, then repeating while held.</summary>
        public static bool Repeat(KeyCode k)
        {
            float now = Time.unscaledTime;
            if (Down(k))
            {
                NextRepeat[k] = now + RepeatDelay;
                return true;
            }
            if (Held(k) && NextRepeat.TryGetValue(k, out float next) && now >= next)
            {
                NextRepeat[k] = now + RepeatRate;
                return true;
            }
            return false;
        }

        /// <summary>A typed letter (a..z) pressed this frame with no modifier, or '\0'.</summary>
        public static char Letter()
        {
            if (Ctrl || Alt) return '\0';
            for (KeyCode k = KeyCode.A; k <= KeyCode.Z; k++)
                if (Down(k)) return (char)('a' + (k - KeyCode.A));
            return '\0';
        }
    }
}
