using System;
using System.Collections.Generic;
using System.Linq;
using ProbablyAccessible.Core;
using ProbablyAccessible.Speech;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// Everything the mod says about and does with a GameItem. Reads the game's own tooltip (the same text a sighted
    /// player gets on hover), the feature lines the negotiation tablet shows, and the risk flags; moves items only
    /// through the game's own transfer functions (GraphUtils / SlotMarker), with the game's own gates.
    /// </summary>
    internal static class Items
    {
        /// <summary>Set while the mod builds a tooltip, so RichTextBuilder.Build does not hard-wrap it (see Patches.TextPatches).</summary>
        [ThreadStatic] public static bool NoWrap;

        public static string Name(GameItem it)
        {
            if (it == null) return "";
            string n;
            try
            {
                string own = AnimalTitle(it) ?? it.GetDisplayName();
                n = GeneralHelper.HasCustomName(it) ? GeneralHelper.GetCustomName(it) + " (" + own + ")" : own;
            }
            catch { n = it.name; }
            return TextClean.Clean(n);
        }

        /// <summary>A live animal or fish: the game's tooltip header ("Female Juvenile Rat"), so six rats on a counter
        /// are told apart the way the tooltip tells them apart. Null for anything else.</summary>
        private static string AnimalTitle(GameItem it)
        {
            try
            {
                if (it.IsTag("ANIMAL_ITEM_TAG"))
                {
                    var sp = HusbandryHelper.GetSpecies(it);
                    if (sp == null) return null;
                    string sex = it.GetTagReadonly("ANIMAL_SEXE_TAG").GetString() ?? "";
                    string h = LocHelper.GetLocalizedMechanic("husbandry_tooltip_header", HusbandryHelper.GetSexeDisplay(sex), HusbandryHelper.GetAnimalGrowthStageDisplay(it), sp.GetDisplayName());
                    return LocGenderHelper.Resolve(h, sex.Equals("MALE") ? LocGenderHelper.LocGender.Male : LocGenderHelper.LocGender.Female);
                }
                if (AquacultureHelper.IsFish(it) && !AquacultureHelper.IsDead(it))
                {
                    var fs = AquacultureHelper.GetSpecies(it);
                    if (fs == null) return null;
                    var b = new RichTextBuilder(80);
                    AquacultureHelper.AddHeaderLine(b, it, fs);
                    var rt = b.Build();
                    string t = rt != null ? TextClean.Clean(rt.richTextForeground ?? rt.nakedText) : null;
                    return string.IsNullOrEmpty(t) ? null : t;
                }
            }
            catch { }
            return null;
        }

        /// <summary>The negotiation tablet's price applies while a client deals over this item.</summary>
        public static bool AtCounter(GameItem it)
        {
            var e = EmporiumEntry.Instance;
            if (e == null || it == null) return false;
            if (it.parentInventory == null) return false;
            // Your side: what you sell. The customer's side: what they sell; your own things left there are not for sale.
            if (it.parentInventory == (GameInventory)e.backInvinvElement) return true;
            return it.parentInventory == (GameInventory)e.frontInvinvElement && !Owned(it);
        }

        /// <summary>The item's render node (items on screen are GameItemElements), or null.</summary>
        public static TreeNodeRender Node(GameItem it) => (it as PixelElement)?.handler;

        /// <summary>Still a live item somewhere in the world (not destroyed, sold away or consumed).</summary>
        public static bool Alive(GameItem it)
        {
            if (it == null || it.parentInventory == null) return false;
            if (it is GameItemElement e && e.IsDestroyed()) return false;
            return Node(it) != null;
        }

        public static bool Owned(GameItem it)
        {
            try { return GeneralHelper.IsItemOwned(it); } catch { return true; }
        }

        /// <summary>
        /// Focus summary: name, count, value, and the flags that decide profit against risk (stolen with heat,
        /// contraband level, not yours). Everything else is in the details.
        /// </summary>
        private static int Paid(GameItem it)
        {
            try { return it.IsTag("BOUGHT_PRICE_TAG") ? it.GetTagReadonly("BOUGHT_PRICE_TAG").GetInt() : 0; } catch { return 0; }
        }

        /// <summary>A container whose inside the player has not seen: locked, or one that notices being opened (Lou's toys).</summary>
        public static bool Unseen(GameItem box)
        {
            if (box == null) return false;
            if (box.IsTag("LOCKED_TAG")) return true;
            if (box.IsTag("LOCKED_CONTAINER_TAG"))
                try { if (box.GetTagReadonly("LOCK_STATUS")?.GetBool() ?? true) return true; } catch { return true; }
            return box.IsTag("TRACK_OPENED_TAG") && !box.IsTag("OPENED_TAG");
        }

        /// <summary>The store place (inventory, counter, display case...) an item lies in, however deep in containers.
        /// <paramref name="hidden"/>: something around it is still closed to the player, so nothing may name it.</summary>
        public static GameInventory RootPlace(GameItem it, out bool hidden)
        {
            hidden = false;
            var inv = it?.parentInventory;
            for (int i = 0; i < 12 && inv != null; i++)
            {
                var box = inv.GetParentItem();
                if (box == null) break;
                if (Unseen(box)) hidden = true;
                inv = box.parentInventory;
            }
            return inv;
        }

        private static readonly System.Text.RegularExpressions.Regex GreenRed = new System.Text.RegularExpressions.Regex(
            "<color=#(?:(548100|7a9d4a)|c07d7d)(?:ff)?>([^<]*)</color>", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        /// <summary>With a gene scanner on, the tooltip prints an animal's genes and a seed's traits in green or red (better
        /// or worse than the species) and nothing else tells them apart: the colour is said after each, as it is drawn.</summary>
        private static string GeneColours(GameItem it, string raw)
        {
            try
            {
                if (!PlantGeneticsHelper.IsScannerOn()) return raw;
                bool animal = it.IsTag("ANIMAL_ITEM_TAG");
                if (!animal && !it.IsTag("SEED_ITEM_TAG")) return raw;
                return GreenRed.Replace(raw, m =>
                {
                    string text = m.Groups[2].Value.TrimEnd();
                    // Animals: the two bare gene numbers only, not health or hunger.
                    if (text.Length == 0 || text.StartsWith("[") || text.EndsWith(":") || text.EndsWith("：") || (animal && !double.TryParse(text, out _))) return m.Value;
                    string word = TextClean.Clean(LocHelper.GetLocalizedMechanic(m.Groups[1].Success ? "mech_marking_pen_color_green" : "mech_marking_pen_color_red")).ToLowerInvariant();
                    return text + (animal ? " " + word : " (" + word + ")") + m.Groups[2].Value.Substring(text.Length);
                });
            }
            catch { return raw; }
        }

        private static string WireRuns(int links)
        {
            var dirs = new List<string>();
            if ((links & 1) != 0) dirs.Add(Loc.T("wire_up"));
            if ((links & 2) != 0) dirs.Add(Loc.T("wire_down"));
            // A wire that meets nothing is drawn lying left to right.
            if ((links & 4) != 0 || links == 0) dirs.Add(Loc.T("wire_left"));
            if ((links & 8) != 0 || links == 0) dirs.Add(Loc.T("wire_right"));
            string sep = Loc.T("face_sep");
            return Loc.T("wire_runs", string.Join(sep == "," ? ", " : sep, dirs));
        }

        public static string Summary(GameItem it)
        {
            if (it == null) return "";
            var parts = new List<string> { Name(it) };
            try
            {
                if (it.unitCount > 1) parts.Add(Loc.T("item_count", it.unitCount));
                // A device that switches (the gene scanner) shows it on its screen.
                if (it.IsTag("IS_ITEM_TOGGLE_ON_TAG")) parts.Add(Loc.T("state_on"));
                else if (it.identifier == "gene_scanner") parts.Add(Loc.T("state_off"));
                // Ruined machines: a part taken off leaves its hole in the picture; a wire is drawn running to its neighbours.
                if (RuinedMachineHelper.IsRemoved(it)) parts.Add(Loc.T("item_removed"));
                else if (it.IsTag("RUINED_WIRE_TAG")) parts.Add(WireRuns(RuinedMachineHelper.GetWireLinks(it)));
                long est = it.GetCurrentValue(false, true, true, false, 0L);
                if (AtCounter(it) && PlayerStore.Instance?.currentClientInstance != null)
                {
                    // At the counter: the price being asked or offered, and what the item is estimated to be worth.
                    long p = it.GetNegociatedValue();
                    if (p != 0) parts.Add(Loc.N("item_price", p));
                    if (est != 0) parts.Add(Loc.T("item_worth", est));
                }
                else if (est != 0 && Settings.WorthOnFocus) parts.Add(Loc.N("item_value", est));
                if (Owned(it) && !AtCounter(it) && Settings.WorthOnFocus)
                {
                    // What you paid: the number a trader weighs against what it is worth.
                    int paid = Paid(it);
                    if (paid > 0) parts.Add(Loc.T("nego_bought_for", paid));
                }
                if (!Owned(it)) parts.Add(Loc.T("item_not_owned"));
                if (StolenHelper.IsStolenItem(it)) parts.Add(Loc.T("item_stolen", StolenHelper.GetFoundChance(it)));
                int c = ContrabandHelper.GetContrabandLevel(it);
                if (c > 0) parts.Add(Loc.T("item_contraband_" + Math.Min(c, 4)));
                if (IsRestricted(it)) parts.Add(Loc.T("item_restricted"));
                // The tooltip's orange "Can be inspected with a Magnifying Glass" (once visual inspection is taught).
                if (it.IsTag("INSPECTABLE_TAG") && PlayerStore.Instance != null && PlayerStore.Instance.isVisualInspectionIntroduced)
                    parts.Add(Loc.T("item_inspectable"));
                if (ItemPinHelper.IsPinned(it)) parts.Add(Loc.T("item_pinned"));
                // A marking pen's coloured square on an animal or fish (no tooltip names it): the game's colour word.
                try
                {
                    if (AnimalMarkHelper.IsMarked(it))
                    {
                        int ci = AnimalMarkHelper.GetColorIndex(it);
                        string[] keys = { "mech_marking_pen_color_red", "mech_marking_pen_color_purple", "mech_marking_pen_color_green", "mech_marking_pen_color_blue", "mech_marking_pen_color_orange" };
                        if (ci >= 0 && ci < keys.Length) parts.Add(Loc.T("item_marked", TextClean.Clean(LocHelper.GetLocalizedMechanic(keys[ci]))));
                    }
                }
                catch { }
                // A procurement order: its deadline and reward, which the slip shows once opened.
                if (it.IsTag("PROCUREMENT_DAY") && it.IsTag("PROCUREMENT_FINAL_REWARD"))
                {
                    int due = it.GetTagReadonly("PROCUREMENT_DAY").GetInt();
                    parts.Add(due <= 0 ? Loc.T("slip_due_today") : due == 1 ? Loc.T("slip_due_tomorrow") : Loc.T("slip_due_days", due));
                    parts.Add(Loc.T("slip_reward", it.GetTagReadonly("PROCUREMENT_FINAL_REWARD").GetInt()));
                }
                // How full a liquid container is, as its tooltip gives it: exact for graduated containers (or an
                // experienced chemist), else the game's estimate.
                if (it.IsTag("LIQUID_CONTAINER_TAG") && !it.IsTag("WINE_CONTAINER_TAG"))
                {
                    try
                    {
                        int cap = it.ReadTagInt("LIQUID_CONTAINER_CAPACITY"), cur = 0;
                        foreach (var lq in Liquid.Liquids) cur += it.ReadTagInt(lq.currentPart);
                        if (cap > 0)
                        {
                            if (cur <= 0) parts.Add(Loc.T("liquid_empty"));
                            else if (it.IsTag("GRADUATED_CONTAINER_TAG") || StartingPerk.IsExperiencedChemist())
                                parts.Add(Loc.T("liquid_ml", WaterHelper.FormatMl(cur, cap), WaterHelper.FormatMl(cap, cap)));
                            else parts.Add(TextClean.Clean(WaterHelper.GetEstimatedVolume(cur, cap)));
                            // Clear bottles and droppers draw their contents tinted by the mix of liquids inside
                            // (WaterHelper.GetLiquidContainerColor); opaque containers have no tint drawn.
                            if (cur > 0 && it.getItemSpriteModifierForItemFunc != null)
                            {
                                string w = ColourWord(WaterHelper.GetLiquidContainerColor(it));
                                if (w != null) parts.Add(Loc.T("liquid_looks", w));
                            }
                        }
                    }
                    catch { }
                }
                // The cassette in the player's deck that is playing has a green frame (faded while paused).
                if (CassetteHelper.GetPlayingFrameColor(it) != null)
                {
                    var deck = MachineCassettePlayer.GetDeckOwner(it.parentInventory);
                    int st = deck != null ? deck.GetTagReadonly("CASETTE_PLAYER_STATE_INT").GetInt() : 0;
                    parts.Add(Loc.T(st == 2 ? "cassette_paused" : "cassette_playing"));
                }
                if (GeneralHelper.IsItemLocked(it)) parts.Add(Loc.T("item_locked"));
            }
            catch (Exception ex) { RateLimited.Warn("itemsum", "Item summary failed: " + ex.Message); }
            return string.Join(", ", parts.ToArray());
        }

        public static bool IsRestricted(GameItem it)
        {
            try { return it.IsGameItemType("RESTRICTED_1") || it.IsGameItemType("RESTRICTED_2") || it.IsGameItemType("RESTRICTED_3"); }
            catch { return false; }
        }

        /// <summary>The game's hover tooltip for the item, as lines, without the hard wrapping meant for the pixel font.</summary>
        public static List<string> TooltipLines(GameItem it)
        {
            var list = new List<string>();
            var el = it as GameItemElement;
            if (el == null || !el.HasTooltip()) return list;
            RichText rt;
            NoWrap = true;
            try { rt = el.GetTooltip(); }
            catch (Exception ex) { RateLimited.Warn("tooltip", "Tooltip build failed for " + it.identifier + ": " + ex.Message); return list; }
            finally { NoWrap = false; }
            if (rt == null) return list;
            string raw = GeneColours(it, rt.richTextForeground ?? rt.nakedText ?? "");
            // Text progress bars "[=====     ]" become a percentage before spaces are collapsed.
            raw = Bar.Replace(raw, m =>
            {
                int full = m.Groups[1].Length, empty = m.Groups[2].Length;
                if (full + empty == 0) return m.Value;
                // The bar has ten steps; when its line prints the numbers ("595/700"), the percentage comes from them.
                int end = raw.IndexOf('\n', m.Index);
                string rest = Tag.Replace(raw.Substring(m.Index + m.Length, (end < 0 ? raw.Length : end) - m.Index - m.Length), "");
                var nums = OutOf.Match(rest);
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                if (nums.Success && double.TryParse(nums.Groups[1].Value, System.Globalization.NumberStyles.Float, inv, out double a)
                    && double.TryParse(nums.Groups[2].Value, System.Globalization.NumberStyles.Float, inv, out double b) && b > 0)
                {
                    int pct = (int)Math.Round(100.0 * a / b);
                    // Never "0%" or "100%" for something that is not quite empty or full.
                    if (pct <= 0 && a > 0) pct = 1; else if (pct >= 100 && a < b) pct = 99;
                    return Loc.T("bar_percent", pct);
                }
                return Loc.T("bar_percent", (int)Math.Round(100.0 * full / (full + empty)));
            });
            // Label lines are coloured green or red once the feature has been checked (LabelerHelper.HandleLine).
            var verdicts = new Dictionary<string, bool>();
            try
            {
                string prefix = TextClean.Clean(LocHelper.GetLocalizedMechanic("mech_label_tooltip_prefix"));
                foreach (var f in it.itemFeatures)
                    if (f != null && f.IsFeatureDiscovered() && (f.IsExposed() || !f.GetPublicHidden()))
                        verdicts[TextClean.Clean(prefix + " " + f.GetBaseCurrentDisplay())] = f.IsFeatureMatch();
            }
            catch { }
            string name = Name(it);
            string notOwned = "";
            try { notOwned = TextClean.Clean(LocHelper.GetLocalizedMechanic("mech_tooltip_not_owned")); } catch { }
            // The maker is a bare coloured, underlined name under the item's name (GameItem.DisplayManufacturer).
            string maker = null;
            try
            {
                if (it.IsTag("manufacturer"))
                {
                    var mb = new RichTextBuilder(200);
                    it.DisplayManufacturer(mb, it.GetTagReadonly("manufacturer").GetString());
                    maker = TextClean.Clean(mb.Build()?.nakedText ?? "");
                    if (maker.Length == 0) maker = null;
                }
            }
            catch { }
            bool gun = it.IsTag("ADV_GUN_TAG");
            bool first = true;
            foreach (var line in TextClean.Lines(raw))
            {
                string l = line;
                // The first line repeats the item's name (after "(Not Owned)"), already in its summary.
                if (first)
                {
                    first = false;
                    string bare = !string.IsNullOrEmpty(notOwned) && l.StartsWith(notOwned) ? l.Substring(notOwned.Length).Trim() : l;
                    if (string.Equals(bare, name, StringComparison.OrdinalIgnoreCase)) continue;
                }
                // A line of tags "[Stolen (25% Heat)] [Food]" reads as a list.
                if (TagLine.IsMatch(l))
                {
                    var tags = new List<string>();
                    foreach (System.Text.RegularExpressions.Match m in TagItem.Matches(l)) tags.Add(m.Groups[1].Value.Trim());
                    l = string.Join(", ", tags);
                }
                else
                {
                    // "[Label] Shabby": a tag naming what follows.
                    var lead = LeadTag.Match(l);
                    if (lead.Success) l = lead.Groups[1].Value.Trim() + ": " + lead.Groups[2].Value.Trim();
                }
                if (verdicts.TryGetValue(l, out bool ok)) l += ", " + Loc.T(ok ? "label_checked_true" : "label_checked_false");
                if (maker != null && l == maker) { l = Loc.T("item_made_by", maker); maker = null; }
                // A gun stat "Firepower: 12(15)": the current value, then in brackets the gun's own value when they differ.
                if (gun)
                {
                    var gs = GunStat.Match(l);
                    if (gs.Success) l = Loc.T("gun_stat_base", gs.Groups[1].Value.Trim(), gs.Groups[2].Value, gs.Groups[3].Value);
                }
                l = MouseWording.Rewrite(l);
                if (!string.IsNullOrEmpty(l)) list.Add(l);
            }
            return list;
        }

        private static readonly System.Text.RegularExpressions.Regex Tag = new System.Text.RegularExpressions.Regex("<[^>]*>");
        private static readonly System.Text.RegularExpressions.Regex OutOf = new System.Text.RegularExpressions.Regex(@"^[\s(]*(\d+(?:\.\d+)?)\s*/\s*(\d+(?:\.\d+)?)");
        private static readonly System.Text.RegularExpressions.Regex Bar = new System.Text.RegularExpressions.Regex(@"\[(=*)( *)\]");
        private static readonly System.Text.RegularExpressions.Regex TagLine = new System.Text.RegularExpressions.Regex(@"^(\s*\[[^\]]+\]\s*)+$");
        private static readonly System.Text.RegularExpressions.Regex LeadTag = new System.Text.RegularExpressions.Regex(@"^\[([^\]]+)\]\s*([^\[].*)$");
        private static readonly System.Text.RegularExpressions.Regex TagItem = new System.Text.RegularExpressions.Regex(@"\[([^\]]+)\]");
        private static readonly System.Text.RegularExpressions.Regex GunStat = new System.Text.RegularExpressions.Regex(@"^(.+?):\s*(-?\d+)\s*\((-?\d+)\)$");

        /// <summary>The feature lines the negotiation tablet shows for the item (condition, market, bargain), with their headers.</summary>
        /// <summary>
        /// The customer's goods on both counters at a glance, from what their tooltips show: how many are stolen, and
        /// how many are contraband at each level. Null when there is nothing to flag.
        /// </summary>
        public static string GoodsSummary()
        {
            try
            {
                var e = EmporiumEntry.Instance;
                if (e == null) return null;
                int stolen = 0;
                var levels = new SortedDictionary<int, (string text, int n)>();
                foreach (var inv in new[] { e.frontInvinvElement, e.backInvinvElement })
                {
                    if (inv?.childItems == null) continue;
                    foreach (var it in inv.childItems)
                    {
                        if (it == null || Owned(it)) continue;
                        if (StolenHelper.IsStolenItem(it)) stolen++;
                        int lv = ContrabandHelper.GetContrabandLevelInInt(it);
                        if (lv <= 0) continue;
                        string key = it.GetTagReadonly("CONTRABAND_LEVEL").GetString();
                        string text = TextClean.Clean(LocHelper.GetLocalizedMechanic(key == "CONTRABAND_LEVEL_LOW" ? "mech_contraband_low"
                            : key == "CONTRABAND_LEVEL_MID" ? "mech_contraband_mid" : key == "CONTRABAND_LEVEL_HIGH" ? "mech_contraband_high" : "mech_contraband_critical"));
                        levels[lv] = (text, levels.TryGetValue(lv, out var cur) ? cur.n + 1 : 1);
                    }
                }
                var parts = new List<string>();
                if (stolen > 0) parts.Add(Loc.T("goods_stolen", stolen));
                foreach (var kv in levels) parts.Add(Loc.T("goods_contraband", kv.Value.n, kv.Value.text));
                return parts.Count == 0 ? null : Loc.T("goods_summary", string.Join(", ", parts));
            }
            catch { return null; }
        }

        /// <summary>The game's hover text in use mode (ItemSelectHandler): what using src on tgt does, or why not.</summary>
        public static List<string> UsePreview(GameItem src, GameItem tgt)
        {
            var l = new List<string>();
            try
            {
                var b = new RichTextBuilder();
                var t = ItemBehaviourManager.current?.TargetTooltip(src, tgt);
                if (t != null) b.Add(t);
                if (src.MayTarget(tgt) && src.CanTarget(tgt))
                {
                    if (TooltipUseHelper.HasUseTooltip(src, tgt)) TooltipUseHelper.HandleUseTooltip(src, tgt, b);
                    else b.Add(LocHelper.GetLocalizedMechanic("mech_drag_use_on", Name(src), Name(tgt)));
                    AbilityItemHelper.CreateHoverTargetTooltip(b, src, tgt);
                }
                else b.Add(LocHelper.GetLocalizedMechanic("mech_drag_cant_use_on", Name(src), Name(tgt)));
                var rt = b.Build();
                if (rt != null) l.AddRange(MouseWording.Lines(rt.richTextForeground ?? rt.nakedText));
            }
            catch (Exception ex) { RateLimited.Warn("usepreview", "Use preview failed: " + ex.Message); }
            return l;
        }

        /// <summary>The text written on a slip (a security report's outcome, a repo slip): what opening it shows.</summary>
        public static List<string> SlipLines(GameItem it)
        {
            var l = new List<string>();
            try
            {
                foreach (var (t, b) in new[] { ("title", "body"), ("SLIP_TITLE", "SLIP_BODY") })
                {
                    if (!it.IsTag(t) && !it.IsTag(b)) continue;
                    string title = it.IsTag(t) ? TextClean.Clean(it.GetTagReadonly(t).GetString()) : null;
                    if (!string.IsNullOrEmpty(title)) l.Add(title);
                    if (it.IsTag(b)) l.AddRange(MouseWording.Lines(it.GetTagReadonly(b).GetString()));
                }
            }
            catch { }
            return l;
        }

        public static List<string> FeatureLines(GameItem it)
        {
            var l = new List<string>();
            foreach (var e in Features(it)) l.Add(e.Text);
            return l;
        }

        /// <summary>One line of an item's features: a stage heading (Feature null) or a feature.</summary>
        public sealed class FeatureEntry
        {
            public string Text;
            public ItemFeature Feature;
            public bool CanPointOut;
        }

        private static string Pct(int v) => (v > 0 ? "+" : "") + v + "%";

        /// <summary>
        /// The tablet's three stages (condition, market, bargain), each feature said as the seller claims it, what the
        /// player has found in the notebook, and once exposed, the claim against the truth. Built from parts rather
        /// than the game's struck-through string, so a disproved claim never sounds current.
        /// </summary>
        public static List<FeatureEntry> Features(GameItem it)
        {
            var list = new List<FeatureEntry>();
            if (it?.itemFeatures == null) return list;
            var stages = new[]
            {
                (ItemFeature.ValueStage.Innate, "ui_nego_condition"),
                (ItemFeature.ValueStage.Market, "ui_nego_market"),
                (ItemFeature.ValueStage.Final, "bargain_ui_title"),
            };
            var noted = new List<FeatureEntry>();
            foreach (var (stage, key) in stages)
            {
                var lines = new List<FeatureEntry>();
                foreach (var f in it.itemFeatures)
                {
                    try
                    {
                        if (f == null || f.GetValueStage() != stage || f.isDisabled || !f.IsInitiallyShown()) continue;
                        string fake = TextClean.Clean(f.GetBaseFakeDisplay());
                        string real = TextClean.Clean(f.GetBaseRealDisplay());
                        if (f.GetPublicHidden() && !f.IsExposed())
                        {
                            // Not on the tablet; the notebook shows it once found (a flaw the seller never mentioned).
                            if (f.IsFeatureDiscovered())
                                noted.Add(new FeatureEntry { Text = Loc.T("feat_notebook_only", real), Feature = f, CanPointOut = Pointable(f) });
                            continue;
                        }
                        string t;
                        if (!f.IsExposed())
                        {
                            t = fake + " (" + Pct(f.GetFakeValueModifier()) + ")";
                            if (f.IsFeatureDiscovered()) t += ", " + Loc.T("feat_notebook", real);
                        }
                        else if (f.IsFeatureMatch()) t = fake + " (" + Pct(f.GetFakeValueModifier()) + "), " + Loc.T("feat_confirmed");
                        else if (f.GetPublicHidden()) t = Loc.T("feat_found", real, Pct(f.GetActualValueModifier()));
                        else t = Loc.T("feat_claim_truth", fake, real, Pct(f.GetActualValueModifier()));
                        if (!string.IsNullOrEmpty(t)) lines.Add(new FeatureEntry { Text = t, Feature = f, CanPointOut = Pointable(f) });
                    }
                    catch { }
                }
                if (lines.Count == 0) continue;
                // Each line names its group ("Condition: Genuine (0%)"): one stop per feature, readable on its own.
                string head;
                try { head = TextClean.Clean(LocHelper.GetLocalizedUI(key)).TrimEnd(':', ' '); } catch { head = key; }
                foreach (var l in lines) l.Text = head + ": " + l.Text;
                list.AddRange(lines);
            }
            list.AddRange(noted);
            return list;
        }

        /// <summary>A feature the player can point out now: found in the notebook, not yet exposed, a customer present,
        /// trading not locked (the game's ItemFeatureUI / NotebookElement paths).</summary>
        public static bool Pointable(ItemFeature f)
        {
            try
            {
                return f != null && f.IsFeatureDiscovered() && !f.IsExposed() && f.isExposable && f.CanExposeFeature()
                       && !InspectionUIManager.IsConfrontLocked() && !NegociationUIManager.IsTradeLocked();
            }
            catch { return false; }
        }

        /// <summary>Point out a feature: what the game does when the notebook entry is matched to the tablet line.</summary>
        public static void PointOut(ItemFeature f)
        {
            if (!Pointable(f)) { SpeechOut.Focus(Loc.T("feat_cannot_point")); return; }
            if (f.GetPublicHidden())
            {
                // NotebookElement.ElementClicked: a flaw nobody claimed is exposed straight away.
                EmporiumAudioPlayer.Instance.PlayMatched();
                f.ExposeFeature();
                return;
            }
            // ItemFeatureUI.ExposeFeature: some features start a short exchange with the customer first.
            EmporiumAudioPlayer.Instance.PlayMatched();
            var d = f.GetExposeDialog();
            if (d != null) DialogUIManager.Instance.StartDialogue(d);
            else f.ExposeFeature();
        }

        public static List<string> Details(GameItem it)
        {
            var d = new List<string>();
            if (it == null) return d;
            try
            {
                if (AtCounter(it) && PlayerStore.Instance?.currentClientInstance != null)
                    d.Add(Loc.T("item_price_detail", it.GetNegociatedValue()));
                d.AddRange(SlipLines(it));
                d.AddRange(TooltipLines(it));
                // A lottery ticket after the draw: each of its numbers is drawn green (in the winning draw) or red.
                if (it.IsTag("LOTTERY_TICKET_TAG"))
                {
                    try
                    {
                        string mine = it.GetTagReadonly("LOTTERY_NUMBER_TAG").GetString();
                        string win = it.GetTagReadonly("LOTTERY_WINNING_NUMBER_TAG").GetString();
                        if (!string.IsNullOrEmpty(mine) && !string.IsNullOrEmpty(win))
                        {
                            var drawn = new HashSet<string>(win.Split(' '));
                            var green = new List<string>(); var red = new List<string>();
                            foreach (var n in mine.Split(' ')) if (n.Length > 0) (drawn.Contains(n) ? green : red).Add(n);
                            d.Add(Loc.T("lottery_green", green.Count == 0 ? Loc.T("lottery_none") : string.Join(", ", green.ToArray())));
                            d.Add(Loc.T("lottery_red", red.Count == 0 ? Loc.T("lottery_none") : string.Join(", ", red.ToArray())));
                        }
                    }
                    catch { }
                }
                // The aug scanner's "Required energy" line is green when its battery can power a scan, red when not.
                if (it.IsTag("AUG_SCANNER_TAG"))
                {
                    var bs = AugScanner.GetBatterySlot(it);
                    bool can = bs?.childItem != null && PowerHelper.CanDrawPowerSource(bs.childItem, 25);
                    d.Add(Loc.T(can ? "aug_charge_green" : "aug_charge_red"));
                }
                d.AddRange(FeatureLines(it));
                string look = ItemLooks.Of(it);
                if (look != null) d.Add(Loc.T("item_looks", look));
                if (StolenHelper.IsStolenItem(it)) d.Add(Loc.T("item_stolen_explain", StolenHelper.GetFoundChance(it)));
                // The tooltip gives the worth but not the price paid: with both left out of the focus line, say it here.
                if (!Settings.WorthOnFocus && Owned(it) && !AtCounter(it) && Paid(it) > 0) d.Add(Loc.T("nego_bought_for", Paid(it)));
                string where = Where(it);
                var spot = Spots.Current(it);
                if (!string.IsNullOrEmpty(where)) d.Add(Loc.T("item_location", spot != null ? where + ". " + spot.Place() : where));
                if (it.modifiedShape != null) d.Add(Loc.T("item_size", it.modifiedShape.globalWidth, it.modifiedShape.globalHeight));
                // What it sits against in its grid (the picture shows it): repackagers, power blocks, reactors and
                // ruined machines act on their neighbours, and some modules on the edge of their bay.
                string squares = spot?.Squares(), touching = spot?.TouchText();
                if (squares != null) d.Add(squares);
                if (touching != null) d.Add(Loc.T("item_touching", touching));
                // A locked box shows nothing of its inside until it is opened.
                bool locked = Unseen(it);
                var inv = locked ? new List<GameItem>() : Contents(it);
                if (inv.Count > 0) d.Add(Loc.T("item_contains", string.Join(", ", inv.Select(Summary).ToArray())));
                else if (!locked && Owned(it) && IsContainer(it)) d.Add(Loc.T("item_contains_nothing"));
            }
            catch (Exception ex) { RateLimited.Warn("itemdet", "Item details failed: " + ex.Message); }
            return d;
        }

        /// <summary>A plain colour word for a hex colour, by hue, saturation and brightness.</summary>
        public static string ColourWord(string hex)
        {
            if (string.IsNullOrEmpty(hex) || !UnityEngine.ColorUtility.TryParseHtmlString("#" + hex, out var c)) return null;
            UnityEngine.Color.RGBToHSV(c, out float h, out float sat, out float v);
            float deg = h * 360f;
            string key;
            if (v < 0.3f) key = "col_dark";
            else if (sat < 0.18f) key = v > 0.75f ? "col_pale_grey" : "col_grey";
            else if (deg < 10f || deg >= 345f) key = "col_red";
            else if (deg < 40f) key = v < 0.65f ? "col_brown" : "col_orange";
            else if (deg < 70f) key = v < 0.6f ? "col_olive" : "col_yellow";
            else if (deg < 160f) key = "col_green";
            else if (deg < 200f) key = "col_teal";
            else if (deg < 255f) key = "col_blue";
            else if (deg < 290f) key = "col_purple";
            else key = "col_pink";
            return Loc.T(key);
        }

        /// <summary>Whether the item holds an inventory of its own (a bag, a storage bay, a machine's slots).</summary>
        public static bool IsContainer(GameItem it)
        {
            try
            {
                // An empty storage bay has no inventory node at all, only the tag (save data: childItemInventoryNode []).
                if (it.IsTag("CONTAINER_TAG") || it.IsTag("BACKPACK_TAG")) return true;
                foreach (var inv in GraphUtils.FindChildrenType<GameInventory>(it)) if (inv != null) return true;
            }
            catch { }
            return false;
        }

        /// <summary>Items directly inside a container item.</summary>
        public static List<GameItem> Contents(GameItem it)
        {
            var list = new List<GameItem>();
            try
            {
                foreach (var inv in GraphUtils.FindChildrenType<GameInventory>(it))
                    if (inv?.childItems != null) list.AddRange(inv.childItems.Where(c => c != null));
            }
            catch { }
            return list;
        }

        // ---------------------------------------------------------------- places

        public sealed class Place
        {
            public string Name;
            public GraphNodeStorage Node;
            public PixelWindow Window;
            /// <summary>The item whose inside this place is (the backpack in its slot outside): listed first, so it can
            /// be taken off or swapped like any item.</summary>
            public GameItem Holder;
        }

        /// <summary>The store's permanent places, in the order a player thinks of them.</summary>
        public static List<Place> StorePlaces()
        {
            var e = EmporiumEntry.Instance;
            var list = new List<Place>();
            if (e == null) return list;
            void Add(string key, GraphNodeStorage node, PixelWindow w)
            {
                if (node != null) list.Add(new Place { Name = Loc.T(key), Node = node, Window = w });
            }
            bool outside = MapUIManager.Instance != null && MapUIManager.Instance.isOutside;
            if (!outside)
            {
                Add("place_inventory", e.invElement, e.invWindow);
                Add("place_back_counter", e.backInvinvElement, e.backInvWindow);
                Add("place_front_counter", e.frontInvinvElement, e.frontInvWindow);
                Add("place_showcase", e.showcaseElement, e.showcaseWindow);
                if (e.hiddenWindow != null && e.hiddenWindow.IsVisible()) Add("place_hidden", e.hiddenElement, e.hiddenWindow);
                // The dossier on the wall: papers can be dropped on it without opening it.
                if (e.dossier != null)
                {
                    GameInventory docs = null;
                    try { foreach (var gi in GraphUtils.FindChildrenType<GameInventory>(e.dossier)) { docs = gi; break; } } catch { }
                    if (docs != null) Add("place_dossier", docs, null);
                }
            }
            else
            {
                // Outside at night: the ground where finds land, the two pockets and the backpack you took.
                Add("place_ground", e.afterhourInventory, e.afterhourWindow);
                Add("place_pocket1", e.afterhourPocketSlotInvLeft, e.afterhourWindow);
                var bag = e.afterhourPocketSlotInvBackpack?.childItem;
                GameInventory bagInv = null;
                if (bag != null) try { foreach (var gi in GraphUtils.FindChildrenType<GameInventory>(bag)) { bagInv = gi; break; } } catch { }
                if (bagInv != null) list.Add(new Place { Name = Loc.T("place_backpack_named", Name(bag)), Node = bagInv, Window = e.afterhourWindow, Holder = bag });
                else Add("place_backpack_slot", e.afterhourPocketSlotInvBackpack, e.afterhourWindow);
                Add("place_pocket2", e.afterhourPocketSlotInvRight, e.afterhourWindow);
                // A place that trades over the counters (Dr. Jackson): his side and yours are places too.
                var loc = MapUIManager.Instance.Current;
                if (loc != null && loc.ShowsStoreCounters)
                {
                    Add("place_back_counter", e.backInvinvElement, e.backInvWindow);
                    Add("place_front_counter", e.frontInvinvElement, e.frontInvWindow);
                }
            }
            return list;
        }

        /// <summary>"Rat ×6, Marking Pen": names in first-seen order, repeats counted.</summary>
        public static string CountedNames(List<string> names)
        {
            var order = new List<string>();
            var count = new Dictionary<string, int>();
            foreach (var n in names)
            {
                if (string.IsNullOrEmpty(n)) continue;
                if (count.ContainsKey(n)) count[n]++;
                else { count[n] = 1; order.Add(n); }
            }
            var parts = new List<string>();
            foreach (var n in order) parts.Add(count[n] > 1 ? Loc.T("name_count", n, count[n]) : n);
            return string.Join(", ", parts.ToArray());
        }

        public static string PlaceName(GameInventory inv)
        {
            if (inv == null) return "";
            foreach (var p in StorePlaces())
                if (ReferenceEquals(p.Node, inv)) return p.Name;
            var e = EmporiumEntry.Instance;
            if (e != null)
            {
                if (inv == (GameInventory)e.trashInvElement) return Loc.T("place_trash");
                // Outside: once a backpack is in its slot the bag's inside is the place, but the move put it in the slot.
                if (inv == (GameInventory)e.afterhourPocketSlotInvBackpack) return Loc.T("place_backpack_slot");
                if (inv == (GameInventory)e.docInvElement) return Loc.T("place_doc");
            }
            try
            {
                var parent = inv.GetParentItem();
                if (parent != null)
                {
                    // A machine or gun has several places, each captioned ("Blender, Container"; "Peacemaker Heavy SMG, Rail").
                    string own = Name(parent), slot = Nav.PixelWalk.SlotName(inv);
                    return string.IsNullOrEmpty(slot) || slot.Equals(own, StringComparison.OrdinalIgnoreCase) ? own : own + ", " + slot;
                }
            }
            catch { }
            return "";
        }

        public static string Where(GameItem it) => it?.parentInventory != null ? PlaceName(it.parentInventory) : "";

        /// <summary>Visible container and machine windows the player opened (not the store's permanent ones), newest first.</summary>
        public static List<PixelWindow> OpenContainers()
        {
            var list = new List<PixelWindow>();
            var wh = WindowsHandler.current;
            var st = StoreUIManager.Instance;
            if (wh == null || st == null) return list;
            foreach (var w in wh.visibleWindows)
            {
                if (w == null || !w.IsVisible() || (st.IsInnateWindow(w) && !IsPopupWindow(w))) continue;
                list.Add(w);
            }
            list.Sort((a, b) => b.focusStamp.CompareTo(a.focusStamp));
            return list;
        }

        /// <summary>Built-in windows that pop up over the store (choices, the night's backpack, vending machines), unlike the always-shown places.</summary>
        public static bool IsPopupWindow(PixelWindow w)
        {
            var e = EmporiumEntry.Instance;
            if (e == null) return false;
            bool outside = MapUIManager.Instance != null && MapUIManager.Instance.isOutside;
            // Outside, the night's window is read as places (ground, pockets, backpack); back in the store it pops up.
            return w == e.responseWindow || w == e.responseWindowClosable || (w == e.afterhourWindow && !outside) || w == e.hirelingWindow
                   || w == e.vendingMachineWindow || w == e.vendingFountainWindow;
        }

        public static bool IsResponseWindow(PixelWindow w)
        {
            var e = EmporiumEntry.Instance;
            return e != null && (w == e.responseWindow || w == e.responseWindowClosable);
        }

        public static string WindowName(PixelWindow w)
        {
            if (w == null) return "";
            if (!string.IsNullOrEmpty(w.titleString)) return TextClean.Clean(w.titleString);
            try
            {
                if (w.parentItems != null && w.parentItems.Count > 0 && w.parentItems[0] != null) return Name(w.parentItems[0]);
            }
            catch { }
            return Loc.T("place_container");
        }

        // ---------------------------------------------------------------- moving

        public static bool CanTake(GameItem it, out string why)
        {
            why = null;
            if (it == null) { why = Loc.T("move_nothing"); return false; }
            if (!it.MayRemove() || it.MaxNumRemove() < 1)
            {
                why = GeneralHelper.IsItemLocked(it) ? Loc.T("item_locked") : Loc.T("move_cannot_take");
                return false;
            }
            return true;
        }

        /// <summary>Move the stack (or amount units of it, as the game's Alt/Shift drag does) into a place. Returns how
        /// many units moved.</summary>
        public static int MoveTo(GameItem it, GraphNodeStorage node, int amount = -1)
        {
            if (it == null || node == null) return 0;
            if (node is GameInventory gi && !GeneralHelper.MayPlayerInsertInto(gi)) return 0;
            int before = it.unitCount;
            int want = amount > 0 ? Math.Min(amount, before) : before;
            var parent = it.parentInventory;
            int left;
            try { left = GraphUtils.TryAcceptAll(node, it, want); }
            catch (Exception ex) { Log.Warn("Move failed: " + ex.Message); return 0; }
            int moved = want == before && it.parentInventory != parent ? before : Math.Max(0, want - Math.Max(0, left));
            if (moved > 0) { Sound(it); Tablet.NoteMove(); }
            return moved;
        }

        public static bool CanAccept(GraphNodeStorage node, GameItem it)
        {
            try
            {
                if (node is GameInventory gi && !GeneralHelper.MayPlayerInsertInto(gi)) return false;
                if (ReferenceEquals(node, it.parentInventory)) return false;
                return GraphUtils.CanAccept(node, it);
            }
            catch { return false; }
        }

        internal static void Sound(GameItem it)
        {
            try { AudioManager.Instance.TryPlayOne(it.soundDragStart, it.soundDragEnd); } catch { }
        }

        /// <summary>
        /// The game's Ctrl / Shift / Alt + click quick moves (ItemQuickTransferHandler, ItemQuickTransferAltHandler,
        /// ItemQuickTransferAltHandler1), ported decision for decision with the item given instead of the one under
        /// the mouse. mode 0 = to inventory (Ctrl), 1 = to display case (Shift), 2 = to counter (Alt).
        /// </summary>
        public static void QuickMove(GameItem it, int mode)
        {
            var e = EmporiumEntry.Instance;
            if (e == null || it == null) return;
            if (!CanTake(it, out string why)) { SpeechOut.Focus(why); return; }
            var before = it.parentInventory;
            PixelWindow parentWindow = null;
            try { parentWindow = Node(it) != null ? Node(it).FindParentWindow() : null; } catch { }
            bool outside = MapUIManager.Instance != null && MapUIManager.Instance.isOutside;
            bool owned = Owned(it);
            Sound(it);
            Tablet.NoteMove();

            if (it.IsTag(GameCharacterItem.TAG_NOT_PURCHASED) && parentWindow != null)
            {
                foreach (GameInventory inv in GraphUtils.FindChildrenType<GameInventory>(parentWindow))
                    if (inv != it.parentInventory && inv.TryFindOneValidInventorySlot(it) != null) { GraphUtils.TryAcceptOnce(inv, it); break; }
            }
            else if (mode == 0)
            {
                if (ActiveContainer(parentWindow, it, e.invWindow) is PixelWindow target) GraphUtils.InsertToActiveContainer(target, it);
                else if (parentWindow == e.invWindow) GraphUtils.TryAcceptOnce(e.backInvWindow, it);
                else if (parentWindow == e.backInvWindow || parentWindow == e.frontInvWindow)
                {
                    if (owned) GraphUtils.TryAcceptOnce(outside ? e.afterhourWindow : e.invWindow, it);
                    else GraphUtils.TryAcceptOnce(parentWindow == e.backInvWindow ? e.frontInvWindow : e.backInvWindow, it);
                }
                else if (parentWindow == e.showcaseWindow) GraphUtils.TryAcceptOnce(e.invWindow, it);
                else if (parentWindow == e.afterhourWindow)
                {
                    if (e.backInvWindow.IsVisible()) GraphUtils.TryAcceptOnce(e.backInvWindow, it);
                    else if (outside && it.parentInventory == (GameInventory)e.afterhourInventory)
                    {
                        // What a sighted player drags off the ground: into the backpack, else a pocket.
                        // The backpack's inside before the pockets (the list itself follows the screen: pocket, bag, pocket).
                        var places = StorePlaces().Where(p => !ReferenceEquals(p.Node, e.afterhourInventory))
                            .OrderByDescending(p => p.Holder != null).ToList();
                        foreach (var p in places)
                            if (CanAccept(p.Node, it) && MoveTo(it, p.Node) > 0) break;
                    }
                }
                else GraphUtils.TryAcceptOnce(outside ? e.afterhourWindow : e.invWindow, it);
            }
            else if (mode == 1)
            {
                if (parentWindow == e.invWindow) GraphUtils.TryAcceptOnce(e.showcaseWindow, it);
                else if (parentWindow == e.backInvWindow || parentWindow == e.frontInvWindow)
                {
                    if (owned && !outside) GraphUtils.TryAcceptOnce(e.showcaseWindow, it);
                }
                else if (ActiveContainer(parentWindow, it, e.showcaseWindow) is PixelWindow target) GraphUtils.InsertToActiveContainer(target, it);
                else if (parentWindow != e.afterhourWindow && owned && !outside) GraphUtils.TryAcceptOnce(e.showcaseWindow, it);
            }
            else
            {
                if (parentWindow == e.invWindow) GraphUtils.TryAcceptOnce(e.backInvinvElement, it);
                else if (owned && !outside && ActiveContainer(parentWindow, it, e.backInvWindow) is PixelWindow target) GraphUtils.InsertToActiveContainer(target, it);
                else if (parentWindow == e.frontInvWindow || parentWindow == e.showcaseWindow) GraphUtils.TryAcceptOnce(e.backInvinvElement, it);
                else if (parentWindow == e.afterhourWindow) { if (e.backInvWindow.IsVisible()) GraphUtils.TryAcceptOnce(e.backInvinvElement, it); }
                else if (!outside) GraphUtils.TryAcceptOnce(e.backInvinvElement, it);
            }
            // Sent to the place it is already in: not "no room there".
            if (it.parentInventory == before && before != null && before == (GameInventory)(mode == 1 ? e.showcaseElement : mode == 2 ? e.backInvinvElement : null))
            {
                SpeechOut.Focus(Loc.T("move_already", Name(it), PlaceName(before)));
                return;
            }
            ReportMove(it, before);
        }

        /// <summary>GraphUtils.CanInsertToActiveContainer without its null dereference: the open container window that would take the item.</summary>
        private static PixelWindow ActiveContainer(PixelWindow parentWindow, GameItem it, PixelWindow compare)
        {
            if (compare != parentWindow || WindowsHandler.current == null) return null;
            PixelWindow w = null;
            try { w = WindowsHandler.current.visibleWindows.FindLast(x => x != parentWindow && (x.TryFindOneValidInventorySlot(it)?.IsValid() ?? false)); }
            catch { }
            if (w == null || !w.canMove || StoreUIManager.Instance.IsInnateWindow(w)) return null;
            return w;
        }

        public static void ReportMove(GameItem it, GameInventory before)
        {
            if (it == null) return;
            if (it.parentInventory != before && it.parentInventory != null)
                SpeechOut.Focus(Loc.T("move_done", Name(it), PlaceName(it.parentInventory)));
            else if (it.parentInventory == null)
                SpeechOut.Focus(Loc.T("move_done", Name(it), ""));
            else
                SpeechOut.Focus(Loc.T("move_nowhere", Name(it)));
        }

        /// <summary>
        /// Drop the item on another item the way a mouse drop does: into it if it is a container that takes it, else
        /// onto its stack, else use it on it. Returns a spoken description of what happened.
        /// </summary>
        public static string DropOn(GameItem held, GameItem target, int amount = -1)
        {
            if (held == null || target == null || held == target) return Loc.T("move_same");
            int count = held.MaxNumRemove();
            if (amount > 0 && amount < count) count = amount;
            int want = count;
            var before = held.parentInventory;
            try
            {
                if (GeneralHelper.MayPlayerInsertInto(target) && target.MayHaveValidInventorySlot(held))
                {
                    for (int i = 0; i < 40 && count > 0; i++)
                    {
                        var slot = target.TryFindOneValidInventorySlot(held);
                        if (slot == null || slot.numTransfer < 1) break;
                        count -= slot.TryAcceptOnce(count);
                    }
                    if (held.parentInventory != before) { Sound(held); return Loc.T("move_into", Name(held), Name(target)); }
                    if (count < want) { Sound(held); return Loc.T("move_part_into", want - count, Name(held), Name(target)); }
                }
                if (target.MayStack(held))
                {
                    var slot = target.GetStackSlot(held);
                    int took = slot != null ? slot.TryAcceptOnce(count) : 0;
                    if (took > 0)
                    {
                        Sound(held);
                        bool rest = Alive(held) && held.parentInventory == before && held.unitCount > 0;
                        return rest ? Loc.T("move_part_stacked", took, Name(held), Name(target)) : Loc.T("move_stacked", Name(held), Name(target));
                    }
                }
                if (held.MayTarget(target) && held.CanTarget(target))
                {
                    // Names first: using an item can rename it ("Water Testing Strip (Used)").
                    string heldName = Name(held), targetName = Name(target);
                    ItemBehaviourManager.current.Target(held, target);
                    if (held.MayTarget(target) && held.CanTarget(target)) held.Target(target);
                    return Loc.T("move_used_on", heldName, targetName);
                }
            }
            catch (Exception ex) { Log.Warn("Drop failed: " + ex); }
            finally
            {
                try { if (held.parentInventory == null) held.Destroy(); } catch { }
            }
            string why = RefusalReason(held, target, null);
            return Loc.T("move_drop_refused", Name(held), Name(target)) + (why != null ? " " + why : "");
        }

        /// <summary>Why a drop is refused, in the game's own drag tooltip words (ItemMouseDragHandler): a locked module
        /// bay, an incompatible machine, or a container the item does not fit. Null when the game shows no reason.</summary>
        public static string RefusalReason(GameItem held, GameItem target, GameInventory inv)
        {
            string Text(RichText rt) => rt == null ? null : TextClean.Clean(rt.richTextForeground ?? rt.nakedText);
            try
            {
                var m = MachineHelper.GetLockedModuleBayMachine(held, target, inv);
                if (m != null) return Text(MachineHelper.CreateLockedModuleBayDragTooltip(new RichTextBuilder(60), held, m));
                var bad = MachineDnaManipulator.GetIncompatibleDragTarget(held, target, inv, out string reason);
                if (bad != null) return Text(MachineDnaManipulator.CreateIncompatibleDragTooltip(new RichTextBuilder(60), held, bad, reason));
                // A window with several slots (a gun) is asked as a whole: the slot named by the move need not be the part's own.
                var owner = target ?? inv?.GetParentItem();
                string taken = TakenSlot(held, owner);
                if (taken != null) return taken;
                string growth = RefusedGrowth(held, (GraphNodeStorage)owner ?? inv);
                if (growth != null) return growth;
                if (target != null && GeneralHelper.MayPlayerInsertInto(target) && target.MayHaveValidInventorySlot(held))
                    return Text(RichTextGenerator.InsertItemInOtherItem(held, target, false, new RichTextBuilder(60)));
            }
            catch (Exception ex) { RateLimited.Warn("refusal", "Refusal reason failed: " + ex.Message); }
            return null;
        }

        private static readonly string[] OneSlotMods = { GunModHelper.MOD_STOCK_TAG, GunModHelper.MOD_RAIL_TAG, GunModHelper.MOD_UNDER_RAIL_TAG, GunModHelper.MOD_BARREL_TAG, GunModHelper.MOD_MAGAZINE_TAG };

        /// <summary>A gun part whose slot already holds another part (the special slots are three, so they do not count).</summary>
        private static string TakenSlot(GameItem held, GameItem gun)
        {
            if (held == null || gun == null) return null;
            foreach (string tag in OneSlotMods)
            {
                if (!held.IsTag(tag)) continue;
                foreach (var part in GraphUtils.FindChildrenType<GameItem>(gun, i => i != held && i.IsTag(tag), _ => true))
                    return Loc.T("refused_taken", Name(part));
            }
            return null;
        }

        /// <summary>A part that makes its gun (or container) bigger is refused when the bigger shape does not fit where the
        /// gun lies: the game paints the cells it would need in red (ItemMouseDragHandler.ShowRefusedGrowth).</summary>
        private static string RefusedGrowth(GameItem held, GraphNodeStorage node)
        {
            if (held == null || node == null) return null;
            GameInventory.RefusedGrowth r;
            GameInventory.BeginGrowthProbe();
            try { node.TryFindOneValidInventorySlot(held); }
            finally { r = GameInventory.EndGrowthProbe(); }
            if (r?.neededShape == null || r.parentItem?.parentInventory == null) return null;
            return Loc.T("refused_growth", Name(r.parentItem), r.neededShape.globalWidth, r.neededShape.globalHeight, PlaceName(r.parentItem.parentInventory));
        }

        /// <summary>What dropping the held item on the target would do, for the target-aware focus label.</summary>
        public static string DropPreview(GameItem held, GameItem target)
        {
            if (held == null || target == null) return null;
            if (held == target) return Loc.T("drop_self");
            try
            {
                if (GeneralHelper.MayPlayerInsertInto(target) && target.MayHaveValidInventorySlot(held) && target.TryFindOneValidInventorySlot(held) is SlotMarker s && s.numTransfer > 0)
                    return Loc.T("drop_into");
                if (target.MayStack(held) && target.GetStackSlot(held) != null) return Loc.T("drop_stack");
                if (held.MayTarget(target) && held.CanTarget(target)) return Loc.T("drop_use");
            }
            catch { }
            string why = RefusalReason(held, target, null);
            return Loc.T("drop_invalid") + (why != null ? ": " + why : "");
        }

        private static bool SafeLocked(GameItem it)
        {
            try { return it != null && LockHelper.IsCurrentlyLocked(it); } catch { return false; }
        }

        /// <summary>"Received: ...", grouped by where each one ended up, in the order given.</summary>
        public static void SayReceived(IEnumerable<GameItem> got)
        {
            var byPlace = new Dictionary<string, List<string>>();
            var order = new List<string>();
            foreach (var it in got)
            {
                if (it == null || it.parentInventory == null) continue;
                string place = Where(it);
                if (!byPlace.TryGetValue(place, out var names)) { byPlace[place] = names = new List<string>(); order.Add(place); }
                names.Add(Name(it));
            }
            foreach (var place in order)
                SpeechOut.Event(string.IsNullOrEmpty(place) ? Loc.T("barter_got", CountedNames(byPlace[place]))
                    : Loc.T("barter_got_in", CountedNames(byPlace[place]), place));
        }

        /// <summary>Everything lying in the store's places, with its count: taken before a use or an activation, so that
        /// what it yields (a cut wire, scrap, an unpacked box) can be said: a sighted player sees it appear.</summary>
        public static Dictionary<GameItem, int> Holdings()
        {
            var d = new Dictionary<GameItem, int>();
            try
            {
                foreach (var p in StorePlaces())
                    if (p.Node is GameInventory inv && inv.childItems != null)
                        foreach (var it in inv.childItems) if (it != null) d[it] = it.unitCount;
            }
            catch { }
            return d;
        }

        public static void SayGains(Dictionary<GameItem, int> before)
        {
            var got = new List<GameItem>();
            foreach (var kv in Holdings())
            {
                before.TryGetValue(kv.Key, out int had);
                // A bigger stack counts once per unit gained, up to a handful; CountedNames groups them.
                for (int i = had; i < kv.Value && i < had + 99; i++) got.Add(kv.Key);
            }
            if (got.Count > 0) SayReceived(got);
        }

        /// <summary>Use the item on another (the context menu's Use, then a click on the target).</summary>
        public static string UseOn(GameItem a, GameItem b)
        {
            if (a == null || b == null) return Loc.T("move_nothing");
            if (a == b)
            {
                if (a.MayActivateSlotItem() && a.CanActivateSlotItem()) { a.ActivateSlotItem(); return Loc.T("act_activated", Name(a)); }
                return Loc.T("act_not_now");
            }
            try
            {
                bool ok = a.MayTarget(b) && a.CanTarget(b);
                // A lock answers a wrong key or keycard only with a two-beep sound (LockHelper.TryOpenLock): compare.
                bool wasLocked = SafeLocked(b);
                // Names first: using an item can rename it ("Water Testing Strip (Used)").
                string aName = Name(a), bName = Name(b);
                ItemBehaviourManager.current.Target(a, b);
                if (a.MayTarget(b) && a.CanTarget(b)) a.Target(b);
                if (!ok) return Loc.T("use_refused", aName, bName);
                if (wasLocked) return Loc.T(SafeLocked(b) ? "use_still_locked" : "use_unlocked", aName, bName);
                return Loc.T("move_used_on", aName, bName);
            }
            catch (Exception ex) { Log.Warn("Use failed: " + ex); return Loc.T("nav_failed"); }
        }
    }
}
