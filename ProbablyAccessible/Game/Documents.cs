using System.Linq;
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
    /// Paper documents: each closes through its manager (sounds, cleanup, the tutorial's steps); multi-page guides have
    /// a page item that Left and Right turn; the newspaper gives each article's price effects (the paper prints none,
    /// the calendar does); the notebook lists what has been found about the item on your side of the counter, each
    /// entry ready to be pointed out; the wanted list is titled as such.
    /// </summary>
    internal static class Documents
    {
        public static void Install()
        {
            Panels.Closers.Add(go =>
            {
                // The dialogue settings panel: closing through its manager re-applies the typewriter speed.
                var dm = DialogSettingUIManager.Instance;
                if (dm == null || dm.optionPanel == null || go != dm.optionPanel) return false;
                dm.CloseUI();
                return true;
            });
            Panels.Closers.Add(Close);
            Panels.Titlers.Add(Title);
            Panels.Readers.Add(ReadCard);
            Panels.Readers.Add(ReadAugGuide);
            Panels.Readers.Add(ReadMultiPage);
            Panels.Readers.Add(ReadNews);
            Panels.Readers.Add(ReadNotebook);
            Panels.Readers.Add(ReadGuide);
        }

        // ---------------------------------------------------------------- handbooks with example pictures

        /// <summary>The one-page guides whose example pictures carry the information: cigarettes, stamps, injectors,
        /// the colour card and the logo checker.</summary>
        private static bool IsGuide(GameObject go)
        {
            var p = P;
            if (p != null && (go == p.cigaretteGuidePanel || go == p.foodStampGuidePanel || go == p.injectorGuidePanel || go == p.cigaretteColorPanel)) return true;
            return RepublicLogoUIManager.Instance != null && go == RepublicLogoUIManager.Instance.panel;
        }

        private static bool ReadGuide(GameObject go, NavSection sec)
        {
            if (!IsGuide(go)) return false;
            string kp = sec.Key + "/";
            GuideWalk(go, sec, kp);
            foreach (var b in go.GetComponentsInChildren<Button>(false))
                if (b.name.Contains("Close")) sec.Add(UiWalk.ButtonItem(b, kp, () => Loc.T("ui_close")));
            return true;
        }

        /// <summary>
        /// A guide page in reading order: its texts, and each example picture described in the inspection tray's words,
        /// joined with the caption printed under it ("Genuine: ..."). A page that embeds a whole picture view (the
        /// Ribwich guide) gets the tray's part list instead of its separate images.
        /// </summary>
        internal static void GuideWalk(GameObject root, NavSection sec, string kp)
        {
            int n = 0;
            string pending = null;
            Transform pendingParent = null;
            void Flush() { if (pending != null) { string t = pending; sec.Add(new NavItem { Key = kp + "g" + (n++), Label = () => t, IsText = true }); pending = null; } }
            void AddText(string t) { sec.Add(new NavItem { Key = kp + "g" + (n++), Label = () => t, IsText = true }); }
            void Walk(Transform t)
            {
                if (!t.gameObject.activeInHierarchy) return;
                if (t.GetComponent<Button>() != null) return; // Close and page buttons are separate items
                bool view = t.GetComponent<RibwichUI>() != null || t.GetComponent<CigaretteUI>() != null || t.GetComponent<StampUI>() != null
                    || t.GetComponent<InjectorUI>() != null || t.GetComponent<AppHandUI>() != null || t.GetComponent<FuelUI>() != null || t.GetComponent<InsBerryUI>() != null;
                if (view)
                {
                    Flush();
                    foreach (var l in InspectionPanel.DescribeView(t.gameObject)) AddText(l);
                    return;
                }
                var tmp = t.GetComponent<TMP_Text>();
                if (tmp != null)
                {
                    string txt = UiWalk.Read(tmp);
                    if (!string.IsNullOrEmpty(txt))
                    {
                        // The caption printed with a picture sits beside it (same parent); any other text is not its caption.
                        if (pending != null && t.parent == pendingParent) { AddText(txt + ": " + pending); pending = null; }
                        else { Flush(); AddText(txt); }
                    }
                }
                else
                {
                    string pic = InspectionPanel.GuideImageText(t.gameObject);
                    if (pic != null) { Flush(); pending = pic; pendingParent = t.parent; }
                }
                for (int i = 0; i < t.childCount; i++) Walk(t.GetChild(i));
            }
            Walk(root.transform);
            Flush();
        }

        private static PaperUIManager P => PaperUIManager.Instance;

        private static string Title(GameObject go)
        {
            try
            {
                if (P != null && go == P.wantedPanel) return Loc.T("panel_wanted");
                if (MultiPageUIManager.Instance != null && go == MultiPageUIManager.Instance.panel) return GuideName();
                if (NewsUIManager.Instance != null && go == NewsUIManager.Instance.uiGameObject) return Loc.T("panel_newspaper");
                if (NotebookUIManager.Instance != null && go == NotebookUIManager.Instance.panelObject) return Loc.T("panel_notebook");
            }
            catch { }
            return null;
        }

        private static bool Close(GameObject go)
        {
            var p = P;
            if (p != null)
            {
                var map = new (GameObject, Action)[]
                {
                    (p.panel, p.CloseUI), (p.contractPanel, p.CloseContract), (p.deedPanel, p.CloseDeed),
                    (p.slipPanel, p.CloseSlipUI), (p.generalSlipPanel, p.CloseGeneralSlipUI), (p.JoeWildBusinessCard, p.ToggleJoeCard),
                    (p.cigaretteGuidePanel, p.CloseCigaretteGuide), (p.foodStampGuidePanel, p.CloseStampGuide),
                    (p.injectorGuidePanel, p.CloseInjectorGuide), (p.wantedPanel, p.CloseWantedPaper), (p.secCardPanel, p.CloseSecCard),
                    (p.cigaretteColorPanel, p.CloseCigaretteColor), (p.codeBookPanel, p.CloseCodeBook), (p.cardBrewer, p.CloseBrewerCard),
                    (p.cardMining, p.CloseMiningCard), (p.cardChem, p.CloseChemCard), (p.cardPharma, p.ClosePharmaCard),
                    (p.cardRev, () => p.CloseCard("card_rev")), (p.secSlip, () => p.CloseCard("sec_slip")),
                    (p.lotteryInfo, p.CloseLotteryInfo), (p.augIdGuide, p.CloseAugIdGuide),
                };
                foreach (var (g, a) in map) if (g != null && g == go) { a(); return true; }
            }
            if (HandnoteUIManager.Instance != null && go == HandnoteUIManager.Instance.panel) { HandnoteUIManager.Instance.ClosePanel(); return true; }
            if (MultiPageUIManager.Instance != null && go == MultiPageUIManager.Instance.panel) { MultiPageUIManager.Instance.CloseUI(); return true; }
            if (NewsUIManager.Instance != null && go == NewsUIManager.Instance.uiGameObject) { NewsUIManager.Instance.CloseUI(); return true; }
            if (NotebookUIManager.Instance != null && go == NotebookUIManager.Instance.panelObject) { NotebookUIManager.Instance.CloseUI(); return true; }
            if (RepublicLogoUIManager.Instance != null && go == RepublicLogoUIManager.Instance.panel) { RepublicLogoUIManager.Instance.ClosePanel(); return true; }
            if (RecordUIManager.Instance != null && go == RecordUIManager.Instance.UIPanel) { RecordUIManager.Instance.CloseUI(); return true; }
            return false;
        }

        // ---------------------------------------------------------------- multi-page guides

        /// <summary>The book's name as the game's item has it (MiscItemDirectory: which item opens which book).</summary>
        private static string GuideName()
        {
            var m = MultiPageUIManager.Instance;
            try
            {
                switch (m.currentBookIndex)
                {
                    case 0: return TextClean.Clean(LocHelper.GetLocalizedItem("item_fuel_guide_name"));
                    case 1: return TextClean.Clean(LocHelper.GetLocalizedItem("item_water_guide_name"));
                    case 2: return TextClean.Clean(LocHelper.GetLocalizedItem("item_hydroponic_guide_name"));
                    case 3: return TextClean.Clean(LocHelper.GetLocalizedItem("item_chemistry_guide_name"));
                    case 4: return TextClean.Clean(LocHelper.GetLocalizedItem("item_ribwich_guide_name"));
                    case 5: return TextClean.Clean(LocHelper.GetLocalizedItem("item_ingot_book_name"));
                    case 6: return TextClean.Clean(LocHelper.GetLocalizedUI("book_hand_name"));
                    case 7: return TextClean.Clean(LocHelper.GetLocalizedItem("item_wine_book_name"));
                    case 8: return TextClean.Clean(LocHelper.GetLocalizedOrDefault("Item", "item_chemistry_guide_adv_name", "Advanced Chemistry Manual"));
                }
            }
            catch { }
            return Loc.T("panel_guide");
        }

        /// <summary>The Augmented Identification Guide: its texts, with the example picture described right after the
        /// "Visual Features" heading (the three labels point at spots on the face).</summary>
        private static bool ReadAugGuide(GameObject go, NavSection sec)
        {
            var pm = PaperUIManager.Instance;
            if (pm == null || go == null || go != pm.augIdGuide) return false;
            string kp = "augguide:";
            var tmp = new NavSection("tmp", () => "");
            UiWalk.Collect(go, tmp, true, null, kp);
            bool added = false;
            var texts = new List<NavItem>();
            foreach (var x in tmp.Items) if (x.IsText) texts.Add(x);
            for (int i = 0; i < texts.Count; i++)
            {
                sec.Add(texts[i]);
                // After the first heading of the picture's box ("Visual Features").
                if (!added && i == 2) { sec.Add(new NavItem { Key = kp + "picture", Label = () => Loc.T("augguide_picture"), IsText = true }); added = true; }
            }
            if (!added) sec.Add(new NavItem { Key = kp + "picture", Label = () => Loc.T("augguide_picture"), IsText = true });
            foreach (var x in tmp.Items) if (!x.IsText) sec.Add(x);
            return true;
        }

        /// <summary>Business cards: the phone number is drawn into the card's picture, not written as text. The number
        /// each card shows is the contact's number in the game's phone book (StorePhoneClient.InitPhoneClientDict).</summary>
        private static bool ReadCard(GameObject go, NavSection sec)
        {
            var pm = PaperUIManager.Instance;
            if (pm == null || go == null) return false;
            long number;
            if (go == pm.JoeWildBusinessCard) number = 8376;
            else if (go == pm.cardBrewer) number = 8815;
            else if (go == pm.cardMining) number = 56371;
            else if (go == pm.cardPharma) number = 4615;
            else if (go == pm.cardChem) number = 3319;
            else if (go == pm.cardRev) number = 51189;
            else return false;
            string kp = "card:" + go.GetInstanceID() + ":";
            var tmp = new NavSection("tmp", () => "");
            UiWalk.Collect(go, tmp, true, null, kp);
            string digits = string.Join(" ", number.ToString().Select(c => c.ToString()).ToArray());
            // The card's own words, then the number, then its Close button.
            foreach (var x in tmp.Items) if (x.IsText) sec.Add(x);
            sec.Add(new NavItem { Key = kp + "number", Label = () => Loc.T("card_number", digits), IsText = true });
            foreach (var x in tmp.Items) if (!x.IsText) sec.Add(x);
            return true;
        }


        private static bool ReadMultiPage(GameObject go, NavSection sec)
        {
            var m = MultiPageUIManager.Instance;
            if (m == null || go != m.panel) return false;
            string kp = sec.Key + "/";
            var book = m.currentBookIndex >= 0 && m.currentBookIndex < m.books.Count ? m.books[m.currentBookIndex] : null;
            if (book == null) return false;
            int total = book.transform.childCount;
            sec.Add(new NavItem
            {
                Key = kp + "page",
                Label = () => Loc.T("doc_page", m.currentPage + 1, book.transform.childCount),
                Details = () => new List<string> { Loc.T("doc_page_hint") },
                AdjustSpeaks = true,
                Adjust = dir =>
                {
                    int before = m.currentPage;
                    if (dir < 0) m.FlipLeftClicked(); else m.FlipRightClicked();
                    if (m.currentPage == before) { SpeechOut.Focus(Loc.T(dir < 0 ? "doc_first_page" : "doc_last_page")); return true; }
                    // Read the new page's first line after the page number.
                    Later.Run(0.05f, () =>
                    {
                        var page = book.transform.GetChild(m.currentPage);
                        var first = page.GetComponentInChildren<TMP_Text>(false);
                        SpeechOut.Focus(Loc.T("doc_page", m.currentPage + 1, book.transform.childCount) + (first != null ? ". " + UiWalk.Read(first) : ""));
                    });
                    return true;
                },
                IsText = true,
            });
            if (m.currentPage < total)
            {
                var page = book.transform.GetChild(m.currentPage).gameObject;
                GuideWalk(page, sec, kp + "p" + m.currentPage + "/");
            }
            foreach (var b in go.GetComponentsInChildren<Button>(false))
                if (b.name.Contains("Close")) sec.Add(UiWalk.ButtonItem(b, kp, () => Loc.T("ui_close")));
            return true;
        }

        // ---------------------------------------------------------------- newspaper

        private static bool ReadNews(GameObject go, NavSection sec)
        {
            var m = NewsUIManager.Instance;
            if (m == null || go != m.uiGameObject) return false;
            string kp = sec.Key + "/";
            var els = m.activeLayoutElements;
            int i = 0;
            if (els != null)
                foreach (var e in els)
                {
                    if (e == null || !e.gameObject.activeInHierarchy) continue;
                    var el = e;
                    sec.Add(new NavItem
                    {
                        Key = kp + "art" + (i++),
                        Label = () => UiWalk.Read(el.title) + ". " + UiWalk.Read(el.textContent),
                        Details = () =>
                        {
                            var d = new List<string>();
                            var ev = el.savedStoreEvent;
                            if (ev == null) return d;
                            string fx = ev.GetEventPriceEffect();
                            var lines = TextClean.Lines(fx);
                            if (lines.Count > 0) { d.Add(Loc.T("news_effects")); d.AddRange(lines); }
                            else d.Add(Loc.T("news_no_effects"));
                            return d;
                        },
                        IsText = true,
                    });
                }
            if (i == 0) UiWalk.Collect(go, sec, true, null, kp + "all");
            foreach (var b in go.GetComponentsInChildren<Button>(false))
                if (b.name.Contains("Close")) sec.Add(UiWalk.ButtonItem(b, kp, () => Loc.T("ui_close")));
            return true;
        }

        // ---------------------------------------------------------------- notebook

        private static bool ReadNotebook(GameObject go, NavSection sec)
        {
            var m = NotebookUIManager.Instance;
            if (m == null || go != m.panelObject) return false;
            string kp = sec.Key + "/";
            var item = PlayerStore.Instance?.currentNegociatedItem;
            bool any = EmporiumEntry.Instance.backInvinvElement.childItems.Count != 0 && item != null;
            if (!any)
            {
                sec.Add(new NavItem { Key = kp + "empty", Label = () => Loc.T("notebook_empty"), IsText = true });
            }
            else
            {
                sec.Add(new NavItem { Key = kp + "item", Label = () => Loc.T("notebook_item", Items.Name(item)), Details = () => Items.Details(item), IsText = true });
                // The type stamps drawn on the page.
                var types = new List<string>();
                var stamps = new (GameObject, string)[]
                {
                    (m.contrabandType, "CONTRABAND"), (m.medicalType, "MEDICAL"), (m.houseHoldType, "HOUSEHOLD_GOOD"), (m.foodType, "FOOD"),
                    (m.materialType, "MATERIAL"), (m.weaponType, "WEAPON"), (m.waterType, "WATER"),
                };
                foreach (var (g, t) in stamps)
                    if (g != null && g.activeSelf) { try { types.Add(TextClean.Clean(TypeHelper.GetTypeDisplayName(t))); } catch { } }
                if (types.Count > 0) sec.Add(new NavItem { Key = kp + "types", Label = () => Loc.T("notebook_type", string.Join(", ", types)), IsText = true });
                int n = 0;
                foreach (var f in item.itemFeatures)
                {
                    if (f == null || !f.IsFeatureDiscovered()) continue;
                    var feat = f;
                    sec.Add(new NavItem
                    {
                        Key = kp + "f" + item.itemFeatures.IndexOf(f),
                        Label = () =>
                        {
                            string l = TextClean.Clean(feat.GetBaseRealDisplay());
                            if (feat.IsExposed()) l += ", " + Loc.T("notebook_exposed");
                            else if (Items.Pointable(feat)) l += ", " + Loc.T("feat_point_hint");
                            return l;
                        },
                        Details = () =>
                        {
                            var d = new List<string>();
                            if (!feat.GetPublicHidden()) d.Add(Loc.T("notebook_tablet_shows", TextClean.Clean(feat.GetBaseFakeDisplay())));
                            else d.Add(Loc.T("notebook_unclaimed"));
                            return d;
                        },
                        Activate = () =>
                        {
                            if (feat.IsExposed()) { SpeechOut.Focus(Loc.T("notebook_exposed")); return; }
                            Items.PointOut(feat);
                        },
                    });
                    n++;
                }
                if (n == 0) sec.Add(new NavItem { Key = kp + "none", Label = () => Loc.T("notebook_nothing"), IsText = true });
            }
            foreach (var b in go.GetComponentsInChildren<Button>(false))
                if (b.name.Contains("Close")) sec.Add(UiWalk.ButtonItem(b, kp, () => Loc.T("ui_close")));
            return true;
        }
    }
}
