using System;
using System.Collections.Generic;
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
    /// The scratch ticket (ScratcherUIManager). Front: the three panels, each "covered" or the symbol it shows; Enter
    /// on a covered panel scratches it off the way the mouse does when enough of it is rubbed away (ScratchInput
    /// Update: OnAnyScratch, then CheckScratchCompletionInner: RevealAll and OnScratchComplete(slot)), so the item
    /// tags, the prize, luck notices and statistics follow the game's own path. Once all three are open the prize is
    /// said from the value the game set. A new ticket warns that scratching ends its lottery value. Back: the rules,
    /// each with its example symbols. Turn and Close use the manager's own methods.
    /// </summary>
    internal static class ScratcherPanel
    {
        public static void Install()
        {
            Panels.Titlers.Add(go => Is(go) ? Title() : null);
            Panels.Readers.Add(Read);
            Panels.Closers.Add(go =>
            {
                if (!Is(go)) return false;
                M.CloseUI();
                return true;
            });
            PatchAll.Hook(typeof(ScratcherUIManager), "OpenUI", typeof(ScratcherPanel), prefix: nameof(OpenPre), postfix: nameof(OpenPost));
        }

        private static ScratcherUIManager M => ScratcherUIManager.Instance;

        private static bool Is(GameObject go)
        {
            try { return M != null && go != null && go == M.ui; }
            catch { return false; }
        }

        private static string Title()
        {
            var it = M.currentActiveScratcherItem;
            if (it != null) return Items.Name(it);
            string s = null;
            try { s = TextClean.Clean(LocHelper.GetLocalizedItem("item_scratcher_name")); } catch { }
            return string.IsNullOrEmpty(s) ? Loc.T("scratch_title") : s;
        }

        private static bool Read(GameObject go, NavSection sec)
        {
            if (!Is(go)) return false;
            var m = M;
            string kp = sec.Key + "/";
            bool back = m.back != null && m.back.activeSelf;
            if (!back) Front(m, go, sec, kp);
            else Back(m, sec, kp);

            sec.Add(new NavItem
            {
                Key = kp + "turn",
                Label = () => Loc.T("scratch_turn", Loc.T(M.back != null && M.back.activeSelf ? "scratch_side_back" : "scratch_side_front")),
                Activate = () =>
                {
                    M.OnTurnButtonClicked();
                    Navigator.RefreshSoon(0.05f); // the panels and the rules swap places
                },
            });
            sec.Add(new NavItem { Key = kp + "close", Label = () => Loc.T("ui_close"), Activate = () => M.CloseUI() });
            return true;
        }

        // ---------------------------------------------------------------- front

        private static void Front(ScratcherUIManager m, GameObject go, NavSection sec, string kp)
        {
            // The printed heading ("SCRATCH 2 WIN").
            var head = go.transform.Find("Text (TMP)");
            var headTmp = head != null ? head.GetComponent<TMP_Text>() : null;
            if (headTmp != null && UiWalk.TextVisible(headTmp))
                sec.Add(new NavItem { Key = kp + "head", Label = () => UiWalk.Read(headTmp), IsText = true, Target = headTmp.gameObject });

            if (m.scratchInputs == null) return;
            for (int i = 0; i < m.scratchInputs.Count; i++)
            {
                var si = m.scratchInputs[i];
                if (si == null || !si.gameObject.activeInHierarchy) continue;
                int n = i + 1;
                bool first = i == 0;
                sec.Add(new NavItem
                {
                    Key = kp + "panel:" + n,
                    Label = () =>
                    {
                        var it = M.currentActiveScratcherItem;
                        string l = Revealed(it, si, n) ? Loc.T("scratch_panel", n, Symbol(si, it, n)) : Loc.T("scratch_panel_covered", n);
                        if (first && it != null && it.IsTag("SCRATCHER_NEW_TAG")) l += ". " + Loc.T("scratch_new_warning");
                        return l;
                    },
                    Activate = () => Scratch(si, n),
                    Target = si.gameObject,
                });
            }
        }

        private static int Slot(ScratchInput si, int n) => si.slot > 0 ? si.slot : n;

        private static bool Revealed(GameItem it, ScratchInput si, int n)
        {
            try
            {
                if (si.revealed) return true;
                return it != null && it.GetTagReadonly("SCRATCHER_STATE" + Slot(si, n)).GetInt() == 1;
            }
            catch { return false; }
        }

        /// <summary>The symbol under the panel: the texture SetPrizeSprite gave it (symbolTextures[symbol - 1]).</summary>
        private static string Symbol(ScratchInput si, GameItem it, int n)
        {
            string name = null;
            try
            {
                var tex = si.ticketImage != null ? si.ticketImage.texture : null;
                if (tex != null) name = tex.name;
                if (string.IsNullOrEmpty(name) && it != null)
                {
                    int sym = it.GetTagReadonly("SCRATCHER_SYMBOL" + Slot(si, n)).GetInt();
                    var list = M.symbolTextures;
                    if (list != null && sym >= 1 && sym <= list.Count && list[sym - 1] != null) name = list[sym - 1].name;
                }
            }
            catch { }
            return SymbolWords(name);
        }

        private static string SymbolWords(string name)
        {
            string k = "scratch_sym_" + InspectionPanel.Norm(name ?? "");
            if (Loc.Has(k)) return Loc.T(k);
            RateLimited.Warn("scratch:" + k, "No words for scratch symbol " + name);
            return Loc.T("scratch_sym_unknown");
        }

        /// <summary>What the game does when enough of a panel is rubbed off.</summary>
        private static void Scratch(ScratchInput si, int n)
        {
            var m = M;
            var it = m.currentActiveScratcherItem;
            if (it == null) return;
            if (Revealed(it, si, n)) { SpeechOut.Focus(Loc.T("scratch_already", Symbol(si, it, n))); return; }
            try
            {
                si.OnAnyScratch();
                si.RevealAll();
                m.OnScratchComplete(Slot(si, n));
                try { AudioManager.Instance?.Play2("scratch"); } catch { }
            }
            catch (Exception ex)
            {
                RateLimited.Warn("scratch", "Scratch failed: " + ex.Message);
                return;
            }
            // The panel's label (now its symbol) is re-read by the navigator; the prize follows it.
            if (ScratcherHelper.IsFullyScratched(it))
                Later.Run(0.6f, () =>
                {
                    try
                    {
                        long v = it.unitValue;
                        SpeechOut.Event(v > 0 ? Loc.T("scratch_prize", v) : Loc.T("scratch_no_prize"));
                    }
                    catch (Exception ex) { RateLimited.Warn("scratch:prize", "Prize read failed: " + ex.Message); }
                }, "scratch:prize");
        }

        // ---------------------------------------------------------------- back

        /// <summary>The back: "HOW TO WIN", then each rule with the example row of symbols printed under it.</summary>
        private static void Back(ScratcherUIManager m, NavSection sec, string kp)
        {
            var back = m.back.transform;
            int k = 0;
            for (int i = 0; i < back.childCount; i++)
            {
                var child = back.GetChild(i);
                if (!child.gameObject.activeInHierarchy) continue;
                var tmp = child.GetComponent<TMP_Text>();
                if (tmp == null) continue;
                var row = new List<Image>();
                foreach (var img in child.GetComponentsInChildren<Image>(false))
                    if (img != null && img.sprite != null) row.Add(img);
                var t = tmp;
                sec.Add(new NavItem
                {
                    Key = kp + "rule:" + (k++),
                    Label = () =>
                    {
                        string l = UiWalk.Read(t);
                        if (row.Count == 0) return l;
                        var names = new List<string>();
                        foreach (var img in row) names.Add(SymbolWords(img.sprite.name));
                        return l + ". " + Loc.T("scratch_example", string.Join(", ", names));
                    },
                    IsText = true,
                    Target = t.gameObject,
                });
            }
        }

        // ---------------------------------------------------------------- hooks

        private static bool _wasOpen;

        private static void OpenPre(ScratcherUIManager __instance)
        {
            try { _wasOpen = __instance.ui != null && __instance.ui.activeSelf; }
            catch { _wasOpen = false; }
        }

        /// <summary>Opening another ticket while one is open reuses the panel: read the new ticket.</summary>
        private static void OpenPost(ScratcherUIManager __instance)
        {
            try { if (_wasOpen) InspectionPanel.Refocus(__instance.ui); }
            catch (Exception ex) { RateLimited.Warn("scratch:open", "Scratch refocus failed: " + ex.Message); }
        }
    }
}
