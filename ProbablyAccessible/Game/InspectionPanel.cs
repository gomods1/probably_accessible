using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using ProbablyAccessible.Core;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Patches;
using ProbablyAccessible.Speech;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// The inspection tray (InspectionUIManager, opened by the magnifying glass). The game draws the item as layered
    /// pictures chosen from its tags (CigaretteUI, StampUI, InjectorUI, RibwichUI, AppHandUI, FuelUI, InsBerryUI);
    /// each visible part is read as words for exactly the picture that is drawn: the Image's sprite name (plus its
    /// orientation) picks a Lang line "insp_&lt;view&gt;_&lt;sprite&gt;". Descriptions are neutral and share one
    /// template per part, so the player compares them with the handbooks as a sighted player compares pictures; the
    /// hidden genuine/counterfeit tags are never read. The item is drawn twice with the same parts (on the tray and
    /// magnified under the glass); one copy is read. Then the counterfeit check (the issue checkboxes and Confront),
    /// the appraisal controls, Close.
    /// </summary>
    internal static class InspectionPanel
    {
        public static void Install()
        {
            Panels.Titlers.Add(go => Is(go) ? Title() : null);
            Panels.Readers.Add(Read);
            Panels.Closers.Add(go =>
            {
                if (!Is(go)) return false;
                Ins.CloseUI();
                return true;
            });
            PatchAll.Hook(typeof(InspectionUIManager), "OnInspectItem", typeof(InspectionPanel), prefix: nameof(InspectPre), postfix: nameof(InspectPost));
            PatchAll.Hook(typeof(InspectionUIManager), "OnConfront", typeof(InspectionPanel), prefix: nameof(ConfrontPre));
            PatchAll.Hook(typeof(InspectableHelper), "OnConfrontSuccess", typeof(InspectionPanel), postfix: nameof(SuccessPost));
            PatchAll.Hook(typeof(InspectionUIManager), "OnConfrontFailed", typeof(InspectionPanel), postfix: nameof(FailedPost));
        }

        private static InspectionUIManager Ins => InspectionUIManager.Instance;

        private static bool Is(GameObject go)
        {
            try { return Ins != null && go != null && go == Ins.panel; }
            catch { return false; }
        }

        private static string Title()
        {
            var it = Ins.currentInspectingItem;
            return it != null ? Loc.T("insp_title", Items.Name(it)) : Loc.T("insp_panel");
        }

        // ---------------------------------------------------------------- reader

        private static bool Read(GameObject go, NavSection sec)
        {
            if (!Is(go)) return false;
            var ins = Ins;
            var it = ins.currentInspectingItem;
            string kp = sec.Key + "/";
            if (it != null)
            {
                // What the seller claims: the same text as the tablet's Condition line (the claim, never the truth).
                if (Claim(it) != null)
                    sec.Add(new NavItem { Key = kp + "claim", Label = () => Loc.T("insp_claim", Claim(it) ?? ""), IsText = true });

                int before = sec.Items.Count;
                // Each item is drawn twice, the same way: on the tray and magnified under the glass. Read one.
                AddViews(sec, kp, Pick(ins.cigaretteUISmall, ins.cigaretteUILarge), Pick(ins.stampUISmall, ins.stampUILarge), Pick(ins.injectorUISmall, ins.injectorUILarge),
                    Pick(ins.ribwichUISmall, ins.ribwichUILarge), Pick(ins.appHandUISmall, ins.appHandUILarge), Pick(ins.fuelUISmall, ins.fuelUILarge), Pick(ins.insBerryUISmall, ins.insBerryUILarge));
                if (sec.Items.Count == before) sec.Add(new NavItem { Key = kp + "nothing", Label = () => Loc.T("insp_nothing"), IsText = true });

                Check(ins, it, sec, kp);
            }
            else sec.Add(new NavItem { Key = kp + "nothing", Label = () => Loc.T("insp_nothing"), IsText = true });

            if (ins.appraisalPanel != null && ins.appraisalPanel.activeInHierarchy)
                UiWalk.Collect(ins.appraisalPanel, sec, true, null, kp + "appraisal/");

            sec.Add(new NavItem { Key = kp + "close", Label = () => Loc.T("ui_close"), Activate = () => Ins.CloseUI(), Target = ins.panel });
            return true;
        }

        /// <summary>Parts of every active view, in the order of the game's issue checkboxes (or of the handbook).</summary>
        private static void AddViews(NavSection sec, string kp, CigaretteUI cig, StampUI stamp, InjectorUI inj, RibwichUI rib, AppHandUI hand, FuelUI fuel, InsBerryUI berry)
        {
            if (On(cig)) Cigarette(cig, sec, kp);
            if (On(stamp)) Stamp(stamp, sec, kp);
            if (On(inj)) Injector(inj, sec, kp);
            if (On(rib)) Ribwich(rib, sec, kp);
            if (On(hand)) Hand(hand, sec, kp);
            if (On(fuel)) Fuel(fuel, sec, kp);
            if (On(berry)) Berry(berry, sec, kp);
        }

        private static bool On(Component c) => c != null && c.gameObject.activeInHierarchy;

        private static T Pick<T>(T small, T large) where T : Component => On(small) ? small : large;

        /// <summary>
        /// Parts of a picture view anywhere (the tray, or a handbook page that embeds one, like the Ribwich guide):
        /// one line per part, the same words the tray uses. For the paper reader.
        /// </summary>
        public static List<string> DescribeView(GameObject root)
        {
            var lines = new List<string>();
            if (root == null) return lines;
            var sec = new NavSection("view", null);
            try
            {
                AddViews(sec, "", root.GetComponentInChildren<CigaretteUI>(false), root.GetComponentInChildren<StampUI>(false), root.GetComponentInChildren<InjectorUI>(false),
                    root.GetComponentInChildren<RibwichUI>(false), root.GetComponentInChildren<AppHandUI>(false), root.GetComponentInChildren<FuelUI>(false), root.GetComponentInChildren<InsBerryUI>(false));
            }
            catch (Exception ex) { RateLimited.Warn("inspview", "Picture view read failed: " + ex.Message); }
            foreach (var i in sec.Items) { string l = i.SafeLabel(); if (!string.IsNullOrEmpty(l)) lines.Add(l); }
            return lines;
        }

        // ---------------------------------------------------------------- views

        private static void Cigarette(CigaretteUI c, NavSection sec, string kp)
        {
            Part(sec, kp + "cig:lettering", "cig", First(c.letterings), "insp_cig_lettering_none");
            // The box is always drawn (boxes[0]); a colour variant is a tint drawn over it (boxes[1..]).
            GameObject tint = null;
            for (int i = 1; c.boxes != null && i < c.boxes.Count; i++)
                if (Shown(c.boxes[i])) { tint = c.boxes[i]; break; }
            GameObject box = tint ?? (c.boxes != null && c.boxes.Count > 0 ? c.boxes[0] : null);
            Part(sec, kp + "cig:colour", "cig", box, "insp_cig_box_ok");
            Part(sec, kp + "cig:seal", "cig", First(c.seals), "insp_cig_seal_none");
            Part(sec, kp + "cig:logo", "cig", First(c.logos), "insp_cig_logo_none");
        }

        private static void Stamp(StampUI s, NavSection sec, string kp)
        {
            Part(sec, kp + "stamp:lettering", "stamp", First(s.letterings), "insp_stamp_lettering_none");
            Part(sec, kp + "stamp:logo", "stamp", First(s.logos), "insp_stamp_logo_none");
            Part(sec, kp + "stamp:seal", "stamp", First(s.seals), "insp_stamp_seal_none");
            var amount = s.amount;
            sec.Add(new NavItem
            {
                Key = kp + "stamp:value",
                Label = () => Loc.T("insp_stamp_value", Blank(amount != null ? TextClean.Clean(amount.text) : "")),
                IsText = true,
                Target = amount != null ? amount.gameObject : null,
            });
            Part(sec, kp + "stamp:chip", "stamp", First(s.chips), "insp_stamp_chip_none");
        }

        private static void Injector(InjectorUI j, NavSection sec, string kp)
        {
            Part(sec, kp + "inj:indicator", "inj", First(j.display), "insp_inj_indicator_none");
            SpelledText(sec, kp + "inj:company", "insp_inj_company", j.companyTMP);
            SpelledText(sec, kp + "inj:product", "insp_inj_product", j.modelTMP);
            var serial = j.serialTMP;
            sec.Add(new NavItem
            {
                Key = kp + "inj:serial",
                Label = () =>
                {
                    string raw = serial != null ? TextClean.Clean(serial.text) : "";
                    if (string.IsNullOrEmpty(raw)) return Loc.T("insp_inj_serial_blank");
                    int digits = 0;
                    foreach (char ch in raw) if (char.IsDigit(ch)) digits++;
                    return Loc.T("insp_inj_serial", Spell(raw), digits);
                },
                IsText = true,
                Target = serial != null ? serial.gameObject : null,
            });
            // The body is one picture: the plain body, a coloured one, or a damaged one. The topmost drawn one is what is seen.
            GameObject body = null;
            var holder = j.body != null ? j.body.transform.parent : null;
            if (holder != null)
                for (int i = holder.childCount - 1; i >= 0; i--)
                {
                    var g = holder.GetChild(i).gameObject;
                    if (Shown(g) && g.GetComponent<Image>() != null) { body = g; break; }
                }
            Part(sec, kp + "inj:body", "inj", body, "insp_inj_body_none");
        }

        private static void Ribwich(RibwichUI r, NavSection sec, string kp)
        {
            bool dbl = Shown(r.meatDouble);
            Part(sec, kp + "rib:wrap", "rib", First(r.wrap), "insp_rib_wrap_none");
            var barcode = r.barcode;
            var barcodeTmp = r.barcodeTMP;
            sec.Add(new NavItem
            {
                Key = kp + "rib:date",
                Label = () => Shown(barcode) && barcodeTmp != null ? Loc.T("insp_rib_date", Blank(DateText(barcodeTmp.text))) : Loc.T("insp_rib_date_none"),
                IsText = true,
            });
            var facility = r.facility;
            var facilityTmp = r.facilityTMP;
            sec.Add(new NavItem
            {
                Key = kp + "rib:facility",
                Label = () => Shown(facility) && facilityTmp != null ? Loc.T("insp_rib_facility", Blank(TextClean.Clean(facilityTmp.text))) : Loc.T("insp_rib_facility_none"),
                IsText = true,
            });
            // With two patties the game draws one picture (DoubleMeat) that has its own plain bun and one row of pickles.
            if (dbl)
            {
                sec.Add(new NavItem { Key = kp + "rib:bun", Label = () => Loc.T("insp_rib_top_bun_normal"), IsText = true });
                sec.Add(new NavItem { Key = kp + "rib:pickles", Label = () => Loc.T("insp_rib_pickles"), IsText = true });
                Part(sec, kp + "rib:meat", "rib", r.meatDouble, "insp_rib_meat_none");
            }
            else
            {
                Part(sec, kp + "rib:bun", "rib", First(r.topBun), "insp_rib_top_bun_none");
                Part(sec, kp + "rib:pickles", "rib", First(r.pickles), "insp_rib_pickles_none");
                Part(sec, kp + "rib:meat", "rib", Shown(r.meatNormal) ? r.meatNormal : null, "insp_rib_meat_none");
            }
            Part(sec, kp + "rib:davre", "rib", First(r.davreLogo), "insp_rib_davre_none");
            Part(sec, kp + "rib:ribwich", "rib", First(r.ribwichLogo), "insp_rib_ribwich_none");
        }

        private static void Hand(AppHandUI h, NavSection sec, string kp)
        {
            Part(sec, kp + "hand:hand", "hand", First(h.steelHands, h.carbonHands, h.goldHands), "insp_hand_none");
            Part(sec, kp + "hand:interface", "hand",
                First(h.steelFullInterfaces, h.steelSymbolInterfaces, h.carbonFullInterfaces, h.carbonSymbolInterfaces, h.goldFullInterfaces, h.goldSymbolInterfaces),
                "insp_hand_interface_none");
            var addons = All(h.steelAddons, h.carbonAddons, h.goldAddons);
            sec.Add(new NavItem
            {
                Key = kp + "hand:addons",
                Label = () =>
                {
                    if (addons.Count == 0) return Loc.T("insp_hand_addons_none");
                    var parts = new List<string>();
                    foreach (var a in addons) parts.Add(Describe("hand", a));
                    return string.Join("; ", parts);
                },
                IsText = true,
            });
        }

        private static void Fuel(FuelUI f, NavSection sec, string kp)
        {
            Part(sec, kp + "fuel:colour", "fuel", First(Values(f.color)), "insp_fuel_color_none");
            var casing = All(Values(f.condition));
            sec.Add(new NavItem
            {
                Key = kp + "fuel:casing",
                Label = () =>
                {
                    if (casing.Count == 0) return Loc.T("insp_fuel_casing_plain");
                    var parts = new List<string>();
                    foreach (var c in casing) parts.Add(Describe("fuel", c));
                    return string.Join("; ", parts);
                },
                IsText = true,
            });
            Part(sec, kp + "fuel:seal", "fuel", First(Values(f.seal)), "insp_fuel_seal_none");
        }

        private static void Berry(InsBerryUI b, NavSection sec, string kp)
        {
            Part(sec, kp + "berry", "berry", First(new List<GameObject> { b.normal, b.under1, b.under2, b.over1, b.mold, b.small }), "insp_berry_none");
        }

        // ---------------------------------------------------------------- parts

        private static void Part(NavSection sec, string key, string view, GameObject go, string noneKey)
        {
            sec.Add(new NavItem
            {
                Key = key,
                Label = () => Shown(go) ? Describe(view, go) : Loc.T(noneKey),
                IsText = true,
                Target = go,
            });
        }

        /// <summary>A printed text on the item (injector label): the text, spelled out letter by letter (misspellings are the tell).</summary>
        private static void SpelledText(NavSection sec, string key, string langKey, TMP_Text tmp)
        {
            sec.Add(new NavItem
            {
                Key = key,
                Label = () =>
                {
                    string raw = tmp != null && UiWalk.Visible(tmp.gameObject) ? TextClean.Clean(tmp.text) : "";
                    if (string.IsNullOrEmpty(raw)) return Loc.T(langKey, Loc.T("insp_text_blank"));
                    return Loc.T(langKey, raw) + ", " + Loc.T("insp_spelled", Spell(raw));
                },
                IsText = true,
                Target = tmp != null ? tmp.gameObject : null,
            });
        }

        /// <summary>The words for the picture this object draws: Lang "insp_&lt;view&gt;_&lt;sprite name&gt;[_upside_down|_mirrored|_flipped]".</summary>
        public static string Describe(string view, GameObject go)
        {
            if (go == null) return "";
            var img = go.GetComponent<Image>();
            string orient = Orientation(go);
            if (img != null && img.sprite != null)
            {
                string k = "insp_" + view + "_" + Norm(img.sprite.name) + orient;
                if (Loc.Has(k)) return Loc.T(k);
            }
            // Pictures without a sprite of their own (colour tints) are named by their object.
            string alt = "insp_" + view + "_" + Norm(go.name) + orient;
            if (Loc.Has(alt)) return Loc.T(alt);
            RateLimited.Warn("insp:" + alt, "No inspection description for " + (img != null && img.sprite != null ? img.sprite.name : go.name) + orient + " (" + view + ")");
            return Loc.T("insp_undescribed");
        }

        /// <summary>
        /// A handbook's example picture (the cigarette, stamp and injector guides, the colour card, the logo checker, and
        /// the pictures of the multi-page guides, which reuse the tray's sprites): its description in the tray's words,
        /// or null when it is decoration. For the paper reader: call it on each visible Image of a guide page.
        /// </summary>
        public static string GuideImageText(GameObject go)
        {
            if (go == null) return null;
            var img = go.GetComponent<Image>();
            if (img == null || img.sprite == null) return null;
            string n = Norm(img.sprite.name) + Orientation(go);
            if (Loc.Has("insguide_" + n)) return Loc.T("insguide_" + n);
            foreach (var v in GuideViews)
                if (Loc.Has("insp_" + v + "_" + n)) return Loc.T("insp_" + v + "_" + n);
            return null;
        }

        private static readonly string[] GuideViews = { "hand", "fuel", "rib", "inj", "berry", "stamp", "cig" };

        private static readonly Regex NonWord = new Regex("[^a-z0-9]+");

        /// <summary>Sprite or object name as a Lang key part: lower case, every other character run becomes one underscore.</summary>
        public static string Norm(string s) => string.IsNullOrEmpty(s) ? "" : NonWord.Replace(s.ToLowerInvariant(), "_").Trim('_');

        /// <summary>How the picture is turned (the game reuses a sprite upside down for one cigarette logo).</summary>
        private static string Orientation(GameObject go)
        {
            var t = go.transform;
            string s = "";
            if (t.localScale.x < 0f) s += "_mirrored";
            if (t.localScale.y < 0f) s += "_flipped";
            if (Mathf.Abs(Mathf.DeltaAngle(t.localEulerAngles.z, 180f)) < 45f) s += "_upside_down";
            return s;
        }

        private static bool Shown(GameObject g) => g != null && g.activeInHierarchy;

        private static GameObject First(params IEnumerable<GameObject>[] lists)
        {
            foreach (var l in lists)
            {
                if (l == null) continue;
                foreach (var g in l) if (Shown(g)) return g;
            }
            return null;
        }

        private static List<GameObject> All(params IEnumerable<GameObject>[] lists)
        {
            var res = new List<GameObject>();
            foreach (var l in lists)
            {
                if (l == null) continue;
                foreach (var g in l) if (Shown(g) && !res.Contains(g)) res.Add(g);
            }
            return res;
        }

        private static List<GameObject> Values(List<FuelUI.StringGameObjectPair> pairs)
        {
            var res = new List<GameObject>();
            if (pairs != null) foreach (var p in pairs) if (p != null && p.Value != null) res.Add(p.Value);
            return res;
        }

        private static string Blank(string s) => string.IsNullOrEmpty(s) ? Loc.T("insp_text_blank") : s;

        /// <summary>Letters one by one, words separated by commas, so the synthesizer cannot smooth a misspelling.</summary>
        public static string Spell(string s)
        {
            var sb = new StringBuilder();
            foreach (var word in s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (sb.Length > 0) sb.Append(", ");
                for (int i = 0; i < word.Length; i++)
                {
                    if (i > 0) sb.Append(' ');
                    sb.Append(word[i]);
                }
            }
            return sb.ToString();
        }

        /// <summary>The Ribwich date sticker prints "month/" over "year": read it as month/year.</summary>
        private static string DateText(string raw)
        {
            string s = TextClean.Strip(raw ?? "");
            if (string.IsNullOrEmpty(s)) return "";
            s = Regex.Replace(s, "\\s+", " ").Trim();
            return Regex.Replace(s, "/\\s+", "/");
        }

        // ---------------------------------------------------------------- claim and counterfeit check

        private static string Category(GameItem it)
        {
            if (it.IsTag("CIGARETTE_TAG")) return "CATEGORY_GENUINE_CIGARETTE";
            if (it.IsTag("FOOD_STAMP_TAG")) return "CATEGORY_GENUINE_STAMP";
            if (it.IsTag("INS_INJECTOR_TAG")) return "CATEGORY_GENUINE_INJECTOR";
            return null;
        }

        /// <summary>The condition the tablet shows (the seller's claim until exposed), as the game's own text.</summary>
        private static string Claim(GameItem it)
        {
            try
            {
                string cat = Category(it);
                if (cat == null) return null;
                var f = it.FindItemFeatureByCategory(cat);
                var c = f != null ? f.GetCurrentItemCondition() : null;
                string s = c != null ? TextClean.Clean(c.display) : null;
                return string.IsNullOrEmpty(s) ? null : s;
            }
            catch { return null; }
        }

        private static void Check(InspectionUIManager ins, GameItem it, NavSection sec, string kp)
        {
            if (Category(it) == null) return; // hands, ribwiches, plasma, berries: no counterfeit check in the tray
            if (ins.confrontPanel == null || !ins.confrontPanel.activeInHierarchy)
            {
                string why = NoCheckReason(it);
                if (why != null) sec.Add(new NavItem { Key = kp + "nocheck", Label = () => why, IsText = true });
                return;
            }

            var title = ins.confrontTitleTMP;
            if (title != null)
                sec.Add(new NavItem
                {
                    Key = kp + "check",
                    Label = () => UiWalk.Read(title),
                    Details = () => UiWalk.LinkTexts(title.gameObject),
                    IsText = true,
                    Target = title.gameObject,
                });

            var toggles = Toggles(ins);
            int shown = 0;
            foreach (var t in toggles) if (t != null && t.gameObject.activeInHierarchy) shown++;
            bool genuineOnly = shown == 1; // the seller says it is not genuine: one box, "Genuine"
            for (int i = 0; i < toggles.Length; i++)
            {
                var t = toggles[i];
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                sec.Add(new NavItem
                {
                    Key = kp + "issue:" + (i + 1),
                    Label = () =>
                    {
                        string l = IssueName(t) + ", " + Loc.T("role_checkbox") + ", " + Loc.T(t.isOn ? "state_checked" : "state_unchecked");
                        if (!t.interactable) l += ", " + Loc.T("state_unavailable");
                        return l;
                    },
                    Details = () =>
                    {
                        var d = new List<string>();
                        if (genuineOnly) d.Add(Loc.T("insp_issue_genuine"));
                        else d.Add(Loc.T(t.group != null && t.group.isActiveAndEnabled ? "insp_issue_one" : "insp_issue_last"));
                        return d;
                    },
                    Activate = () =>
                    {
                        if (!t.interactable) { SpeechOut.Focus(Loc.T("state_unavailable")); return; }
                        // Through the property, like a click: the toggle group clears the other boxes.
                        t.isOn = !t.isOn;
                    },
                    Target = t.gameObject,
                });
            }

            sec.Add(new NavItem
            {
                Key = kp + "confront",
                Label = () =>
                {
                    string with = CountedIssue(ins);
                    // The button's own text ("Confront"), else the mod's word for it.
                    var btn = ins.confrontPanel.GetComponentInChildren<Button>(false);
                    string name = btn != null ? UiWalk.TextOf(btn.gameObject, 2) : null;
                    if (string.IsNullOrEmpty(name)) name = Loc.T("insp_confront");
                    return name + ", " + Loc.T("role_button") + ", " + (with != null ? Loc.T("insp_confront_with", with) : Loc.T("insp_confront_needs"));
                },
                Details = () => new List<string> { Loc.T(genuineOnly ? "insp_confront_hint_claim" : "insp_confront_hint") },
                Activate = () => Confront(ins),
                Target = ins.confrontPanel,
            });
        }

        private static Toggle[] Toggles(InspectionUIManager ins) => new[] { ins.toggle1, ins.toggle2, ins.toggle3, ins.toggle4, ins.toggle5 };

        /// <summary>The issue's name as the game wrote it on the checkbox (its second child, InspectionUIManager.Start).</summary>
        private static string IssueName(Toggle t)
        {
            try
            {
                var tmp = t.transform.childCount > 1 ? t.transform.GetChild(1).GetComponent<TMP_Text>() : null;
                string s = tmp != null ? UiWalk.Read(tmp) : "";
                return string.IsNullOrEmpty(s) ? UiWalk.LabelNear(t.gameObject) : s;
            }
            catch { return ""; }
        }

        /// <summary>The issue Confront will use: the game takes the last ticked box in order 1 to 5 (OnCigaretteConfront and the others).</summary>
        private static string CountedIssue(InspectionUIManager ins)
        {
            string last = null;
            foreach (var t in Toggles(ins))
                if (t != null && t.gameObject.activeInHierarchy && t.isOn) last = IssueName(t);
            return last;
        }

        private static string NoCheckReason(GameItem it)
        {
            try
            {
                if (GeneralHelper.IsItemOwned(it)) return Loc.T("insp_nocheck_owned");
                if (it.IsTag("ALREADY_CONFRONTED_TAG")) return Loc.T("insp_nocheck_done");
                if (InspectionUIManager.IsConfrontLocked()) return Loc.T("insp_nocheck_locked");
                if (it.IsTag("INS_INJECTOR_TAG")) return Loc.T("insp_nocheck_claim");
            }
            catch { }
            return null;
        }

        /// <summary>The game's OnConfront returns silently on each of these; say which one.</summary>
        private static void Confront(InspectionUIManager ins)
        {
            if (InspectionUIManager.IsConfrontLocked()) { SpeechOut.Focus(Loc.T("insp_confront_locked")); return; }
            if (PlayerStore.Instance == null || PlayerStore.Instance.currentClientInstance == null) { SpeechOut.Focus(Loc.T("insp_confront_noclient")); return; }
            if (!ins.IsAtLeastOneIssueSelected()) { SpeechOut.Focus(Loc.T("insp_confront_none")); return; }
            ins.OnConfront(); // what the Confront button calls: the customer answers in the dialogue
        }

        // ---------------------------------------------------------------- hooks

        private static bool _wasOpen;
        private static GameItem _pending;

        /// <summary>A confront of this item is being resolved: its result line says the final price.</summary>
        internal static bool Confronting(GameItem it) => Pending(it);
        private static float _pendingAt;

        private static void InspectPre(InspectionUIManager __instance)
        {
            try { _wasOpen = __instance.panel != null && __instance.panel.activeSelf; }
            catch { _wasOpen = false; }
        }

        /// <summary>Inspecting another item while the tray is open reuses it silently: read the new item.</summary>
        private static void InspectPost(InspectionUIManager __instance)
        {
            try { if (_wasOpen) Refocus(__instance.panel); }
            catch (Exception ex) { RateLimited.Warn("insp:open", "Inspection refocus failed: " + ex.Message); }
        }

        private static void ConfrontPre(InspectionUIManager __instance)
        {
            try
            {
                _pending = __instance.currentInspectingItem;
                _pendingAt = Time.unscaledTime;
            }
            catch { }
        }

        private static bool Pending(GameItem it) => _pending != null && (it == null || it == _pending) && Time.unscaledTime - _pendingAt < 180f;

        /// <summary>InspectableHelper.OnConfrontSuccess: the claim was exposed (or the seller thanked you), a 15% discount feature was added.</summary>
        private static void SuccessPost(GameItem __0)
        {
            try
            {
                if (!Pending(__0)) return;
                var it = _pending;
                _pending = null;
                // The talk path exposes the feature after this call: read the price once everything has settled.
                Later.Run(0.3f, () =>
                {
                    try { SpeechOut.Event(Loc.T("insp_result_success", Items.Name(it), it.GetNegociatedValue())); }
                    catch (Exception ex) { RateLimited.Warn("insp:ok", "Confront result failed: " + ex.Message); }
                });
            }
            catch (Exception ex) { RateLimited.Warn("insp:ok", "Confront result failed: " + ex.Message); }
        }

        /// <summary>InspectionUIManager.OnConfrontFailed: -2 reputation with the client's faction and the fail sound.</summary>
        private static void FailedPost()
        {
            try
            {
                if (!Pending(null)) return;
                _pending = null;
                string fac = Faction();
                SpeechOut.Event(fac != null ? Loc.T("insp_result_failed", fac) : Loc.T("insp_result_failed_nofaction"));
            }
            catch (Exception ex) { RateLimited.Warn("insp:fail", "Confront result failed: " + ex.Message); }
        }

        /// <summary>The faction OnConfrontFailed takes the reputation from (the client's, else the lower level).</summary>
        private static string Faction()
        {
            string id = null;
            var ci = PlayerStore.Instance != null ? PlayerStore.Instance.currentClientInstance : null;
            var bp = ci != null ? ci.GetClientBlueprint() : null;
            if (bp != null) id = bp.clientFaction;
            var rep = !string.IsNullOrEmpty(id) ? StoreReputation.GetStoreReputation(id) : null;
            if (rep == null) rep = StoreReputation.GetStoreReputation("FACTION_LOWER_LEVEL");
            string s = rep != null ? TextClean.Clean(rep.factionDisplay) : null;
            return string.IsNullOrEmpty(s) ? null : s;
        }

        /// <summary>
        /// A panel that was already open got new content (a second item inspected, a second document opened): its
        /// section keeps its key, so focus it again once the navigator has rebuilt it, which reads it from the top.
        /// </summary>
        internal static void Refocus(GameObject panel)
        {
            if (panel == null) return;
            Navigator.RefreshSoon(0.05f);
            Later.Run(0.3f, () =>
            {
                try
                {
                    if (panel == null || !panel.activeInHierarchy) return;
                    // The key Panels gave this panel's section (a scene panel or a CustomUI window).
                    string key = null;
                    foreach (var o in Panels.All())
                        if (ReferenceEquals(o.Target, panel)) { key = o.Key; break; }
                    if (key != null) Navigator.FocusSection(key);
                }
                catch (Exception ex) { RateLimited.Warn("refocus", "Refocus failed: " + ex.Message); }
            }, "refocus:" + panel.GetInstanceID());
        }
    }
}
