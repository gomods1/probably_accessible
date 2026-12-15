using System;
using System.Collections.Generic;
using ProbablyAccessible.Core;
using UnityEngine;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// Questions about the game's three window systems: CustomUI windows (CustomUIManager), pixel windows
    /// (WindowsHandler / PixelWindow) and scene panels (StoreUI under the paper canvas). Read-only.
    /// </summary>
    internal static class Windows
    {
        public static IEnumerable<CustomUIWindow> CustomVisible()
        {
            var m = CustomUIManager.Instance;
            if (m == null || m.windowOrder == null) yield break;
            for (int i = m.windowOrder.Count - 1; i >= 0; i--)
            {
                var w = m.windowOrder[i];
                if (w == null || !w.IsAlive || !w.IsVisible) continue;
                yield return w;
            }
        }

        /// <summary>Visual stacking key of a CustomUI window: its canvas sorting order, then its sibling index.</summary>
        public static long StackKey(GameObject root)
        {
            if (root == null) return long.MinValue;
            var canvas = root.GetComponentInParent<Canvas>();
            int order = canvas != null ? canvas.rootCanvas.sortingOrder : 0;
            return ((long)order << 20) + root.transform.GetSiblingIndex();
        }

        /// <summary>The topmost visible CustomUI window whose layer passes the filter.</summary>
        public static CustomUIWindow TopCustom(Func<CustomUIWindow, bool> filter)
        {
            CustomUIWindow best = null;
            long bestKey = long.MinValue;
            foreach (var w in CustomVisible())
            {
                if (filter != null && !filter(w)) continue;
                long k = StackKey(w.root);
                if (best == null || k > bestKey) { best = w; bestKey = k; }
            }
            return best;
        }

        /// <summary>Windows that take the whole screen. The panel of a night location added by a game mod sits on the "meta"
        /// layer too, but the ground and the pockets stay usable beside it: it is read like any other panel of the place.</summary>
        public static bool IsModalLayer(CustomUIWindow w)
            => (w.layerId == "menu" || w.layerId == "meta" || w.layerId == "overlay") && w.id != MapUIManager.PANEL_WINDOW_ID;

        public static string Title(CustomUIWindow w)
        {
            try
            {
                if (w.frame != null && w.frame.titleText != null && !string.IsNullOrEmpty(w.frame.titleText.text))
                    return TextClean.Clean(w.frame.titleText.text);
            }
            catch { }
            return Nav.UiWalk.CleanName(w.id);
        }

        public static bool Active(GameObject go) => go != null && go.activeInHierarchy;
    }
}
