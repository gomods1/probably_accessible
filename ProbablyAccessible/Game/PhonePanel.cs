using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Speech;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// The telephone (PhoneUIManager). The status line and the number dialled, the phone book's contacts (quick dial),
    /// the keypad. Typed digits dial (the game itself only takes the numeric keypad); the game calls the number once
    /// no digit has been pressed for about two seconds. Status changes (calling, no answer, in call) are announced.
    /// </summary>
    internal static class PhonePanel
    {
        private static string _lastStatus;

        public static void Install()
        {
            Panels.Titlers.Add(go => Is(go) ? Loc.T("panel_phone") : null);
            Panels.Readers.Add(Read);
            InputGate.AlsoOwned.Add(k => k >= KeyCode.Alpha0 && k <= KeyCode.Alpha9 && Focused());
        }

        private static PhoneUIManager M => PhoneUIManager.Instance;

        public static bool Open => M != null && M.phonePanel != null && M.phonePanel.activeInHierarchy;

        private static bool Is(GameObject go) => M != null && go == M.phonePanel;

        /// <summary>Focus is in the phone's section.</summary>
        public static bool Focused()
        {
            if (!Open) return false;
            var s = Navigator.FocusedSection;
            return s != null && s.Key == "panel:" + M.phonePanel.name + M.phonePanel.GetInstanceID();
        }

        private static string Status()
        {
            string st = UiWalk.Read(M.statusDisplay);
            string num = M.currentNumber != 0 ? M.currentNumber.ToString() : null;
            return num != null ? Loc.T("phone_status_num", st, string.Join(" ", num.ToCharArray())) : Loc.T("phone_status", st);
        }

        private static bool Read(GameObject go, NavSection sec)
        {
            if (!Is(go)) return false;
            string kp = sec.Key + "/";
            sec.Intro = () => Loc.T("phone_intro");
            sec.Add(new NavItem { Key = kp + "status", Label = Status, IsText = true });

            var book = M.phoneBookUIManager;
            if (book != null && book.gameObject.activeInHierarchy && book.layoutGroup != null)
                foreach (var c in book.layoutGroup.GetComponentsInChildren<ContactElement>(false))
                {
                    var ce = c;
                    sec.Add(new NavItem
                    {
                        Key = kp + "contact:" + ce.number,
                        Label = () => Loc.T("phone_contact", UiWalk.Read(ce.titleTMP), UiWalk.Read(ce.statusTMP)),
                        Details = () => new List<string> { Loc.T("phone_number", string.Join(" ", ce.number.ToString().ToCharArray())) },
                        Activate = () => ce.OnQuickDial(),
                    });
                }

            // The keypad in dialling order, then hanging up.
            var buttons = go.GetComponentsInChildren<PhoneButton>(false);
            var keys = new List<PhoneButton>(buttons);
            keys.RemoveAll(b => b.number < 0 || b.name == "ButtonEndCall");
            foreach (var b in keys)
            {
                var pb = b;
                var btn = pb.GetComponent<Button>();
                if (btn != null) sec.Add(UiWalk.ButtonItem(btn, kp + "key" + pb.GetInstanceID()));
            }
            foreach (var b in buttons)
                if (b.name == "ButtonEndCall")
                {
                    var btn = b.GetComponent<Button>();
                    if (btn != null) sec.Add(UiWalk.ButtonItem(btn, kp, () => Loc.T("phone_end")));
                }
            var close = go.transform.Find("CloseButton")?.GetComponent<Button>();
            if (close != null) sec.Add(UiWalk.ButtonItem(close, kp, () => Loc.T("ui_close")));
            return true;
        }

        /// <summary>Digits typed while the phone has focus.</summary>
        public static bool HandleKeys()
        {
            if (!Focused()) return false;
            for (int n = 0; n <= 9; n++)
                if (Keys.Plain(KeyCode.Alpha0 + n))
                {
                    M.PressKeypad(n);
                    SpeechOut.Focus(n.ToString());
                    return true;
                }
            return false;
        }

        /// <summary>Per frame: announce status changes after the phone opened.</summary>
        public static void Tick()
        {
            if (!Open) { _lastStatus = null; return; }
            string st = UiWalk.Read(M.statusDisplay);
            if (_lastStatus == null) { _lastStatus = st; return; }
            if (st == _lastStatus) return;
            _lastStatus = st;
            // "Dialing" follows every digit: the digits themselves are spoken.
            if (st == TextClean.Clean(LocHelper.GetLocalizedUI("ui_phone_dialing"))) return;
            SpeechOut.Event(Loc.T("phone_event", st));
        }
    }
}
