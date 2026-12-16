using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Speech;
using UnityEngine;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// The tutorial's hint boxes (TutorialUIManager: GameObjects switched on as the tutorial advances) and the
    /// control hints overlay (StoreUIManager.controlHintOverlay, O key). A hint is spoken when it appears and stays
    /// readable in a Hints section while it is shown.
    /// </summary>
    internal static class Hints
    {
        private static readonly HashSet<int> Spoken = new HashSet<int>();

        public static void Install()
        {
            Panels.Excluded.Add(() => TutorialUIManager.Instance != null ? TutorialUIManager.Instance.gameObject : null);
            Panels.Titlers.Add(go => IsOverlay(go) ? Loc.T("panel_control_hints") : null);
            Panels.Readers.Add(ReadOverlay);
        }

        private static bool IsOverlay(GameObject go) => StoreUIManager.Instance != null && go == StoreUIManager.Instance.controlHintOverlay;

        /// <summary>The overlay labels the store's objects for the eye; the mod lists those objects already. Keep its note and its button.</summary>
        private static bool ReadOverlay(GameObject go, NavSection sec)
        {
            if (!IsOverlay(go)) return false;
            sec.Intro = () => Loc.T("overlay_intro");
            foreach (var b in go.GetComponentsInChildren<UnityEngine.UI.Button>())
                if (b != null && b.isActiveAndEnabled) sec.Add(UiWalk.ButtonItem(b, sec.Key + "/"));
            foreach (var t in go.GetComponentsInChildren<TMPro.TextMeshProUGUI>())
                if (t != null && t.transform.parent == go.transform && UiWalk.TextVisible(t)) sec.Add(UiWalk.TextItem(t, sec.Key + "/"));
            return true;
        }

        /// <summary>Active hint boxes, in the tutorial's own order.</summary>
        public static List<GameObject> Active()
        {
            var list = new List<GameObject>();
            var t = TutorialUIManager.Instance;
            if (t == null) return list;
            void Add(GameObject go)
            {
                if (go != null && !list.Contains(go) && go.activeInHierarchy && UiWalk.Visible(go)) list.Add(go);
            }
            foreach (Transform child in t.transform) Add(child.gameObject);
            // These three are moved out of the tutorial's object, onto the tablet they talk about (AttachHintToTablet).
            Add(t.tutorialBargain);
            Add(t.tutorialBargain2);
            Add(t.tutorialNightlyService);
            return list;
        }

        /// <summary>What a hint says. The game's hints teach the mouse or name a thing to find on the screen: the mod says the
        /// keys instead (Lang tut_*). A hint without such words is read as it is.</summary>
        public static string Text(GameObject hint)
        {
            var parts = new List<string>();
            foreach (var tmp in hint.GetComponentsInChildren<TMPro.TMP_Text>())
            {
                if (!UiWalk.TextVisible(tmp)) continue;
                var button = tmp.GetComponentInParent<UnityEngine.UI.Button>();
                if (button != null && button.gameObject != hint && button.transform.IsChildOf(hint.transform)) continue; // an entry of its own
                string s = MouseWording.Tutorial(TextClean.Clean(tmp.text)) ?? UiWalk.Read(tmp);
                if (!string.IsNullOrEmpty(s) && !parts.Contains(s)) parts.Add(s);
            }
            return string.Join(". ", parts.ToArray());
        }

        /// <summary>Speak hints that just appeared; forget hints that went away so they are spoken again if reshown.</summary>
        public static void Tick()
        {
            var active = Active();
            var ids = new HashSet<int>();
            foreach (var h in active)
            {
                int id = h.GetInstanceID();
                ids.Add(id);
                if (Spoken.Contains(id)) continue;
                string s = Text(h);
                if (string.IsNullOrEmpty(s)) continue; // texts may fill a frame later
                Spoken.Add(id);
                SpeechOut.Event(Loc.T("hint_spoken", s), Settings.ReadHints);
            }
            Spoken.RemoveWhere(id => !ids.Contains(id));
        }

        public static void Section(List<NavSection> sections)
        {
            var active = Active();
            if (active.Count == 0) return;
            var sec = new NavSection("hints", () => Loc.T("sec_hints"));
            foreach (var h in active)
            {
                var hint = h;
                string kp = "hint:" + hint.GetInstanceID();
                var whole = hint.GetComponent<UnityEngine.UI.Button>();
                sec.Add(new NavItem { Key = kp, Label = () => Text(hint), IsText = true, Activate = whole != null ? () => UiWalk.Click(whole) : (System.Action)null });
                foreach (var b in hint.GetComponentsInChildren<UnityEngine.UI.Button>())
                    if (b != null && b.isActiveAndEnabled && b.gameObject != hint) sec.Add(UiWalk.ButtonItem(b, kp + "/"));
            }
            sections.Add(sec);
        }
    }
}
