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
            foreach (Transform child in t.transform)
                if (child.gameObject.activeInHierarchy && UiWalk.Visible(child.gameObject)) list.Add(child.gameObject);
            return list;
        }

        public static string Text(GameObject hint)
        {
            var parts = new List<string>();
            foreach (var tmp in hint.GetComponentsInChildren<TMPro.TMP_Text>())
            {
                if (!UiWalk.TextVisible(tmp)) continue;
                string s = UiWalk.Read(tmp);
                if (!string.IsNullOrEmpty(s) && !parts.Contains(s)) parts.Add(s);
            }
            if (parts.Count == 0) return "";
            // The hints teach mouse controls; say how to do the same with the mod's keys.
            string field = FieldOf(hint);
            if (field != null && Loc.Has("tut_" + field)) parts.Add(Loc.T("tut_" + field));
            return string.Join(". ", parts.ToArray());
        }

        private static Dictionary<int, string> _fields;

        /// <summary>The TutorialUIManager field that holds this hint (tutorialQuickTransfer...), for the mod's key note.</summary>
        private static string FieldOf(GameObject hint)
        {
            var t = TutorialUIManager.Instance;
            if (t == null) return null;
            if (_fields == null)
            {
                _fields = new Dictionary<int, string>();
                foreach (var f in typeof(TutorialUIManager).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                {
                    if (f.FieldType != typeof(GameObject)) continue;
                    if (f.GetValue(t) is GameObject go && go != null) _fields[go.GetInstanceID()] = f.Name;
                }
            }
            return _fields.TryGetValue(hint.GetInstanceID(), out var n) ? n : null;
        }

        public static void Reset() => _fields = null;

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
                bool hasControl = false;
                foreach (var b in hint.GetComponentsInChildren<UnityEngine.UI.Button>())
                    if (b != null && b.isActiveAndEnabled) { hasControl = true; break; }
                if (hasControl) UiWalk.Collect(hint, sec, true, null, "hint" + hint.GetInstanceID() + "/");
                else sec.Add(new NavItem { Key = "hint:" + hint.GetInstanceID(), Label = () => Text(hint), IsText = true });
            }
            sections.Add(sec);
        }
    }
}
