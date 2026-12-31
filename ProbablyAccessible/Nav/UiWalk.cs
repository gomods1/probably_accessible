using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using ProbablyAccessible.Core;
using ProbablyAccessible.Speech;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProbablyAccessible.Nav
{
    /// <summary>
    /// Generic reader for uGUI panels: walks a panel in hierarchy order (the game's own structure, never screen
    /// position) and turns controls and texts into navigable items. A control's texts are its label; texts outside any
    /// control become read-only lines, so a panel reads like a document.
    /// </summary>
    internal static class UiWalk
    {
        public static bool Visible(GameObject go)
        {
            if (go == null || !go.activeInHierarchy) return false;
            var t = go.transform;
            while (t != null)
            {
                var cg = t.GetComponent<CanvasGroup>();
                if (cg != null && cg.alpha < 0.02f) return false;
                if (cg != null && cg.ignoreParentGroups) break;
                t = t.parent;
            }
            var rt = go.transform as RectTransform;
            if (rt != null && (rt.rect.width <= 0.5f || rt.rect.height <= 0.5f) && go.GetComponent<LayoutGroup>() == null) return false;
            return true;
        }

        public static bool TextVisible(TMP_Text t)
        {
            if (t == null || !t.enabled || !Visible(t.gameObject)) return false;
            if (t.color.a < 0.05f) return false;
            return true;
        }

        public static string Read(TMP_Text t)
        {
            if (t == null) return "";
            string s = t.text;
            if (string.IsNullOrEmpty(s)) return "";
            // Window texts that teach a mouse gesture are said as the keyboard way.
            return MouseWording.Rewrite(TextClean.Clean(s));
        }

        /// <summary>All visible texts under a control, joined.</summary>
        public static string TextOf(GameObject go, int max = 6)
        {
            if (go == null) return "";
            var sb = new StringBuilder();
            int n = 0;
            foreach (var t in go.GetComponentsInChildren<TMP_Text>(false))
            {
                if (!TextVisible(t)) continue;
                string s = Read(t);
                if (string.IsNullOrEmpty(s) || IsPlaceholder(s)) continue;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(s);
                if (++n >= max) break;
            }
            return sb.ToString();
        }

        private static readonly Regex Placeholder = new Regex("^(New Text|Text|Text \\(TMP\\)|Lorem.*|Button|Label|Placeholder|\\.\\.\\.)$", RegexOptions.IgnoreCase);
        public static bool IsPlaceholder(string s) => Placeholder.IsMatch(s.Trim());

        private static readonly Regex Camel = new Regex("(?<=[a-z])(?=[A-Z])");
        public static string CleanName(string n)
        {
            if (string.IsNullOrEmpty(n)) return "";
            n = n.Replace("(Clone)", "").Replace("_", " ").Replace("-", " ");
            n = Camel.Replace(n, " ");
            n = Regex.Replace(n, "\\b(btn|button|Button|Btn)\\b", "button");
            return Regex.Replace(n, "\\s+", " ").Trim();
        }

        /// <summary>The tooltip text a control shows on hover, from any of the game's tooltip components.</summary>
        public static string TooltipOf(GameObject go)
        {
            if (go == null) return null;
            try
            {
                var tc = go.GetComponentInParent<TooltipContainer>();
                if (tc != null && tc.gameObject == go)
                {
                    var ti = go.GetComponent<TooltipInterface>();
                    if (ti != null && ti.IsTooltipEnabled()) return ti.GetTooltip();
                    if (!string.IsNullOrEmpty(tc.content)) return tc.content;
                }
                var tt = go.GetComponent<TabletTooltipTrigger>() ?? go.GetComponentInChildren<TabletTooltipTrigger>();
                if (tt != null && tt.provider != null) return tt.provider();
                var ct = go.GetComponent<CustomUITooltipTrigger>() ?? go.GetComponentInChildren<CustomUITooltipTrigger>();
                if (ct != null && !string.IsNullOrEmpty(ct.tooltipText)) return ct.tooltipText;
            }
            catch (Exception ex) { RateLimited.Warn("tooltipof", "Tooltip read failed: " + ex.Message); }
            return null;
        }

        /// <summary>Texts hidden behind &lt;link&gt; info icons in a text (game options, perks).</summary>
        public static List<string> LinkTexts(GameObject go)
        {
            var list = new List<string>();
            if (go == null) return list;
            foreach (var t in go.GetComponentsInChildren<TMP_Text>(false))
            {
                if (t == null || string.IsNullOrEmpty(t.text) || t.text.IndexOf("<link", StringComparison.Ordinal) < 0) continue;
                foreach (Match m in Regex.Matches(t.text, "<link=\"?([^\">]+)\"?>"))
                {
                    string id = m.Groups[1].Value;
                    string s = LinkText(id);
                    if (!string.IsNullOrEmpty(s)) list.Add(s);
                }
            }
            return list;
        }

        public static string LinkText(string id)
        {
            try { return TMPIconHover.ResolveLinkText(id); }
            catch { return null; }
        }

        // ---------------------------------------------------------------- collecting

        /// <summary>
        /// Add the controls and texts under <paramref name="root"/> to <paramref name="sec"/> in hierarchy order.
        /// <paramref name="skip"/> lets a caller exclude subtrees it reads itself.
        /// </summary>
        public static void Collect(GameObject root, NavSection sec, bool texts = true, Func<GameObject, bool> skip = null, string keyPrefix = "")
        {
            if (root == null || !Visible(root)) return;
            Walk(root.transform, sec, texts, skip, keyPrefix);
        }

        private static void Walk(Transform t, NavSection sec, bool texts, Func<GameObject, bool> skip, string kp)
        {
            var go = t.gameObject;
            if (!go.activeInHierarchy) return;
            if (skip != null && skip(go)) return;
            var cg = go.GetComponent<CanvasGroup>();
            if (cg != null && cg.alpha < 0.02f) return;

            // The dock / pop-out button of draggable paper panels only moves the panel on screen.
            if ((go.name == "WindowButton" || go.name == "ScreenButton") && t.parent != null && t.parent.GetComponent<UIDragHandler>() != null) return;
            var item = ControlItem(go, kp);
            if (item != null)
            {
                sec.Add(item);
                return; // a control's texts are its label
            }
            // An info icon: an image whose hover tooltip explains the panel or the thing next to it.
            if (texts && go.GetComponent<TMP_Text>() == null && go.GetComponent<Image>() != null)
            {
                var tc = go.GetComponent<TooltipContainer>();
                if (tc != null && !string.IsNullOrWhiteSpace(tc.content))
                {
                    var tcc = tc;
                    sec.Add(new NavItem { Key = kp + "info:" + go.GetInstanceID(), Label = () => Loc.T("info_icon", TextClean.Clean(tcc.content)), IsText = true, Target = go });
                    return;
                }
            }
            if (texts)
            {
                var tmp = go.GetComponent<TMP_Text>();
                if (tmp != null && TextVisible(tmp) && go.GetComponent<TMP_InputField>() == null && !LabelsAControl(go))
                {
                    string s = Read(tmp);
                    if (!string.IsNullOrEmpty(s) && !IsPlaceholder(s) && HasWord(s))
                    {
                        // A text of several paragraphs (a note, an article) is read line by line.
                        var lines = MouseWording.Lines(tmp.text);
                        lines.RemoveAll(x => !HasWord(x));
                        if (lines.Count > 1)
                            for (int n = 0; n < lines.Count; n++)
                            {
                                int ln = n;
                                sec.Add(new NavItem { Key = kp + "t:" + tmp.GetInstanceID() + ":" + n, Label = () => { var now = MouseWording.Lines(tmp.text); now.RemoveAll(x => !HasWord(x)); return ln < now.Count ? now[ln] : ""; }, IsText = true, Target = tmp.gameObject });
                            }
                        else sec.Add(TextItem(tmp, kp));
                    }
                }
            }
            for (int i = 0; i < t.childCount; i++)
                Walk(t.GetChild(i), sec, texts, skip, kp);
        }

        /// <summary>A text whose child is a value control (the game puts toggles and sliders under their label): the control reads it.</summary>
        public static bool LabelsAControl(GameObject go)
        {
            for (int i = 0; i < go.transform.childCount; i++)
            {
                var c = go.transform.GetChild(i).gameObject;
                if (!c.activeInHierarchy) continue;
                if (c.GetComponent<Toggle>() != null || c.GetComponent<Slider>() != null || c.GetComponent<TMP_Dropdown>() != null || c.GetComponent<TabletCheckbox>() != null) return true;
            }
            return LabelsRowControl(go);
        }

        /// <summary>A label at the start of a horizontal row whose later entries are value controls (box, slider,
        /// toggle, dropdown): those controls are named by it (RowLabel), so it is not a stop of its own.</summary>
        private static bool LabelsRowControl(GameObject go)
        {
            var cur = go.transform;
            for (int up = 0; up < 2 && cur.parent != null; up++, cur = cur.parent)
            {
                var row = cur.parent;
                if (row.GetComponent<HorizontalLayoutGroup>() == null) continue;
                for (int i = cur.GetSiblingIndex() + 1; i < row.childCount; i++)
                {
                    var sib = row.GetChild(i).gameObject;
                    if (!sib.activeInHierarchy) continue;
                    if (sib.GetComponentInChildren<Slider>() != null || sib.GetComponentInChildren<TMP_InputField>() != null
                        || sib.GetComponentInChildren<Toggle>() != null || sib.GetComponentInChildren<TMP_Dropdown>() != null)
                        return true;
                }
                return false;
            }
            return false;
        }

        private static bool HasWord(string s)
        {
            foreach (char c in s) if (char.IsLetterOrDigit(c)) return true;
            return false;
        }

        public static NavItem TextItem(TMP_Text tmp, string kp = "")
        {
            var links = LinkTexts(tmp.gameObject);
            return new NavItem
            {
                Key = kp + "t:" + tmp.GetInstanceID(),
                Label = () => Read(tmp),
                Details = links.Count > 0 ? (Func<List<string>>)(() => LinkTexts(tmp.gameObject)) : null,
                IsText = true,
                Target = tmp.gameObject,
            };
        }

        /// <summary>A navigable item for a control on this GameObject, or null if it is not a control.</summary>
        public static NavItem ControlItem(GameObject go, string kp = "")
        {
            // Game-specific clickables first (they may also carry a Button).
            var slot = go.GetComponent<WildNetworkSlot>();
            if (slot != null) return SlotItem(slot, kp);
            var row = go.GetComponent<TabletListRow>();
            if (row != null) return RowItem(row, kp);
            var cb = go.GetComponent<TabletCheckbox>();
            if (cb != null) return TabletCheckboxItem(cb, kp);

            var input = go.GetComponent<TMP_InputField>();
            if (input != null) return InputItem(input, kp);
            var dd = go.GetComponent<TMP_Dropdown>();
            if (dd != null) return DropdownItem(dd, kp);
            var toggle = go.GetComponent<Toggle>();
            if (toggle != null) return ToggleItem(toggle, kp);
            var slider = go.GetComponent<Slider>();
            if (slider != null) return SliderItem(slider, kp);
            var button = go.GetComponent<Button>();
            if (button != null) return ButtonItem(button, kp);
            if (go.GetComponent<Scrollbar>() != null) return null;
            return null;
        }

        public static string ButtonLabel(GameObject go)
        {
            string s = TextOf(go);
            if (!string.IsNullOrEmpty(s)) return s;
            string tip = TooltipOf(go);
            if (!string.IsNullOrEmpty(tip)) return MouseWording.Rewrite(TextClean.Clean(tip));
            string n = go.name.ToLowerInvariant();
            if (n.Contains("close") || n.Contains("exit")) return Loc.T("ui_close");
            if (n.Contains("back")) return Loc.T("ui_back");
            if (n.Contains("next") || n.Contains("right")) return Loc.T("ui_next");
            if (n.Contains("prev") || n.Contains("left")) return Loc.T("ui_previous");
            return CleanName(go.name);
        }

        public static NavItem ButtonItem(Button b, string kp = "", Func<string> label = null)
        {
            return new NavItem
            {
                Key = kp + "b:" + b.GetInstanceID(),
                Label = () =>
                {
                    if (b == null || !b.gameObject.activeInHierarchy) return "";
                    string l = label != null ? label() : ButtonLabel(b.gameObject);
                    if (!b.interactable) l += ", " + Loc.T("state_unavailable");
                    return l;
                },
                Details = () => Tip(b.gameObject),
                Activate = () => Click(b),
                Target = b.gameObject,
            };
        }

        public static List<string> Tip(GameObject go)
        {
            var l = new List<string>();
            string tip = TooltipOf(go);
            if (!string.IsNullOrEmpty(tip)) l.AddRange(MouseWording.Lines(tip));
            l.AddRange(LinkTexts(go));
            // A control under its label text: the label's info links describe the control.
            var p = go.transform.parent;
            if (p != null && p.GetComponent<TMP_Text>() != null && LabelsAControl(p.gameObject)) l.AddRange(LinkTexts(p.gameObject));
            // A control named by its row's label (custom difficulty): the label's info link explains the setting.
            if (p != null && p.GetComponent<HorizontalLayoutGroup>() != null)
                for (int i = go.transform.GetSiblingIndex() - 1; i >= 0; i--)
                {
                    var sib = p.GetChild(i).gameObject;
                    if (!sib.activeInHierarchy || sib.GetComponentInChildren<Selectable>() != null || sib.GetComponentInChildren<TMP_Text>() == null) continue;
                    foreach (var s in LinkTexts(sib)) if (!l.Contains(s)) l.Add(s);
                    break;
                }
            return l;
        }

        public static void Click(Button b)
        {
            if (b == null) return;
            if (!b.interactable || !b.isActiveAndEnabled)
            {
                string tip = TooltipOf(b.gameObject);
                SpeechOut.Focus(Loc.T("state_unavailable") + (string.IsNullOrEmpty(tip) ? "" : ". " + MouseWording.Rewrite(TextClean.Clean(tip))));
                return;
            }
            Pointer.Click(b.gameObject);
        }

        public static NavItem ToggleItem(Toggle t, string kp = "")
        {
            return new NavItem
            {
                Key = kp + "tg:" + t.GetInstanceID(),
                Label = () =>
                {
                    string l = LabelNear(t.gameObject);
                    l += ", " + Loc.T("role_checkbox") + ", " + Loc.T(t.isOn ? "state_checked" : "state_unchecked");
                    if (!t.interactable) l += ", " + Loc.T("state_unavailable");
                    return l;
                },
                Details = () => Tip(t.gameObject),
                Activate = () =>
                {
                    if (!t.interactable) { SpeechOut.Focus(Loc.T("state_unavailable")); return; }
                    t.isOn = !t.isOn;
                },
                Target = t.gameObject,
            };
        }

        /// <summary>A toggle or slider's label: its own texts, else the previous sibling's text, else the parent's first text.</summary>
        /// <summary>In a horizontal row (label, then controls), the label: the nearest earlier text that is not itself
        /// a control. Null when the control is not in such a row.</summary>
        private static string RowLabel(GameObject go)
        {
            var p = go.transform.parent;
            if (p == null || p.GetComponent<HorizontalLayoutGroup>() == null) return null;
            for (int i = go.transform.GetSiblingIndex() - 1; i >= 0; i--)
            {
                var sib = p.GetChild(i).gameObject;
                if (!sib.activeInHierarchy || sib.GetComponentInChildren<Selectable>() != null) continue;
                string s = TextOf(sib, 1);
                if (!string.IsNullOrEmpty(s)) return s;
            }
            return null;
        }

        public static string LabelNear(GameObject go)
        {
            string row = RowLabel(go);
            // An input box's own text is its value, which the item says after its role: the row names it.
            if (row != null && go.GetComponent<TMP_InputField>() != null) return row;
            string own = TextOf(go, 2);
            // A toggle whose own text is only the option ("Monday") after the row's label ("Visits"): both.
            if (!string.IsNullOrEmpty(own)) return row != null && row != own ? row.TrimEnd(':', ' ') + ": " + own : own;
            if (row != null) return row;
            var p = go.transform.parent;
            if (p != null)
            {
                var pt = p.GetComponent<TMP_Text>();
                if (pt != null && TextVisible(pt))
                {
                    string ps = Read(pt);
                    if (!string.IsNullOrEmpty(ps)) return ps;
                }
                int idx = go.transform.GetSiblingIndex();
                // Earlier texts that are not controls first (a slider after an input box is named by the row's label,
                // not by the box's value), then any earlier text.
                for (int i = idx - 1; i >= 0; i--)
                {
                    var sib = p.GetChild(i).gameObject;
                    if (!sib.activeInHierarchy || sib.GetComponentInChildren<Selectable>() != null) continue;
                    string s = TextOf(sib, 1);
                    if (!string.IsNullOrEmpty(s)) return s;
                }
                for (int i = idx - 1; i >= 0; i--)
                {
                    var sib = p.GetChild(i).gameObject;
                    if (!sib.activeInHierarchy) continue;
                    string s = TextOf(sib, 1);
                    if (!string.IsNullOrEmpty(s)) return s;
                }
                for (int i = idx + 1; i < p.childCount; i++)
                {
                    var sib = p.GetChild(i).gameObject;
                    if (!sib.activeInHierarchy || sib.GetComponent<Selectable>() != null) continue;
                    string s = TextOf(sib, 1);
                    if (!string.IsNullOrEmpty(s)) return s;
                }
            }
            string tip = TooltipOf(go);
            if (!string.IsNullOrEmpty(tip)) return MouseWording.Rewrite(TextClean.Clean(tip));
            return CleanName(go.name);
        }

        public static NavItem SliderItem(Slider s, string kp = "")
        {
            return new NavItem
            {
                Key = kp + "sl:" + s.GetInstanceID(),
                Label = () => LabelNear(s.gameObject) + ", " + Loc.T("role_slider") + ", " + SliderValue(s) + (s.interactable ? "" : ", " + Loc.T("state_unavailable")),
                Details = () => Tip(s.gameObject),
                Adjust = dir =>
                {
                    if (!s.interactable) return true; // greyed out: the label is said again, with "unavailable"
                    float step = s.wholeNumbers ? 1f : (s.maxValue - s.minValue) / 20f;
                    s.value = Mathf.Clamp(s.value + dir * step, s.minValue, s.maxValue);
                    return true;
                },
                Target = s.gameObject,
            };
        }

        private static string SliderValue(Slider s)
        {
            // A slider paired with an input box in its row (custom difficulty): the box shows the real value.
            try
            {
                var p = s.transform.parent;
                var box = p != null ? p.GetComponentInChildren<TMP_InputField>() : null;
                if (box != null && box.gameObject.activeInHierarchy && !string.IsNullOrEmpty(box.text)) return box.text;
            }
            catch { }
            if (s.wholeNumbers) return ((int)s.value).ToString();
            if (s.minValue >= 0f && s.maxValue <= 1.001f) return Mathf.RoundToInt(s.value * 100f) + "%";
            return s.value.ToString("0.##");
        }

        public static NavItem DropdownItem(TMP_Dropdown d, string kp = "")
        {
            return new NavItem
            {
                Key = kp + "dd:" + d.GetInstanceID(),
                Label = () =>
                {
                    string cap = d.options.Count > d.value && d.value >= 0 ? TextClean.Clean(d.options[d.value].text) : "";
                    string l = LabelNear(d.gameObject);
                    if (l == cap || string.IsNullOrEmpty(l)) l = "";
                    return (l.Length > 0 ? l + ", " : "") + Loc.T("role_dropdown") + ", " + cap + ", " + Loc.T("nav_of", d.value + 1, d.options.Count)
                           + (d.interactable ? "" : ", " + Loc.T("state_unavailable"));
                },
                Details = () =>
                {
                    var l = Tip(d.gameObject);
                    l.Add(Loc.T("hint_dropdown"));
                    return l;
                },
                Adjust = dir =>
                {
                    if (!d.interactable) return true;
                    if (d.options.Count == 0) return false;
                    int v = Mathf.Clamp(d.value + dir, 0, d.options.Count - 1);
                    if (v != d.value) d.value = v; // fires onValueChanged like a mouse pick
                    return true;
                },
                Activate = () => SpeechOut.Focus(Loc.T("hint_dropdown")),
                Target = d.gameObject,
            };
        }

        public static NavItem InputItem(TMP_InputField f, string kp = "")
        {
            return new NavItem
            {
                Key = kp + "in:" + f.GetInstanceID(),
                Label = () =>
                {
                    string l = LabelNear(f.gameObject);
                    string val = f.text;
                    if (string.IsNullOrEmpty(val) && f.placeholder is TMP_Text ph) l = string.IsNullOrEmpty(l) ? Read(ph) : l;
                    return l + ", " + Loc.T("role_edit") + ", " + (string.IsNullOrEmpty(val) ? Loc.T("state_blank") : val);
                },
                Details = () => Tip(f.gameObject),
                Activate = () =>
                {
                    if (!f.interactable) { SpeechOut.Focus(Loc.T("state_unavailable")); return; }
                    EventSystem.current?.SetSelectedGameObject(f.gameObject);
                    f.ActivateInputField();
                    SpeechOut.Focus(Loc.T("nav_editing"));
                },
                Target = f.gameObject,
            };
        }

        public static NavItem SlotItem(WildNetworkSlot slot, string kp = "")
        {
            return new NavItem
            {
                Key = kp + "ws:" + slot.GetInstanceID(),
                Label = () => TextOf(slot.gameObject) is string s && s.Length > 0 ? s : CleanName(slot.id),
                Details = () => Tip(slot.gameObject),
                Activate = () =>
                {
                    // Some slots (Wild's network tabs) carry no click of their own: the Button beside them does it.
                    if (slot.onClick != null) { slot.onClick.Invoke(slot.id); return; }
                    var b = slot.GetComponent<Button>();
                    if (b != null && b.interactable) Click(b);
                    else if (b != null) SpeechOut.Focus(Loc.T("state_selected"));
                },
                OnFocus = () => Hover.Set(slot),
                Target = slot.gameObject,
            };
        }

        public static NavItem RowItem(TabletListRow row, string kp = "")
        {
            return new NavItem
            {
                Key = kp + "row:" + row.GetInstanceID(),
                Label = () =>
                {
                    string s = TextOf(row.gameObject);
                    if (row.selected) s += ", " + Loc.T("state_selected");
                    return s;
                },
                Details = () => Tip(row.gameObject),
                Activate = row.selectable ? (Action)(() => row.onClick?.Invoke()) : null,
                IsText = !row.selectable,
                Target = row.gameObject,
            };
        }

        public static NavItem TabletCheckboxItem(TabletCheckbox cb, string kp = "")
        {
            return new NavItem
            {
                Key = kp + "tcb:" + cb.GetInstanceID(),
                Label = () => LabelNear(cb.gameObject) + ", " + Loc.T("role_checkbox") + ", " + Loc.T(cb.IsOn ? "state_checked" : "state_unchecked")
                              + (cb.interactable ? "" : ", " + Loc.T("state_unavailable")),
                Details = () => Tip(cb.gameObject),
                Activate = () => cb.Toggle(),
                Target = cb.gameObject,
            };
        }
    }

    /// <summary>Simulated pointer events for uGUI objects (base 10.4 activation ladder, step 2).</summary>
    internal static class Pointer
    {
        public static PointerEventData Data(GameObject go, PointerEventData.InputButton button = PointerEventData.InputButton.Left)
        {
            var es = EventSystem.current;
            var d = new PointerEventData(es) { button = button, clickCount = 1 };
            var rt = go != null ? go.transform as RectTransform : null;
            if (rt != null)
            {
                var canvas = go.GetComponentInParent<Canvas>();
                Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                Vector3 world = rt.TransformPoint(rt.rect.center);
                d.position = RectTransformUtility.WorldToScreenPoint(cam, world);
            }
            d.pointerPress = go;
            d.rawPointerPress = go;
            d.pointerEnter = go;
            return d;
        }

        /// <summary>Full click: enter, down, up, click on the same frame, the way most uGUI buttons accept it.</summary>
        public static void Click(GameObject go)
        {
            if (go == null) return;
            var d = Data(go);
            ExecuteEvents.ExecuteHierarchy(go, d, ExecuteEvents.pointerEnterHandler);
            ExecuteEvents.ExecuteHierarchy(go, d, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(go, d, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(go, d, ExecuteEvents.pointerClickHandler);
            ExecuteEvents.ExecuteHierarchy(go, d, ExecuteEvents.pointerExitHandler);
            // uGUI marks the pressed button selected; Submit would re-click it later. Keep selection empty.
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == go)
                EventSystem.current.SetSelectedGameObject(null);
        }
    }

    /// <summary>Mirrors keyboard focus onto the game's hover callbacks (pointer enter / exit), clearing the old one first.</summary>
    internal static class Hover
    {
        private static WildNetworkSlot _slot;

        public static void Set(WildNetworkSlot s)
        {
            Clear();
            _slot = s;
            try { s?.onHover?.Invoke(s.id, true); } catch { }
        }

        public static void Clear()
        {
            if (_slot != null)
            {
                try { _slot.onHover?.Invoke(_slot.id, false); } catch { }
                _slot = null;
            }
        }
    }
}
