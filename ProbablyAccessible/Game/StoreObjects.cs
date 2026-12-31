using System.Linq;
using System;
using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Speech;
using UnityEngine;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// The clickable things in the store scene (Interactable + IClickable world objects): bell, shutter, tablet, PC,
    /// phone, calendar, door, sleeping bag and so on. Labels come from the object's own state-aware tooltip
    /// (TooltipInterface), after a fixed name so the player knows which object it is. Enter calls the object's own
    /// OnClick, with the same gates the mouse path has (paused, unavailable).
    /// </summary>
    internal static class StoreObjects
    {
        /// <summary>Order of meaning: day control and client handling first, then the tools, then the rest.</summary>
        private static readonly (Type type, string key)[] Known =
        {
            (typeof(StoreShutterButton), "obj_shutter"),
            (typeof(StoreBell), "obj_bell"),
            (typeof(StoreTablet), "obj_tablet"),
            (typeof(StoreDismissButton), "obj_dismiss"),
            (typeof(StoreSecButton), "obj_security"),
            (typeof(StoreTransferButton), "obj_transfer"),
            (typeof(StoreMagnifyingGlass), "obj_magnifier"),
            (typeof(Shotgun), "obj_shotgun"),
            (typeof(StoreScale), "obj_scale"),
            (typeof(StoreNotebook), "obj_notebook"),
            (typeof(StorePC), "obj_pc"),
            (typeof(StorePhoneObject), "obj_phone"),
            (typeof(StoreRecorder), "obj_recorder"),
            (typeof(StoreCalendar), "obj_calendar"),
            (typeof(StoreCreditDisplay), "obj_credit"),
            (typeof(StoreClienteleDisplay), "obj_clientele"),
            (typeof(FeedbackBox), "obj_reputation"),
            (typeof(NewsPaper), "obj_newspaper"),
            (typeof(StorePoster), "obj_poster"),
            (typeof(StoreVendingMachine), "obj_vending"),
            (typeof(StoreVendingFountain), "obj_fountain"),
            (typeof(StoreLamp), "obj_lamp"),
            (typeof(StoreDoor), "obj_door"),
            (typeof(StoreBedroll), "obj_bedroll"),
        };

        public sealed class Obj
        {
            public Interactable I;
            public Component Click;
            public string Key;
        }

        private static List<Obj> _cache = new List<Obj>();
        private static float _cacheAt = -10f;

        /// <summary>Active store objects, in the order above, then any unknown clickable.</summary>
        public static List<Obj> All()
        {
            if (Time.unscaledTime - _cacheAt < 1f && _cache.TrueForAll(o => o.I != null)) return Filter(_cache);
            _cacheAt = Time.unscaledTime;
            var found = new List<Obj>();
            foreach (var i in UnityEngine.Object.FindObjectsOfType<Interactable>())
            {
                if (i == null) continue;
                var click = i.GetComponent(typeof(IClickable));
                if (click == null) continue;
                if (click is StoreClientMono || click is StoreDebugBell) continue;
                string key = null;
                foreach (var k in Known) if (k.type.IsInstanceOfType(click)) { key = k.key; break; }
                found.Add(new Obj { I = i, Click = click, Key = key });
            }
            found.Sort((a, b) => Rank(a).CompareTo(Rank(b)));
            _cache = found;
            return Filter(found);
        }

        private static List<Obj> Filter(List<Obj> all)
        {
            var list = new List<Obj>();
            foreach (var o in all)
            {
                if (o.I == null || !o.I.gameObject.activeInHierarchy) continue;
                var sr = o.I.GetComponent<SpriteRenderer>();
                if (sr != null && !sr.enabled && o.I.GetComponent<Collider2D>() is Collider2D c && !c.enabled) continue;
                var col = o.I.GetComponent<Collider2D>();
                if (col != null && !col.enabled) continue;
                list.Add(o);
            }
            return list;
        }

        private static int Rank(Obj o)
        {
            for (int i = 0; i < Known.Length; i++) if (Known[i].key == o.Key) return i;
            return Known.Length;
        }

        public static string Tooltip(Obj o)
        {
            try
            {
                if (o.I.GetComponent<TooltipInterface>() is TooltipInterface ti && ti.IsTooltipEnabled())
                {
                    string s = ti.GetTooltip();
                    if (!string.IsNullOrEmpty(s)) return TextClean.Clean(s);
                }
                var tc = o.I.GetComponent<TooltipContainer>();
                if (tc != null && !string.IsNullOrEmpty(tc.content)) return TextClean.Clean(tc.content);
            }
            catch (Exception ex) { RateLimited.Warn("objtip", "Object tooltip failed: " + ex.Message); }
            return "";
        }

        public static string Label(Obj o)
        {
            string name = o.Key != null ? Loc.T(o.Key) : UiWalk.CleanName(o.I.name);
            string tip = Tooltip(o);
            string extra = Extra(o);
            string l = name;
            if (!string.IsNullOrEmpty(extra)) l += ", " + extra;
            if (!string.IsNullOrEmpty(tip) && !tip.Equals(name, StringComparison.OrdinalIgnoreCase)) l += ": " + tip;
            if (!o.I.isAvailable) l += ", " + Loc.T("state_unavailable");
            return l;
        }

        /// <summary>State a sighted player reads off the object itself (the calendar's day, the credit display).</summary>
        private static string Extra(Obj o)
        {
            try
            {
                switch (o.Click)
                {
                    case StoreCalendar cal when cal.dayTMP != null: return TextClean.Clean(cal.dayTMP.text);
                    case StoreCreditDisplay cd when cd.creditDisplayText != null:
                    {
                        // The display draws the credits icon, which the text cleanup already turns into the word.
                        string raw = cd.creditDisplayText.text ?? "";
                        string t = TextClean.Clean(raw);
                        if (raw.IndexOf("<sprite", System.StringComparison.OrdinalIgnoreCase) >= 0) return t;
                        string digits = new string(t.Where(char.IsDigit).ToArray());
                        return t + " " + (long.TryParse(digits, out long cn) ? Loc.Form("credits_word", cn) : Loc.T("credits_word"));
                    }
                    case StoreScale sc when sc.weightTMP != null && !string.IsNullOrEmpty(sc.weightTMP.text): return TextClean.Clean(sc.weightTMP.text);
                    case StorePoster p: return Loc.T(p.isPulled ? "state_open" : "state_closed");
                    case StorePC pc: return PcPanel.ObjectState(pc);
                    // The machine's picture shows how stocked it is, in steps (0, 10, 25, 50, 75, 90, 100).
                    case StoreVendingMachine _ when EmporiumEntry.Instance?.vendingMachineElement?.childItem != null:
                    {
                        int capacity = SpriteHelper.GetInventoryCapacity(VendingMachineHelper.GetVendingInventory(EmporiumEntry.Instance.vendingMachineElement.childItem));
                        return Loc.T("vending_fill", VendingMachineHelper.GetSpriteNameFromCapacity("", capacity));
                    }
                    case StoreTablet _ when NegociationUIManager.Instance?.uiObject != null && NegociationUIManager.Instance.uiObject.activeSelf: return Loc.T("state_open");
                    case StoreLamp l: return Loc.T(l.isBroken ? "state_broken" : (l.light != null && l.light.activeSelf ? "state_on" : "state_off"));
                    case StoreMagnifyingGlass mg: return mg.CanEnterMode() ? null : Loc.T("obj_magnifier_nobody");
                    // The button's light: lit up while this customer can be reported.
                    case StoreSecButton sb when PlayerStore.Instance.IsClientPresent() && sb.light != null:
                        return Loc.T(sb.light.sprite == sb.normale ? "sec_light_ready" : "sec_light_off");
                }
            }
            catch { }
            return null;
        }

        public static void Activate(Obj o)
        {
            if (o?.I == null) return;
            if (Interactable.isPaused) { SpeechOut.Focus(Loc.T("obj_paused")); return; }
            if (!o.I.isAvailable)
            {
                SpeechOut.Focus(Loc.T("state_unavailable") + ". " + Tooltip(o));
                return;
            }
            // The magnifier zooms the picture onto the customer: what it shows is the customer's appearance.
            if (o.Click is StoreMagnifyingGlass mg)
            {
                if (!mg.CanEnterMode()) { SpeechOut.Focus(Loc.T("obj_magnifier_nobody")); return; }
                string look = Faces.ClientLook();
                string tell = Faces.IdleTell();
                if (!string.IsNullOrEmpty(tell)) look = string.IsNullOrEmpty(look) ? tell : look + " " + tell;
                SpeechOut.Focus(look ?? Loc.T("obj_magnifier_nolook"));
                return;
            }
            Log.Debug("Store object click: " + o.I.name);
            if (o.Click is StoreTransferButton) { Transfer(o); return; }
            // The tablet toggles: a click while it is open (behind another panel) would close it. Go to it instead;
            // Backspace in it closes it.
            if (o.Click is StoreTablet && NegociationUIManager.Instance?.uiObject != null && NegociationUIManager.Instance.uiObject.activeSelf)
            {
                var cw = CustomUIManager.Instance != null ? NegociationUIManager.Instance.window : null;
                if (cw != null) { Nav.Navigator.FocusSection("panel:" + cw.id); return; }
            }
            // These three say nothing on screen when they do nothing, and their tooltip changes while the press is being
            // carried out ("You can't call the next customer" as one walks in): say the tooltip only for a press that does nothing.
            if (o.Click is StoreBell || o.Click is StoreDismissButton || o.Click is StoreShutterButton)
            {
                if (!WillAct(o.Click)) { string why = WhyNot(o); o.I.OnClick(); SpeechOut.Focus(why); return; }
            }
            // The game asks for a short hold on the Report button and the shotgun, so a slip of the finger does not
            // call security: the mod asks for a second Enter instead (the game's instant-call option turns both off).
            var hold = o.Click as IHoldClickable ?? o.I.GetComponent<IHoldClickable>();
            if (hold != null && hold.ShouldRequireHold())
            {
                if (_armed != o.Key || UnityEngine.Time.unscaledTime > _armedUntil)
                {
                    _armed = o.Key; _armedUntil = UnityEngine.Time.unscaledTime + 3f;
                    SpeechOut.Focus(Loc.T("obj_confirm", Label(o)));
                    return;
                }
                _armed = null;
            }
            if (o.Click is StoreSecButton) { Report(o); return; }
            if (o.Click is StoreLamp lamp)
            {
                // The lamp can break, with only a snap sound: say the result of each press.
                bool wasBroken = lamp.isBroken;
                o.I.OnClick();
                if (wasBroken) { SpeechOut.Focus(Loc.T("state_broken")); return; }
                if (lamp.isBroken) { SpeechOut.Event(Loc.T("lamp_broke")); return; }
                SpeechOut.Focus(Loc.T(lamp.light != null && lamp.light.activeSelf ? "state_on" : "state_off"));
                return;
            }
            o.I.OnClick();
        }

        /// <summary>Whether a press does anything now: the conditions of StoreBell.RingBell, StoreDismissButton.OnClick and
        /// StoreShutterButton.OnClick.</summary>
        private static bool WillAct(Component c)
        {
            var ps = PlayerStore.Instance;
            bool mayDismiss = ps.IsClientPresent() && (ps.IsClientDimissable() || ps.devMode);
            switch (c)
            {
                case StoreBell _: return ps.lockNextBellFlag <= 0 && ps.storeState == PlayerStore.StoreState.OPEN && (ps.IsClientPresent() ? mayDismiss : ps.CanNextClient());
                case StoreDismissButton _: return ps.lockNextBellFlag <= 0 && mayDismiss;
                case StoreShutterButton _:
                    if (ps.lockShutterButtonFlag > 0 || ps.isClientBeingArrested || ps.isHandlingShootout) return false;
                    return ps.storeState == PlayerStore.StoreState.MORNING ? ps.CanStartDay() : ps.storeState == PlayerStore.StoreState.OPEN && (ps.CanEndDay() || ps.devMode);
            }
            return true;
        }

        /// <summary>Why a press does nothing: the object's tooltip, except where the tooltip goes on offering what cannot happen.</summary>
        private static string WhyNot(Obj o)
        {
            var ps = PlayerStore.Instance;
            if (!ps.IsClientPresent() && ps.lockNextBellFlag <= 0 && ps.storeState == PlayerStore.StoreState.OPEN)
            {
                if (o.Click is StoreBell) return StatusReport.StoreState(); // the queue is empty
                if (o.Click is StoreDismissButton) return Loc.T("hud_no_client");
            }
            return Tooltip(o);
        }

        private static string _armed;
        private static float _armedUntil;

        /// <summary>Press the Report button and say what happened: the alarm, or nothing.</summary>
        private static void Report(Obj o)
        {
            var ps = PlayerStore.Instance;
            var client = ps.currentClientInstance;
            bool before = client != null && client.GetClientBlueprint().reported;
            o.I.OnClick();
            Later.Run(0.3f, () =>
            {
                var c = PlayerStore.Instance.currentClientInstance;
                bool now = c == null || c != client || c.GetClientBlueprint().reported || PlayerStore.Instance.isClientBeingArrested;
                if (now && !before) SpeechOut.Event(Loc.T("sec_alarm"));
                else SpeechOut.Focus(Loc.T("sec_nothing"));
            });
        }

        /// <summary>The transfer button moves the client's items to your side, or your items back to the inventory: say which, and how many.</summary>
        private static void Transfer(Obj o)
        {
            var e = EmporiumEntry.Instance;
            int Count(GameInventory inv) => inv?.childItems?.Count ?? 0;
            int front = Count(e.frontInvinvElement), back = Count(e.backInvinvElement), inv = Count(e.invElement);
            o.I.OnClick();
            // The hint about moving several things at once goes away only after a mouse selection: this button is the mod's way.
            TutorialUIManager.Instance?.OnMultiSelect();
            Later.Run(0.3f, () =>
            {
                int f2 = Count(e.frontInvinvElement), b2 = Count(e.backInvinvElement), i2 = Count(e.invElement);
                if (f2 < front) SpeechOut.Focus(Loc.T("transfer_to_counter", front - f2));
                else if (i2 > inv || b2 < back || f2 < front) SpeechOut.Focus(Loc.T("transfer_to_inventory", Math.Max(i2 - inv, (back - b2) + (front - f2))));
                else SpeechOut.Focus(Loc.T("transfer_nothing"));
            });
        }

        private static List<string> Details(Obj o)
        {
            var l = new List<string>();
            // The poster on the wall can be changed since 1.0.2: say which picture hangs there.
            if (o.Click is StorePoster)
            {
                string pic = "wallposter_" + StorePosterHelper.CurrentId.ToLowerInvariant();
                if (Loc.Has(pic)) l.Add(Loc.T(pic));
            }
            if (o.Key != null && Loc.Has(o.Key + "_help")) l.Add(Loc.T(o.Key + "_help"));
            return l.Count > 0 ? l : null;
        }

        public static NavItem Item(Obj o)
        {
            return new NavItem
            {
                Key = "obj:" + o.I.GetInstanceID(),
                Label = () => Label(o),
                Details = () => Details(o),
                Activate = () => Activate(o),
                ActivateSpeaks = o.Click is StoreBell || o.Click is StoreDismissButton || o.Click is StoreShutterButton || o.Click is StoreSecButton
                                 || o.Click is StoreTransferButton || o.Click is StoreLamp,
                Target = o.I,
            };
        }
    }
}
