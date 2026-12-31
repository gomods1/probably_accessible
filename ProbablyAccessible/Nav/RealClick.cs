using System;
using System.Runtime.InteropServices;
using ProbablyAccessible.Core;
using ProbablyAccessible.Speech;
using UnityEngine;

namespace ProbablyAccessible.Nav
{
    /// <summary>
    /// The buttons where the game (since 1.0.2) wants the player's own left click: activating a game mod that asks for
    /// capabilities, turning developer mode on (ModLoader.ConfirmPlayerClick). It is the game's guard against mods that
    /// answer in the player's place, so it is never worked around: the pointer is put on the button, and the player clicks.
    /// </summary>
    internal static class RealClick
    {
        [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X, Y; }
        [DllImport("user32")] private static extern IntPtr GetActiveWindow();
        [DllImport("user32")] private static extern bool ClientToScreen(IntPtr h, ref POINT p);
        [DllImport("user32")] private static extern bool SetCursorPos(int x, int y);

        public static void Ask(RectTransform button)
        {
            if (button == null) return;
            var canvas = button.GetComponentInParent<Canvas>()?.rootCanvas;
            var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector2 at = RectTransformUtility.WorldToScreenPoint(cam, button.TransformPoint(button.rect.center));
            var p = new POINT { X = Mathf.RoundToInt(at.x), Y = Mathf.RoundToInt(Screen.height - at.y) };
            var h = GetActiveWindow();
            if (h == IntPtr.Zero || !ClientToScreen(h, ref p) || !SetCursorPos(p.X, p.Y)) { Log.Warn("RealClick: pointer not moved"); return; }
            SpeechOut.Focus(Loc.T("real_click"));
            // The click comes from outside the mod: say what it changed on the button (developer mode on or off).
            string before = UiWalk.ButtonLabel(button.gameObject);
            float until = Time.unscaledTime + 30f;
            void Watch()
            {
                if (button == null || !button.gameObject.activeInHierarchy || Time.unscaledTime > until) return;
                string now = UiWalk.ButtonLabel(button.gameObject);
                if (now != before) SpeechOut.Event(now);
                else Later.Run(0.3f, Watch, "realclick");
            }
            Later.Run(0.3f, Watch, "realclick");
        }
    }
}
