using System;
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
    /// The two late-game windows whose main gesture is "hover an item in the store, then click it": the hoppers
    /// (CustomUI "intake_hopper" / "outlet_hopper", HopperHelper) and the storage coordinator (CustomUI
    /// "storage_coordinator", MachineStorageCoordinator). Their pick buttons open a mod list instead: the items in
    /// view (hoppers) or the containers in view (coordinator). Enter on one runs the game's own acceptance check
    /// (PickVerdict) and the same steps the game's click runs, and says the game's refusal text when it refuses.
    /// The hopper's colour swatches are one choice (Left/Right presses the swatch, which calls SetColor); filter and
    /// preset chips say what pressing them does ("Remove X"); the coordinator's status line says its colour.
    /// </summary>
    internal static class LatePickers
    {
        public static void Install()
        {
            Panels.Readers.Add(ReadHopper);
            Panels.Readers.Add(ReadCoordinator);
        }

        /// <summary>
        /// True while the storage coordinator waits for a preset's hotkey (it reads every key with Input.GetKeyDown).
        /// The navigator should let keys through then, as it does for KeyBindHelper.IsCapturing.
        /// </summary>
        public static bool CoordinatorCapturing
        {
            get
            {
                try { return MachineStorageCoordinator.capturingPreset != null; }
                catch { return false; }
            }
        }

        // ================================================================ hoppers

        private static bool ReadHopper(GameObject go, NavSection sec)
        {
            var cw = LateKit.Window(go, HopperHelper.WINDOW_ID);
            bool intake = cw != null;
            if (cw == null) cw = LateKit.Window(go, HopperHelper.OUTLET_WINDOW_ID);
            if (cw == null) return false;
            var hopper = intake ? HopperHelper.openItem : HopperHelper.openOutlet;
            if (hopper == null) return false;
            string kp = sec.Key + "/";

            // The colour row: its caption, then a row of swatches (images with a Button on each).
            var sw0 = LateKit.Elem(cw, HopperHelper.ColorSwatchId(0));
            GameObject swatchRow = sw0 != null && sw0.root.transform.parent != null ? sw0.root.transform.parent.gameObject : null;
            GameObject colorLabel = null;
            if (swatchRow != null)
            {
                int i = swatchRow.transform.GetSiblingIndex();
                var p = swatchRow.transform.parent;
                if (i > 0 && p != null && p.GetChild(i - 1).GetComponent<TMP_Text>() != null) colorLabel = p.GetChild(i - 1).gameObject;
            }
            // Intake only: the two sliders sit right after their caption labels ("order", "keep").
            var order = intake ? LateKit.Elem(cw, HopperHelper.ORDER_LABEL_ID) : null;
            var keep = intake ? LateKit.Elem(cw, HopperHelper.KEEP_LABEL_ID) : null;
            var orderSlider = NextSlider(order, out var orderRoot);
            var keepSlider = NextSlider(keep, out var keepRoot);
            var add = intake ? LateKit.Elem(cw, HopperHelper.ADD_BUTTON_ID) : null;
            var filters = new CustomUIElement[3];
            if (intake) for (int m = 0; m < 3; m++) filters[m] = LateKit.Elem(cw, HopperHelper.FilterToggleId(m));
            var listHost = intake ? HopperHelper.listHost : null;
            bool colorDone = false;

            LateKit.Walk(go, cw, sec, kp, g =>
            {
                if (swatchRow != null && (g == colorLabel || g == swatchRow))
                {
                    if (!colorDone) { sec.Add(ColorItem(cw, hopper, colorLabel, kp)); colorDone = true; }
                    return true;
                }
                if (order != null && g == order.root && orderSlider != null) { sec.Add(SliderItem(order, orderSlider, kp + "order")); return true; }
                if (keep != null && g == keep.root && keepSlider != null) { sec.Add(SliderItem(keep, keepSlider, kp + "keep")); return true; }
                if ((orderRoot != null && g == orderRoot) || (keepRoot != null && g == keepRoot)) return true;
                if (add != null && g == add.root) { sec.Add(AddItemsItem(cw, hopper, add, kp)); return true; }
                for (int m = 0; m < 3; m++)
                    if (filters[m] != null && g == filters[m].root) { sec.Add(FilterItem(hopper, filters[m], m, kp)); return true; }
                // A filter chip: a plate with a Button and a tooltip, its item's name nested in it; pressing it removes it.
                if (listHost != null && g.transform.IsChildOf(listHost) && g.GetComponent<Button>() != null && g.GetComponent<CustomUITooltipTrigger>() != null)
                {
                    sec.Add(ChipItem(g, kp + "chip:", null));
                    return true;
                }
                return false;
            });
            return true;
        }

        /// <summary>The slider element placed right after a caption label (AddLabel then AddSlider): its Slider and its
        /// root, which the walk skips as a whole, or null.</summary>
        private static Slider NextSlider(CustomUIElement label, out GameObject root)
        {
            root = null;
            if (label == null) return null;
            var t = label.root.transform;
            var p = t.parent;
            int i = t.GetSiblingIndex();
            if (p == null || i + 1 >= p.childCount) return null;
            var next = p.GetChild(i + 1);
            var s = next.GetComponent<Slider>() ?? next.GetComponentInChildren<Slider>(true);
            if (s != null) root = next.gameObject;
            return s;
        }

        private static string HopperName(GameItem h)
        {
            try { return LateKit.Clean(h.GetDisplayName(preferCustomName: true)); } catch { return Items.Name(h); }
        }

        // ---------------------------------------------------------------- colour

        private static int SwatchCount
        {
            get { try { return HopperHelper.SWATCHES.Length; } catch { return HopperHelper.COLOR_COUNT + 1; } }
        }

        private static string ColorName(int i) => Loc.Has("late_hopper_color_" + i) ? Loc.T("late_hopper_color_" + i) : (i + 1).ToString();

        private static NavItem ColorItem(CustomUIWindow cw, GameItem hopper, GameObject caption, string kp)
        {
            string Caption()
            {
                string c = caption != null ? UiWalk.TextOf(caption) : null;
                return string.IsNullOrEmpty(c) ? LateKit.Clean(LocHelper.GetLocalizedMechanicOrDefault("mech_hopper_label_color", "Color")) : c;
            }
            return new NavItem
            {
                Key = kp + "color",
                Target = hopper,
                Label = () =>
                {
                    int c = HopperHelper.GetColor(hopper);
                    return Caption() + ", " + Loc.T("role_dropdown") + ", " + ColorName(c) + ", " + Loc.T("nav_of", c + 1, SwatchCount);
                },
                Details = () =>
                {
                    var names = new List<string>();
                    for (int i = 0; i < SwatchCount; i++) names.Add(ColorName(i));
                    return new List<string> { Loc.T("late_hopper_colors", string.Join(", ", names.ToArray())), Loc.T("hint_dropdown") };
                },
                Adjust = dir =>
                {
                    int cur = HopperHelper.GetColor(hopper);
                    int next = Mathf.Clamp(cur + dir, 0, SwatchCount - 1);
                    if (next == cur) return true;
                    // Press the swatch: the game's handler calls SetColor and moves the selection border.
                    var el = LateKit.Elem(cw, HopperHelper.ColorSwatchId(next));
                    var b = el != null ? el.root.GetComponent<Button>() : null;
                    if (b != null && b.isActiveAndEnabled && b.interactable) Pointer.Click(b.gameObject);
                    if (HopperHelper.GetColor(hopper) != next) HopperHelper.SetColor(hopper, next);
                    return true;
                },
                Activate = () => SpeechOut.Focus(Loc.T("hint_dropdown")),
            };
        }

        // ---------------------------------------------------------------- sliders and filter mode

        /// <summary>A slider named by its caption label, which also shows its value ("Run Order: 6 (After Machines)").</summary>
        private static NavItem SliderItem(CustomUIElement caption, Slider s, string key)
        {
            return new NavItem
            {
                Key = key,
                Target = s.gameObject,
                Label = () =>
                {
                    string l = caption.text != null ? UiWalk.Read(caption.text) : "";
                    l += ", " + Loc.T("role_slider");
                    if (!s.interactable) l += ", " + Loc.T("state_unavailable");
                    return l;
                },
                Details = () => new List<string> { Loc.T("late_range", s.minValue.ToString("0.##"), s.maxValue.ToString("0.##")) },
                Adjust = dir =>
                {
                    if (s == null || !s.interactable) return false;
                    float step = s.wholeNumbers ? 1f : (s.maxValue - s.minValue) / 20f;
                    s.value = Mathf.Clamp(s.value + dir * step, s.minValue, s.maxValue); // fires the game's handler
                    return true;
                },
            };
        }

        /// <summary>The three filter toggles work as one set of options (HopperHelper.OpenWindow).</summary>
        private static NavItem FilterItem(GameItem hopper, CustomUIElement el, int mode, string kp)
        {
            return new NavItem
            {
                Key = kp + "filter" + mode,
                Target = el.root,
                Label = () =>
                {
                    bool on = HopperHelper.GetFilterMode(hopper) == mode;
                    string cap = UiWalk.TextOf(el.root);
                    if (string.IsNullOrEmpty(cap)) cap = LateKit.Clean(HopperHelper.FilterCaption(mode));
                    return cap + ", " + Loc.T("role_radio") + ", " + Loc.T(on ? "state_on" : "state_off") + ", " + Loc.T("nav_of", mode + 1, 3);
                },
                Activate = () =>
                {
                    var t = el.toggle;
                    if (t == null || !t.isActiveAndEnabled || !t.interactable) { SpeechOut.Focus(Loc.T("state_unavailable")); return; }
                    if (!t.isOn) t.isOn = true; // the game's handler sets the mode and clears the other two
                },
            };
        }

        // ---------------------------------------------------------------- chips

        /// <summary>A chip whose press removes it (hopper filter list, coordinator preset): "Remove X".</summary>
        private static NavItem ChipItem(GameObject plate, string kp, Func<string, string> label, Func<List<string>> details = null)
        {
            string name = UiWalk.TextOf(plate);
            return new NavItem
            {
                Key = kp + name,
                Target = plate,
                Label = () => label != null ? label(UiWalk.TextOf(plate)) : Loc.T("late_remove", UiWalk.TextOf(plate)),
                Details = details,
                Activate = () =>
                {
                    var b = plate != null ? plate.GetComponent<Button>() : null;
                    if (b == null || !b.isActiveAndEnabled || !b.interactable) { SpeechOut.Focus(Loc.T("state_unavailable")); return; }
                    Pointer.Click(plate);
                    SpeechOut.Focus(Loc.T("late_removed", name));
                },
            };
        }

        // ---------------------------------------------------------------- hopper: add items

        private static NavItem AddItemsItem(CustomUIWindow cw, GameItem hopper, CustomUIElement add, string kp)
        {
            return new NavItem
            {
                Key = kp + "add",
                Target = add.root,
                Label = () => UiWalk.TextOf(add.root),
                Details = () => new List<string> { Loc.T("late_hopper_add_hint") },
                Activate = () =>
                {
                    // The game's own pick mode, started with the mouse: the button reads Stop and stops it.
                    if (HopperHelper.picking != HopperHelper.Pick.None)
                    {
                        var b = add.button;
                        if (b != null && b.isActiveAndEnabled && b.interactable) Pointer.Click(b.gameObject);
                        return;
                    }
                    OverlayMenu.Open(Loc.T("late_hopper_pick_title", HopperName(hopper)), () => HopperCandidates(hopper),
                        () => HopperHelper.Window() != null && HopperHelper.openItem == hopper);
                },
            };
        }

        /// <summary>The game's check for a hovered item (HopperHelper.PickVerdict), which reads the hopper being filled from pickingFor.</summary>
        private static bool HopperVerdict(GameItem hopper, GameItem it, out string message)
        {
            message = null;
            var save = HopperHelper.pickingFor;
            HopperHelper.pickingFor = hopper;
            try { return HopperHelper.PickVerdict(it, out message); }
            catch (Exception ex) { RateLimited.Warn("late.hopper.verdict", "Hopper verdict failed: " + ex.Message); return false; }
            finally { HopperHelper.pickingFor = save; }
        }

        /// <summary>One entry per item kind in view (the list holds kinds), the first one the game accepts if any.</summary>
        private static List<NavItem> HopperCandidates(GameItem hopper)
        {
            var reps = new List<GameItem>();
            var byKind = new Dictionary<string, int>();
            foreach (var it in LateKit.ItemsInView())
            {
                string kind = string.IsNullOrEmpty(it.identifier) ? "#" + it.GetHashCode() : it.identifier;
                if (byKind.TryGetValue(kind, out int at))
                {
                    if (!HopperVerdict(hopper, reps[at], out _) && HopperVerdict(hopper, it, out _)) reps[at] = it;
                    continue;
                }
                byKind[kind] = reps.Count;
                reps.Add(it);
            }
            var list = new List<NavItem>();
            foreach (var r in reps) list.Add(HopperCandidate(hopper, r));
            if (list.Count == 0) list.Add(new NavItem { Key = "none", Label = () => Loc.T("late_pick_none"), IsText = true });
            return list;
        }

        private static NavItem HopperCandidate(GameItem hopper, GameItem it)
        {
            return new NavItem
            {
                Key = "kind:" + (string.IsNullOrEmpty(it.identifier) ? "#" + it.GetHashCode() : it.identifier),
                Target = it,
                Label = () =>
                {
                    string l = Items.Name(it);
                    if (!string.IsNullOrEmpty(it.identifier) && HopperHelper.GetFilterList(hopper).Contains(it.identifier)) l += ", " + Loc.T("late_on_list");
                    else if (!HopperVerdict(hopper, it, out _)) l += ", " + Loc.T("late_cannot_add");
                    return l;
                },
                Details = () =>
                {
                    var d = new List<string> { Items.Summary(it) };
                    string where = Items.Where(it);
                    if (!string.IsNullOrEmpty(where)) d.Add(Loc.T("item_location", where));
                    return d;
                },
                Activate = () =>
                {
                    if (!HopperVerdict(hopper, it, out string msg))
                    {
                        // The game's refusal: two beeps and its hover text.
                        try { EmporiumAudioPlayer.Instance?.audioNegativeTwoBeep.Play(); } catch { }
                        SpeechOut.Focus(LateKit.Clean(msg));
                        return;
                    }
                    // What the game's click does once the check passes (HopperHelper.HandleInput).
                    var l = HopperHelper.GetFilterList(hopper);
                    l.Add(it.identifier);
                    HopperHelper.SetFilterList(hopper, l);
                    try { EmporiumAudioPlayer.Instance?.PlayUnMatched(); } catch { }
                    HopperHelper.RebuildList();
                    // The label now ends with "on the list": the navigator says it.
                },
            };
        }

        // ================================================================ storage coordinator

        private static bool ReadCoordinator(GameObject go, NavSection sec)
        {
            var cw = LateKit.Window(go, MachineStorageCoordinator.WINDOW_ID);
            if (cw == null) return false;
            var host = MachineStorageCoordinator.listHost;
            var presets = MachineStorageCoordinator.presets;
            if (host == null || presets == null) return false;
            string kp = sec.Key + "/";
            var status = LateKit.Elem(cw, MachineStorageCoordinator.STATUS_LABEL_ID);
            // FillList: one column per preset, in order, with spaces between them.
            var cols = new List<GameObject>();
            foreach (Transform c in host)
                if (c != null && c.gameObject.activeInHierarchy && c.name == "column") cols.Add(c.gameObject);
            bool mapped = cols.Count == presets.Count;
            LateKit.Walk(go, cw, sec, kp, g =>
            {
                if (status != null && g == status.root)
                {
                    if (!string.IsNullOrEmpty(StatusText(status))) sec.Add(StatusItem(status, kp));
                    return true;
                }
                if (!mapped) return false;
                int i = cols.IndexOf(g);
                if (i < 0) return false;
                return AddPreset(sec, kp + "p" + i + "/", presets[i], g);
            });
            return true;
        }

        private static string StatusText(CustomUIElement status) => status?.text != null ? UiWalk.Read(status.text) : "";

        /// <summary>The status line: the game paints successes green and refusals red; say the colour as a word.</summary>
        private static string StatusLabel(CustomUIElement status)
        {
            string text = StatusText(status);
            if (string.IsNullOrEmpty(text)) return "";
            string word = LateKit.ColorWord(status.text.text);
            return word != null ? Loc.T("late_status_line", word, text) : text;
        }

        private static NavItem StatusItem(CustomUIElement status, string kp)
        {
            return new NavItem { Key = kp + "status", Target = status.root, Label = () => StatusLabel(status), IsText = true };
        }

        private static string PresetName(MachineStorageCoordinator.Preset p) => p?.name ?? "";

        /// <summary>One preset: name, add, hotkey, delete, then its containers. False when the row is not as expected.</summary>
        private static bool AddPreset(NavSection sec, string kp, MachineStorageCoordinator.Preset preset, GameObject col)
        {
            Transform row = null, grid = null;
            foreach (Transform c in col.transform)
            {
                if (c.name == "row" && row == null) row = c;
                else if (c.name == "grid" && grid == null) grid = c;
            }
            if (row == null) return false;
            var input = row.GetComponentInChildren<TMP_InputField>(true);
            var buttons = new List<Button>();
            foreach (Transform c in row)
            {
                if (input != null && (input.transform.IsChildOf(c) || c.IsChildOf(input.transform))) continue;
                var b = c.GetComponent<Button>() ?? c.GetComponentInChildren<Button>(true);
                if (b != null) buttons.Add(b);
            }
            if (input == null || buttons.Count != 3) return false; // Add/Stop, hotkey, delete

            var name = UiWalk.InputItem(input, kp);
            name.Key = kp + "name";
            name.Label = () =>
            {
                string cap = LateKit.GameUI("ui_storage_coordinator_name_field") ?? "";
                string v = input.text;
                return (cap.Length > 0 ? cap + ", " : "") + Loc.T("role_edit") + ", " + (string.IsNullOrEmpty(v) ? Loc.T("state_blank") : v);
            };
            sec.Add(name);
            sec.Add(CoordAddItem(preset, buttons[0], kp));
            sec.Add(CoordKeyItem(preset, buttons[1], kp));
            var del = buttons[2];
            sec.Add(new NavItem
            {
                Key = kp + "delete",
                Target = del.gameObject,
                Label = () => Loc.T("late_coord_delete", PresetName(preset)),
                Activate = () =>
                {
                    if (del == null || !del.isActiveAndEnabled || !del.interactable) { SpeechOut.Focus(Loc.T("state_unavailable")); return; }
                    string n = PresetName(preset);
                    Pointer.Click(del.gameObject);
                    SpeechOut.Focus(Loc.T("late_coord_deleted", n));
                },
            });
            if (grid != null)
            {
                // The chips follow preset.itemIds (FillList), so each one's item is known for its details
                // (looked up only when asked: OwnedItemsById walks every item in the store).
                var ids = preset.itemIds != null ? new List<int>(preset.itemIds) : new List<int>();
                int k = 0;
                foreach (Transform c in grid)
                {
                    if (c == null || !c.gameObject.activeInHierarchy || c.GetComponent<Button>() == null) continue;
                    int at = k++;
                    var plate = c.gameObject;
                    sec.Add(ChipItem(plate, kp + "chip" + at + ":", n => Loc.T("late_coord_remove", n, PresetName(preset)), () =>
                    {
                        var d = new List<string>();
                        GameItem it = null;
                        try { if (at < ids.Count) MachineStorageCoordinator.OwnedItemsById().TryGetValue(ids[at], out it); } catch { }
                        if (it != null)
                        {
                            d.Add(Items.Summary(it));
                            string where = Items.Where(it);
                            if (!string.IsNullOrEmpty(where)) d.Add(Loc.T("item_location", where));
                        }
                        else
                        {
                            string missing = LateKit.GameUI("ui_storage_coordinator_missing_tooltip");
                            if (!string.IsNullOrEmpty(missing)) d.Add(missing);
                        }
                        return d;
                    }));
                }
            }
            return true;
        }

        private static NavItem CoordAddItem(MachineStorageCoordinator.Preset preset, Button b, string kp)
        {
            return new NavItem
            {
                Key = kp + "add",
                Target = b.gameObject,
                Label = () => MachineStorageCoordinator.pickingPreset == preset
                    ? UiWalk.TextOf(b.gameObject) + ", " + PresetName(preset) // the game's own pick mode: Stop
                    : Loc.T("late_coord_add", PresetName(preset)),
                Details = () => new List<string> { Loc.T("late_coord_add_hint") },
                Activate = () =>
                {
                    if (MachineStorageCoordinator.pickingPreset == preset)
                    {
                        if (b != null && b.isActiveAndEnabled && b.interactable) Pointer.Click(b.gameObject);
                        return;
                    }
                    OverlayMenu.Open(Loc.T("late_coord_pick_title", PresetName(preset)), () => CoordCandidates(preset), () => CoordAlive(preset));
                },
            };
        }

        private static bool CoordAlive(MachineStorageCoordinator.Preset preset)
        {
            try
            {
                var w = CustomUIManager.Instance != null ? CustomUIManager.Instance.GetWindow(MachineStorageCoordinator.WINDOW_ID) : null;
                return w != null && w.IsAlive && MachineStorageCoordinator.presets != null && MachineStorageCoordinator.presets.Contains(preset);
            }
            catch { return false; }
        }

        /// <summary>The game's check for a hovered container (MachineStorageCoordinator.PickVerdict), which reads the preset from pickingPreset.</summary>
        private static bool CoordVerdict(MachineStorageCoordinator.Preset preset, GameItem it, out string message)
        {
            message = null;
            var save = MachineStorageCoordinator.pickingPreset;
            MachineStorageCoordinator.pickingPreset = preset;
            try { return MachineStorageCoordinator.PickVerdict(it, out message); }
            catch (Exception ex) { RateLimited.Warn("late.coord.verdict", "Coordinator verdict failed: " + ex.Message); return false; }
            finally { MachineStorageCoordinator.pickingPreset = save; }
        }

        /// <summary>Containers and machines in view (items with a content window), then any open container window's item.</summary>
        private static List<NavItem> CoordCandidates(MachineStorageCoordinator.Preset preset)
        {
            var list = new List<NavItem>();
            var seen = new HashSet<GameItem>();
            foreach (var it in LateKit.ItemsInView())
                if (it.contentWindow != null && seen.Add(it)) list.Add(CoordCandidate(preset, it));
            foreach (var w in Items.OpenContainers())
            {
                try
                {
                    if (w.parentItems == null) continue;
                    foreach (var it in w.parentItems)
                        if (it != null && it.contentWindow == w && Items.Alive(it) && seen.Add(it)) list.Add(CoordCandidate(preset, it));
                }
                catch { }
            }
            if (list.Count == 0) list.Add(new NavItem { Key = "none", Label = () => Loc.T("late_coord_pick_none"), IsText = true });
            return list;
        }

        private static NavItem CoordCandidate(MachineStorageCoordinator.Preset preset, GameItem it)
        {
            return new NavItem
            {
                Key = "box:" + it.GetHashCode(),
                Target = it,
                Label = () =>
                {
                    var parts = new List<string> { Items.Name(it) };
                    string where = Items.Where(it);
                    if (!string.IsNullOrEmpty(where)) parts.Add(where);
                    try { if (it.contentWindow != null && it.contentWindow.IsVisible()) parts.Add(Loc.T("state_open")); } catch { }
                    if (preset.itemIds != null && preset.itemIds.Contains(it.uniqueId) && it.uniqueId != 0) parts.Add(Loc.T("late_coord_in_preset"));
                    else if (!CoordVerdict(preset, it, out _)) parts.Add(Loc.T("late_cannot_add"));
                    return string.Join(", ", parts.ToArray());
                },
                Details = () => new List<string> { Items.Summary(it) },
                Activate = () =>
                {
                    if (!CoordVerdict(preset, it, out string msg))
                    {
                        // The game's refusal: the status line turns red with its text, and two beeps.
                        try { MachineStorageCoordinator.SetStatus(msg, MachineStorageCoordinator.StatusKind.Failure); } catch { }
                        try { MachineStorageCoordinator.PlayRefused(); } catch { }
                        SpeechOut.Focus(LateKit.Clean(msg));
                        return;
                    }
                    // What the game's click does once the check passes (MachineStorageCoordinator.HandlePick).
                    int id = it.GetUniqueID();
                    preset.itemIds.Add(id);
                    preset.SetTabs(id, it.GetContentTabsSelection());
                    MachineStorageCoordinator.SaveOpenPresets();
                    try { MachineStorageCoordinator.PlayAccepted(); } catch { }
                    MachineStorageCoordinator.RebuildList();
                    // The label now ends with "in this preset": the navigator says it.
                },
            };
        }

        // ---------------------------------------------------------------- hotkey

        private static string KeyText(MachineStorageCoordinator.Preset p)
        {
            try { return LateKit.Clean(MachineStorageCoordinator.KeyName(p.keyCode)); } catch { return ""; }
        }

        private static NavItem CoordKeyItem(MachineStorageCoordinator.Preset preset, Button b, string kp)
        {
            return new NavItem
            {
                Key = kp + "key",
                Target = b.gameObject,
                Label = () => MachineStorageCoordinator.capturingPreset == preset
                    ? Loc.T("late_coord_capturing", PresetName(preset))
                    : Loc.T("late_coord_key", PresetName(preset), KeyText(preset)),
                Details = () => new List<string> { Loc.T("late_coord_key_hint") },
                Activate = () =>
                {
                    if (b == null || !b.isActiveAndEnabled || !b.interactable) { SpeechOut.Focus(Loc.T("state_unavailable")); return; }
                    bool capturing = MachineStorageCoordinator.capturingPreset == preset;
                    Pointer.Click(b.gameObject); // StartCapture, or StopCapture when it was already waiting
                    // The label change ("press the key for...") is spoken by the navigator; then wait for the key.
                    if (!capturing) WatchCapture(preset, CurrentStatus());
                },
            };
        }

        private static string CurrentStatus()
        {
            try
            {
                var w = CustomUIManager.Instance != null ? CustomUIManager.Instance.GetWindow(MachineStorageCoordinator.WINDOW_ID) : null;
                return w != null && w.IsAlive ? StatusLabel(LateKit.Elem(w, MachineStorageCoordinator.STATUS_LABEL_ID)) : null;
            }
            catch { return null; }
        }

        /// <summary>While the game waits for the hotkey: say a refusal when the status line changes, then the key it took.</summary>
        private static void WatchCapture(MachineStorageCoordinator.Preset preset, string last)
        {
            Later.Run(0.2f, () =>
            {
                string now = CurrentStatus();
                if (now == null) return; // the window closed
                if (MachineStorageCoordinator.capturingPreset == preset)
                {
                    if (!string.IsNullOrEmpty(now) && now != last) SpeechOut.Focus(now);
                    WatchCapture(preset, now);
                    return;
                }
                SpeechOut.Focus(Loc.T("late_coord_key", PresetName(preset), KeyText(preset)));
            }, "late.coord.capture");
        }
    }
}
