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
    /// The negotiation interface (NegociationUIManager, window "negotiation_tablet") and the bargain panel
    /// (BargainUIManager, "bargain_panel"): the deal itself. Rows are read from the manager's own item list, so each
    /// row carries its item's full readout; totals are read with their meaning (over budget, more than your funds);
    /// bargain buttons say their odds, from the game's own GetBargainTooltip.
    /// </summary>
    internal static class Tablet
    {
        public static void Install()
        {
            Panels.Titlers.Add(go =>
            {
                if (IsNego(go))
                    return PlayerStore.Instance != null && !PlayerStore.Instance.IsClientPresent() ? Loc.T("obj_tablet") : Loc.T("panel_negotiation", ClientName());
                if (IsBargain(go)) return TextClean.Clean(LocHelper.GetLocalizedUI("bargain_ui_title"));
                if (IsEndOfDay(go)) return UiWalk.Read(EndOfDayUIManager.Instance.frame.sectionHeader);
                return null;
            });
            Panels.Readers.Add(ReadNego);
            Panels.Readers.Add(ReadBargain);
            Panels.Readers.Add(ReadEndOfDay);
        }

        private static string ClientName()
        {
            var f = NegociationUIManager.Instance?.frame;
            string n = f != null && f.clientName != null ? TextClean.Clean(f.clientName.text) : null;
            return string.IsNullOrEmpty(n) ? Loc.T("speaker_customer") : n;
        }

        public static bool IsNego(GameObject go)
        {
            var n = NegociationUIManager.Instance;
            return n != null && n.window != null && go == n.window.root;
        }

        public static bool IsBargain(GameObject go)
        {
            var b = BargainUIManager.Instance;
            return b != null && b.window != null && go == b.window.root;
        }

        // ---------------------------------------------------------------- negotiation

        private static float _movedAt = -10f;

        /// <summary>The player just moved an item by key. The tablet opens or changes with the first one: focus stays in
        /// the list they are working in, or the same key pressed again would send that item back.</summary>
        public static void NoteMove() => _movedAt = Time.unscaledTime;

        public static bool JustMoved => Time.unscaledTime - _movedAt < 1.5f;

        /// <summary>Navigator.StayPut: the trade tablet opening because of the player's own move. Says so instead.</summary>
        public static bool StayPut(NavSection sec)
        {
            if (!JustMoved || sec.Key != "panel:" + NegociationUIManager.WINDOW_ID) return false;
            SpeechOut.Focus(Loc.T("nego_open"));
            return true;
        }

        private static bool ReadNego(GameObject go, NavSection sec)
        {
            if (!IsNego(go)) return false;
            var n = NegociationUIManager.Instance;
            var f = n.frame;
            string kp = sec.Key + "/";

            // A confirmation inside the tablet (selling something the client did not ask for...) comes first.
            if (f.confirmRoot != null && f.confirmRoot.activeInHierarchy)
            {
                if (f.confirmText != null) sec.Add(UiWalk.TextItem(f.confirmText, kp + "confirm"));
                UiWalk.Collect(f.confirmButtonHost.gameObject, sec, false, null, kp + "confirm");
            }

            sec.Intro = () => PlayerStore.Instance != null && !PlayerStore.Instance.IsClientPresent() ? Loc.T("hud_no_client")
                : f.sectionHeader != null ? UiWalk.Read(f.sectionHeader) : "";
            // The offer line under the header (wholesale discount, barter offer): an item, so its info tip is in its details.
            if (f.clientSubtitle != null && f.clientSubtitle.gameObject.activeInHierarchy && !string.IsNullOrEmpty(UiWalk.Read(f.clientSubtitle)))
                sec.Add(UiWalk.TextItem(f.clientSubtitle, kp + "sub"));

            InfoLines(f.infoHost, sec, kp);
            // Content that is not an item row (wholesale offer, barter offer, information dealer, gun order requirements).
            // Item rows are read below from listedItems in Buying and Selling; elsewhere (information dealer) the rows
            // are the offer itself and listedItems is empty, so they are read here.
            bool itemRows = n.mode == NegociationUIManager.Mode.Buying || n.mode == NegociationUIManager.Mode.Selling;
            int contentStart = sec.Items.Count;
            if (n.mode == NegociationUIManager.Mode.GunOrder) GunOrderLines(f.content, sec, kp + "g");
            else UiWalk.Collect(f.content.gameObject, sec, true, g => (itemRows && g.GetComponent<TabletListRow>() != null) || g.name == "SelectedRow", kp + "c");
            MergeRepeats(sec, contentStart);

            var listed = n.listedItems;
            foreach (var it in listed)
            {
                if (it == null) continue;
                var item = it;
                sec.Add(new NavItem
                {
                    Key = kp + "row:" + item.GetHashCode(),
                    Target = item,
                    Label = () =>
                    {
                        string l = Items.Name(item) + ", " + RowRight(n, item);
                        int paid = BoughtFor(item);
                        if (paid > 0 && n.mode == NegociationUIManager.Mode.Buying) l += ", " + Loc.T("nego_bought_for", paid);
                        if (StolenHelper.IsStolenItem(item)) l += ", " + Loc.T("item_stolen", StolenHelper.GetFoundChance(item));
                        int c = ContrabandHelper.GetContrabandLevel(item);
                        if (c > 0) l += ", " + Loc.T("item_contraband_" + Mathf.Min(c, 4));
                        if (n.selectedItem == item) l += ", " + Loc.T("state_selected");
                        return l;
                    },
                    Details = () =>
                    {
                        var d = new List<string>();
                        string why = SafeReason(n, item);
                        if (!string.IsNullOrEmpty(why)) d.Add(why);
                        d.AddRange(Items.Details(item));
                        return d;
                    },
                    Activate = () => n.OnRowClick(item),
                    Modified = mod => { Items.QuickMove(item, mod); return true; },
                });
                if (n.selectedItem == item)
                {
                    int fi = 0;
                    foreach (var e in Items.Features(item))
                    {
                        var entry = e;
                        var feat = e.Feature;
                        string fkey = kp + "feat:" + item.GetHashCode() + ":" + (feat != null ? "f" + item.itemFeatures.IndexOf(feat) : "h" + (fi++));
                        if (feat == null || !entry.CanPointOut)
                        {
                            sec.Add(new NavItem { Key = fkey, Label = () => entry.Text, IsText = true });
                            continue;
                        }
                        // Found in the notebook and still claimed: Enter points it out to the customer.
                        sec.Add(new NavItem
                        {
                            Key = fkey,
                            Label = () => entry.Text + ", " + Loc.T("feat_point_hint"),
                            Details = () => new List<string> { Loc.T("feat_point_detail") },
                            Activate = () => Items.PointOut(feat),
                        });
                    }
                }
            }


            FooterLines(f.footer, sec, kp, () => FooterNote(n));
            UiWalk.Collect(f.buttonHost.gameObject, sec, false, null, kp + "btn");
            if (f.bargainButton != null && f.bargainButton.gameObject.activeInHierarchy)
                sec.Add(UiWalk.ButtonItem(f.bargainButton, kp, () =>
                {
                    string t = TextClean.Clean(LocHelper.GetLocalizedUI("bargain_ui_title"));
                    return BargainUIManager.Instance != null && BargainUIManager.Instance.IsOpen ? t + ", " + Loc.T("state_open") : t;
                }));
            if (f.closeButton != null && f.closeButton.gameObject.activeInHierarchy) sec.Add(UiWalk.ButtonItem(f.closeButton, kp, () => Loc.T("ui_close")));
            return true;
        }

        private static string SafeReason(NegociationUIManager n, GameItem item)
        {
            if (n.mode != NegociationUIManager.Mode.Buying) return null;
            try
            {
                var c = PlayerStore.Instance?.currentClientInstance?.GetClientBlueprint();
                if (c == null) return null;
                string r = NegociationUIManager.GetRefusalLabel(c, item);
                if (string.IsNullOrEmpty(r)) return null;
                string why = n.GetNotBuyingReason(item);
                return TextClean.Clean(string.IsNullOrEmpty(why) ? r : r + ": " + why);
            }
            catch { return null; }
        }

        /// <summary>What the row shows on its right: the price, or why the client will not take it.</summary>
        private static string RowRight(NegociationUIManager n, GameItem item)
        {
            // Only a client who buys refuses items (BuildBuying); every other mode lists prices.
            string refusal = null;
            if (n.mode == NegociationUIManager.Mode.Buying)
                try
                {
                    var c = PlayerStore.Instance?.currentClientInstance?.GetClientBlueprint();
                    if (c != null) refusal = NegociationUIManager.GetRefusalLabel(c, item);
                }
                catch { }
            if (!string.IsNullOrEmpty(refusal)) return TextClean.Clean(refusal);
            return Loc.T("credits_amount", item.GetNegociatedValue());
        }

        /// <summary>The footer's red total, said in words.</summary>
        private static string FooterNote(NegociationUIManager n)
        {
            try
            {
                var c = PlayerStore.Instance?.currentClientInstance?.GetClientBlueprint();
                if (c == null) return null;
                if (n.mode == NegociationUIManager.Mode.Buying && c.useClientBudget)
                {
                    long total = 0;
                    foreach (var it in n.GetSellableItem()) total += it.GetNegociatedValue();
                    if (total > c.GetBudget()) return Loc.T("nego_over_budget", total - c.GetBudget());
                }
                if (n.mode == NegociationUIManager.Mode.Selling)
                {
                    long total = 0;
                    foreach (var it in NegociationUIManager.GetNonOwnedBackInvItems()) total += it.GetNegociatedValue();
                    int cash = PlayerStore.Instance.playerCash;
                    if (total > cash) return Loc.T("nego_over_funds", total - cash);
                }
            }
            catch { }
            return null;
        }

        /// <summary>Info rows: a label ("Restrictions", "Interests") followed by its tags, one line each; tag tooltips in details.</summary>
        private static void InfoLines(RectTransform host, NavSection sec, string kp)
        {
            if (host == null || !host.gameObject.activeInHierarchy) return;
            string current = null;
            var tips = new List<string>();
            int n = 0;
            void Flush()
            {
                if (current == null) return;
                string line = current;
                var t = new List<string>(tips);
                sec.Add(new NavItem { Key = kp + "info:" + (n++), Label = () => line, Details = () => t, IsText = true });
                current = null; tips.Clear();
            }
            foreach (Transform child in host)
            {
                if (!child.gameObject.activeInHierarchy) continue;
                if (child.name == "StockPages")
                {
                    // A supplier with more goods than fit on the counter: Prev and Next arrows around "Stock page 1 / 3".
                    Flush();
                    sec.Add(PageItem(kp + "stockpage", child, dir =>
                    {
                        var m = NegociationUIManager.Instance;
                        if (dir < 0) m.OnStockPagePrevClick(); else m.OnStockPageNextClick();
                    }, () => NegociationUIManager.Instance.frame.infoHost, "StockPages"));
                    continue;
                }
                string text = UiWalk.TextOf(child.gameObject, 3);
                if (string.IsNullOrEmpty(text)) continue;
                if (child.name == "InfoLabel") { Flush(); current = text.TrimEnd(':', ' ') + ":"; continue; }
                if (current == null) current = text;
                else current += (current.EndsWith(":") ? " " : ", ") + text;
                string tip = UiWalk.TooltipOf(child.gameObject);
                if (!string.IsNullOrEmpty(tip)) tips.Add(text + ": " + TextClean.Clean(tip));
            }
            Flush();
        }

        private static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) < 0.03f && Mathf.Abs(a.g - b.g) < 0.03f && Mathf.Abs(a.b - b.b) < 0.03f;

        private static readonly System.Text.RegularExpressions.Regex ColourValue =
            new System.Text.RegularExpressions.Regex("<color=#([0-9a-fA-F]{6})>(.*?)</color>");

        /// <summary>Gun order rows: a requirement the gun meets is drawn green, its current value green or red
        /// (NegociationUIManager.GunRequirementRow, CurrentValueSuffix). The colours are said as met / not met.</summary>
        private static void GunOrderLines(RectTransform content, NavSection sec, string kp)
        {
            if (content == null) return;
            string green = ColorUtility.ToHtmlStringRGB(TabletStyle.GREEN), red = ColorUtility.ToHtmlStringRGB(TabletStyle.RED);
            int i = 0;
            foreach (Transform row in content)
            {
                if (!row.gameObject.activeInHierarchy) continue;
                var cb = row.GetComponentInChildren<TabletCheckbox>();
                if (cb != null) { var ci = UiWalk.ControlItem(cb.gameObject, kp + i); if (ci != null) sec.Add(ci); i++; continue; }
                var texts = row.GetComponentsInChildren<TMP_Text>();
                if (texts.Length == 0) continue;
                var r = row;
                int idx = i++;
                sec.Add(new NavItem
                {
                    Key = kp + idx,
                    Label = () =>
                    {
                        var parts = new List<string>();
                        bool met = false;
                        foreach (var t in r.GetComponentsInChildren<TMP_Text>())
                        {
                            string raw = t.text ?? "";
                            raw = ColourValue.Replace(raw, m =>
                            {
                                string hex = m.Groups[1].Value.ToUpperInvariant();
                                string tag = hex == green ? Loc.T("gun_met") : hex == red ? Loc.T("gun_not_met") : null;
                                return tag == null ? m.Groups[2].Value : m.Groups[2].Value.TrimEnd(')') + ", " + tag + (m.Groups[2].Value.EndsWith(")") ? ")" : "");
                            });
                            string txt = TextClean.Clean(raw);
                            if (string.IsNullOrEmpty(txt)) continue;
                            if (Near(t.color, TabletStyle.GREEN)) met = true;
                            parts.Add(txt);
                        }
                        if (parts.Count == 0) return null;
                        return string.Join(": ", parts.ToArray()) + (met ? ", " + Loc.T("gun_met") : "");
                    },
                    IsText = true,
                });
            }
        }

        /// <summary>Footer rows (label, value) as one item each; the last one carries the warning the game shows in red.</summary>
        private static void FooterLines(RectTransform footer, NavSection sec, string kp, System.Func<string> note)
        {
            if (footer == null || !footer.gameObject.activeInHierarchy) return;
            int i = 0;
            var rows = new List<Transform>();
            foreach (Transform row in footer) if (row.gameObject.activeInHierarchy) rows.Add(row);
            foreach (var row in rows)
            {
                var r = row;
                bool last = ++i == rows.Count;
                if (r.name == "Selector")
                {
                    // A barter client with several offers: Prev and Next arrows around "Choose offer 1 / 2".
                    sec.Add(PageItem(kp + "offerpage", r, dir =>
                    {
                        var m = NegociationUIManager.Instance;
                        if (dir < 0) m.OnLeftArrowButtonClick(); else m.OnRightArrowButtonClick();
                    }, () => NegociationUIManager.Instance.frame.footer, "Selector", OfferText));
                    continue;
                }
                sec.Add(new NavItem
                {
                    Key = kp + "foot:" + r.GetSiblingIndex(),
                    Label = () =>
                    {
                        var texts = new List<string>();
                        foreach (var t in r.GetComponentsInChildren<TMP_Text>())
                        {
                            string s = UiWalk.Read(t);
                            if (!string.IsNullOrEmpty(s)) texts.Add(s);
                        }
                        string l = string.Join(": ", texts.ToArray());
                        // The game's red total is the truth (it has its own rules for wholesale offers and single buys);
                        // the mod's note only says by how much, and only when the game shows red.
                        bool redShown = false;
                        foreach (var t in r.GetComponentsInChildren<TMP_Text>())
                            if (Near(t.color, TabletStyle.RED) && !string.IsNullOrEmpty(UiWalk.Read(t))) { redShown = true; break; }
                        if (redShown)
                        {
                            string w = last ? note() : null;
                            l += ", " + (string.IsNullOrEmpty(w) ? Loc.T("nego_in_red") : w);
                        }
                        return l;
                    },
                    IsText = true,
                });
            }
        }

        /// <summary>A page selector row: its label, Left and Right turn the page (the game rebuilds the tablet, so the
        /// new label is read again from the rebuilt row).</summary>
        private static NavItem PageItem(string key, Transform row, System.Action<int> turn, System.Func<RectTransform> host, string rowName,
            System.Func<string> after = null)
        {
            string Label(Transform t) => t != null ? UiWalk.TextOf(t.gameObject, 3) : null;
            string cached = Label(row);
            return new NavItem
            {
                Key = key,
                Label = () => (row != null ? Label(row) : null) ?? cached,
                Details = () => new List<string> { Loc.T("nego_page_hint") },
                AdjustSpeaks = true,
                Adjust = dir =>
                {
                    turn(dir);
                    Later.Run(0.1f, () =>
                    {
                        try
                        {
                            var h = host();
                            var nr = h != null ? h.Find(rowName) : null;
                            string l = Label(nr);
                            string more = null;
                            try { more = after?.Invoke(); } catch { }
                            if (!string.IsNullOrEmpty(more)) l = string.IsNullOrEmpty(l) ? more : l + ". " + more;
                            if (!string.IsNullOrEmpty(l)) SpeechOut.Focus(l);
                        }
                        catch { }
                    });
                    return true;
                },
                IsText = true,
            };
        }

        /// <summary>The offer now shown (a barter client's choice of offers), read as the tablet lists it.</summary>
        private static string OfferText()
        {
            var f = NegociationUIManager.Instance?.frame;
            if (f == null || f.content == null) return null;
            var tmp = new NavSection("offer", () => "");
            UiWalk.Collect(f.content.gameObject, tmp, true, g => g.name == "SelectedRow", "offer/");
            MergeRepeats(tmp, 0);
            var parts = new List<string>();
            foreach (var i in tmp.Items) { string l = i.SafeLabel(); if (!string.IsNullOrEmpty(l)) parts.Add(l); }
            return parts.Count == 0 ? null : string.Join(", ", parts.ToArray());
        }

        /// <summary>What you paid for the item (the game keeps it as a tag), 0 if unknown.</summary>
        private static int BoughtFor(GameItem it)
        {
            try { return it.GetTagReadonly("BOUGHT_PRICE_TAG").GetInt(); } catch { return 0; }
        }

        // ---------------------------------------------------------------- end of day

        public static bool IsEndOfDay(GameObject go)
        {
            var m = EndOfDayUIManager.Instance;
            return m != null && m.window != null && go == m.window.root;
        }

        /// <summary>Nightly services: each a checkbox with its cost and what it protects against; the total against your funds.</summary>
        private static bool ReadEndOfDay(GameObject go, NavSection sec)
        {
            if (!IsEndOfDay(go)) return false;
            var m = EndOfDayUIManager.Instance;
            var f = m.frame;
            string kp = sec.Key + "/";
            sec.Intro = () => UiWalk.Read(f.infoLine);
            foreach (var row in m.rows)
            {
                var service = row.service;
                var cb = row.checkbox;
                sec.Add(new NavItem
                {
                    Key = kp + "svc:" + service.id,
                    Label = () =>
                    {
                        bool cooldown = service.IsOnCooldown();
                        string name = cooldown ? TextClean.Clean(LocHelper.GetLocalizedMechanic("mech_service_cooldown", service.displayName, service.currentCooldown)) : TextClean.Clean(service.displayName);
                        string l = name + ", " + Loc.T("credits_amount", service.cost) + ", " + Loc.T("role_checkbox") + ", " + Loc.T(cb.IsOn ? "state_checked" : "state_unchecked");
                        if (service.isMandatory) l += ", " + Loc.T("state_required");
                        else if (cooldown) l += ", " + Loc.T("state_unavailable");
                        return l;
                    },
                    Details = () => string.IsNullOrEmpty(service.tooltip) ? null : TextClean.Lines(LocHelper.GetLocalizedUI(service.tooltip)),
                    Activate = () =>
                    {
                        if (service.isMandatory) { SpeechOut.Focus(Loc.T("state_required")); return; }
                        if (service.IsOnCooldown()) { SpeechOut.Focus(Loc.T("state_unavailable")); return; }
                        cb.Toggle();
                    },
                });
            }
            FooterLines(f.footer, sec, kp, () =>
            {
                long total = 0;
                foreach (var r in m.rows) if (r.checkbox.IsOn) total += r.service.cost;
                int cash = PlayerStore.Instance.playerCash;
                return total > cash ? Loc.T("nego_over_funds", total - cash) : null;
            });
            UiWalk.Collect(f.buttonHost.gameObject, sec, false, null, kp + "btn");
            if (f.closeButton != null && f.closeButton.gameObject.activeInHierarchy) sec.Add(UiWalk.ButtonItem(f.closeButton, kp, () => Loc.T("ui_close")));
            return true;
        }

        /// <summary>Identical text rows in a row (a barter offer of four Wire, one row each) become one stop that says how
        /// many, instead of the same word four times.</summary>
        private static void MergeRepeats(NavSection sec, int from)
        {
            var items = sec.Items;
            for (int i = from; i < items.Count; i++)
            {
                var first = items[i];
                if (!first.IsText || first.Activate != null) continue;
                string label = first.SafeLabel();
                if (string.IsNullOrEmpty(label)) continue;
                int j = i + 1;
                while (j < items.Count && items[j].IsText && items[j].Activate == null && items[j].SafeLabel() == label) j++;
                int count = j - i;
                if (count < 2) continue;
                items.RemoveRange(i + 1, count - 1);
                var orig = first.Label;
                first.Label = () => Loc.T("rows_same", orig(), count);
            }
        }

        // ---------------------------------------------------------------- bargain

        private static bool ReadBargain(GameObject go, NavSection sec)
        {
            if (!IsBargain(go)) return false;
            var b = BargainUIManager.Instance;
            var f = b.frame;
            string kp = sec.Key + "/";
            foreach (var g in b.groups)
            {
                var group = g;
                string title = TextClean.Clean(LocHelper.GetLocalizedUI(BargainUIManager.TitleKey(group.type)));
                string info = TextClean.Clean(LocHelper.GetLocalizedUI(BargainUIManager.TitleKey(group.type) + "_info"));
                for (int i = 0; i < group.buttons.Count; i++)
                {
                    var btn = group.buttons[i];
                    int pct = group.percents[i];
                    sec.Add(new NavItem
                    {
                        Key = kp + group.type + ":" + pct,
                        Label = () =>
                        {
                            string l = title + " " + BargainUIManager.ButtonLabel(group.type, pct);
                            if (BargainUIManager.BargainUsesRoll(group.type)) l += ", " + Loc.T("bargain_accept_odds", b.GetBargainSuccessChance(group.type, pct));
                            else l += ", " + TextClean.Clean(LocHelper.GetLocalizedMechanic("mech_bargain_always_accepted"));
                            if (b.IsOffered(group.type, pct)) l += ", " + Loc.T("bargain_offered");
                            else if (!btn.Interactable) l += ", " + Loc.T("state_unavailable");
                            return l;
                        },
                        Details = () =>
                        {
                            var d = TextClean.Lines(b.GetBargainTooltip(group.type, pct));
                            d.Add(info);
                            b.SetRepPreview(group.type, pct);
                            b.UpdateRepGainText();
                            if (b.repLine != null) d.Add(UiWalk.Read(f.repHeader) + ": " + UiWalk.Read(b.repLine));
                            return d;
                        },
                        OnFocus = () => b.SetRepPreview(group.type, pct),
                        Activate = () =>
                        {
                            if (!btn.Interactable) { SpeechOut.Focus(Loc.T("act_not_now")); return; }
                            UiWalk.Click(btn.button);
                        },
                    });
                }
            }
            // The reputation line is blank between offers: only listed while it says something.
            if (f.footer != null && f.footer.gameObject.activeInHierarchy && b.repLine != null && !string.IsNullOrEmpty(UiWalk.Read(b.repLine)))
                sec.Add(new NavItem { Key = kp + "rep", Label = () => UiWalk.Read(f.repHeader) + ": " + UiWalk.Read(b.repLine), IsText = true });
            var close = b.window?.frame?.closeButton;
            if (close != null && close.gameObject.activeInHierarchy) sec.Add(UiWalk.ButtonItem(close, kp, () => Loc.T("ui_close")));
            return true;
        }
    }
}
