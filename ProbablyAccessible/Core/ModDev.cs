#if DEV
using System;
using System.IO;
using System.Linq;
using System.Text;
using ProbablyAccessible.Speech;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProbablyAccessible.Core
{
    /// <summary>
    /// Development only (DEV builds): a command file polled once a second so test scripts can drive the mod without
    /// window focus, plus a UI tree dump. Never in the release build.
    /// Commands (one per line in dev-cmd.txt next to the plugin): dump, state, nav KEY, say TEXT.
    /// </summary>
    internal static class ModDev
    {
        private static float _next;
        private static string CmdPath => Path.Combine(Log.PluginDir, "dev-cmd.txt");

        public static void Tick()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.5f;
            if (!File.Exists(CmdPath)) return;
            string[] lines;
            try { lines = File.ReadAllLines(CmdPath); File.Delete(CmdPath); }
            catch { return; }
            foreach (var raw in lines)
            {
                string l = raw.Trim();
                if (l.Length == 0) continue;
                try { Run(l); }
                catch (Exception ex) { Log.Warn("dev cmd '" + l + "' failed: " + ex); }
            }
        }

        private static void Run(string l)
        {
            string cmd = l.Split(' ')[0].ToLowerInvariant();
            string arg = l.Length > cmd.Length ? l.Substring(cmd.Length).Trim() : "";
            switch (cmd)
            {
                case "dump": Dump(arg); break;
                case "state": State(); break;
                case "say": SpeechOut.Say(arg); break;
                case "eval": Eval(arg); break;
                case "sprites": Sprites(arg); break;
                case "give": Give(arg); break;
                case "givestack":
                {
                    // givestack <item id> <n>: one stack of n units (for testing stack splitting).
                    var gp = arg.Split(' ');
                    var st = DirectoryMaster.Item(gp[0]);
                    if (st == null) { Log.Warn("givestack: no item " + gp[0]); break; }
                    st.unitCount = gp.Length > 1 ? int.Parse(gp[1]) : 10;
                    GeneralHelper.SetItemOwned(st, true);
                    EmporiumEntry.Instance.backInvinvElement.TryFindOneValidInventorySlot(st)?.AcceptUnchecked(); // unchecked: the counter itself would split it
                    Log.Info("givestack: " + st.unitCount + " x " + gp[0]);
                    break;
                }
                // postest [tries] [id filter]: every position of every item against the game's own checks (PositionTest.cs).
                case "postest": PositionTest.Start(arg); break;
                // drain: every battery of the inventory and the counter to 1 (to see what charges them overnight).
                case "drain":
                    foreach (var grid in new GameInventory[] { EmporiumEntry.Instance.invElement, EmporiumEntry.Instance.backInvinvElement })
                        foreach (var bat in grid.childItems) if (bat.IsTag("power_source_item")) { bat.ModifyTag("power_source_item_energy", st => st.Enable().SetInt(1)); bat.Validate(); }
                    Log.Info("drain: done"); break;
                // giveeffect <module id> <effect id>: a module with that effect (MODULE_EFFECT_TOP_MOUNT, ..._RECEIVER, NODE_EFFECT_SUPPORT).
                case "giveeffect":
                {
                    var ge = arg.Split(' ');
                    var mod = DirectoryMaster.Item(ge[0]);
                    GeneralHelper.SetItemOwned(mod, true);
                    ModuleEffectHelper.AddEffectToModule(mod, ge[1]);
                    EmporiumEntry.Instance.TryAddToPlayerInv(mod);
                    Log.Info("giveeffect: " + arg); break;
                }
                // clearstore: destroys everything in the inventory and on your side of the counter (room to test in; test saves only).
                case "clearstore":
                    foreach (var grid in new GameInventory[] { EmporiumEntry.Instance.invElement, EmporiumEntry.Instance.backInvinvElement })
                        foreach (var gone in grid.childItems) { grid.Expel(gone); gone.Destroy(); }
                    Log.Info("clearstore: done"); break;
                // givestolen <id> <heat>: a stolen item of yours.
                case "givestolen":
                {
                    var gs = arg.Split(' ');
                    var hot = DirectoryMaster.Item(gs[0]);
                    GeneralHelper.SetItemOwned(hot, true);
                    StolenHelper.InitStolenItem(hot, int.Parse(gs[1]));
                    EmporiumEntry.Instance.TryAddToPlayerInv(hot);
                    Log.Info("givestolen: " + arg); break;
                }
                case "shapes": PositionTest.Shapes(); break; // items whose shape has gaps, and in how many shapes each can lie
                case "flag": Flag(arg); break;
                case "fill": Fill(arg); break;
                case "cash": PlayerStore.Instance.playerCash += int.Parse(arg); break;
                case "favor": PlayerStore.Instance.wildFavor += int.Parse(arg); break;
                case "wild": WildNetworkUI.Open(); break;
                case "commissary": CommissaryUIManager.Instance.OpenUI(); break;
                case "shotgun": PlayerStore.Instance.isShootingUnlocked = true; Shotgun.LoadShotgun(); break;
                case "next": NextClient(arg); break;
                // deco [theme]: own a set of store decorations (xmas).
                case "deco": Log.Info("deco: " + StoreDecorationHelper.UnlockTheme(arg.Length > 0 ? arg : "xmas")); break;
                // toybox <item id>: a box like Lou's, still unopened, with that item in it, on the customer's counter.
                case "toybox":
                {
                    var box = LouToyBoxHelper.CreateToyBox();
                    var toy = DirectoryMaster.Item(arg);
                    if (toy != null) { GeneralHelper.SetItemOwned(toy, true); Log.Info("toybox: not placed " + GraphUtils.TryAcceptAll(box, toy)); }
                    GeneralHelper.SetItemOwned(box, true);
                    Log.Info("toybox: box not placed " + GraphUtils.TryAcceptAll(EmporiumEntry.Instance.frontInvinvElement, box));
                    break;
                }
                // modloc: register a night location the way a game mod does, with a panel built by the game's window builder.
                case "modloc":
                    ModHelper.AddAfterhourLocation("devtest", "devtest_place", () => "Test Rooftop", buildPanel: b =>
                    {
                        b.AddLabel("A quiet rooftop.");
                        b.AddButton("Look around", () => Log.Info("modloc: looked around"));
                    });
                    break;
                // modcfg <mod id>: give an installed mod one setting of each kind, as its code would (for its settings window).
                case "modcfg":
                {
                    var c = ModConfig.For(arg);
                    c.Define("lit", true, "Lamp", () => "Lamp lit", () => "Whether the lamp starts lit.");
                    c.Define("watts", 40, "Lamp", () => "Power", 10, 100, requiresRestart: true);
                    c.Define("colour", "red", "Shade", () => "Shade colour", new[] { "red", "green", "blue" });
                    c.Define("label", "Lamp", "Shade", () => "Name on the shade");
                    break;
                }
                // waiting <mob|sec|hitman|cartel|lou>: the morning visitor already at the counter (most end the run).
                case "waiting": PlayerStore.Instance.SetupWaitingClient(arg.Length > 0 ? arg : "lou"); break;
                // hint <bargain|bargain2|nightly> [off]: the tutorial hints that sit on a tablet (open the tablet to hear them).
                case "hint": Log.Info("hint: " + TutorialUIManager.Instance.ShowTabletHintForDebug(arg.Split(' ')[0], !arg.EndsWith(" off"))); break;
                // lottery <matches>: a drawn ticket with that many winning numbers (the game's own debug init).
                case "lottery":
                {
                    var t = DirectoryMaster.Item("lottery_ticket");
                    LotteryHelper.InitLotteryTicketDebug(t, "03 11 19 27 35 42", arg.Length > 0 ? int.Parse(arg) : 3);
                    GeneralHelper.SetItemOwned(t, true);
                    EmporiumEntry.Instance.TryAddToPlayerInv(t);
                    break;
                }
                // The revolution's bomb: countdown, then the real game over (ends the run: back up the save first).
                case "bomb": StoreUIManager.Instance.TriggerBombing(arg.Length > 0 ? arg : "bombed"); break;
                // Only the game-over screen (no stats, analytics or ending effects): to test the mod's reading of it.
                case "gameover":
                {
                    var g = GameEnding.Get(arg.Length > 0 ? arg : "rent") ?? GameEnding.Get("rent");
                    GameOverUIManager.Instance.SetEnding(arg.Length > 0 ? arg : "rent");
                    GameOverUIManager.Instance.DisplayUI(g.GetTitle(), g.GetDescription(), g.victory);
                    break;
                }
            }
        }

        /// <summary>give &lt;item id&gt; [count]: owned copies into the back counter or the inventory (testing tools).</summary>
        private static void Give(string arg)
        {
            var parts = arg.Split(' ');
            int n = parts.Length > 1 ? int.Parse(parts[1]) : 1;
            for (int i = 0; i < n; i++)
            {
                var it = DirectoryMaster.Item(parts[0]);
                if (it == null) { Log.Warn("give: no item " + parts[0]); return; }
                GeneralHelper.SetItemOwned(it, true);
                EmporiumEntry.Instance.TryAddToPlayerInv(it);
            }
            Log.Info("give: " + n + " x " + parts[0]);
        }

        /// <summary>next &lt;factory&gt; [int args]: puts a client made by one of the game's static StoreClient factories
        /// (CreateInspectionClient, CreateLoanSharkIntro, ...) first in today's queue. Rare visitors on demand.</summary>
        private static void NextClient(string arg)
        {
            var parts = arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return;
            foreach (var t in typeof(StoreClient).Assembly.GetTypes())
            {
                if (!t.Name.StartsWith("StoreClient") && !t.Name.EndsWith("Helper")) continue;
                foreach (var m in t.GetMethods(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
                {
                    if (m.Name != parts[0] || m.ReturnType != typeof(StoreClient)) continue;
                    var ps = m.GetParameters();
                    var args = new object[ps.Length];
                    for (int i = 0; i < ps.Length; i++)
                    {
                        string s = i + 1 < parts.Length ? parts[i + 1] : null;
                        var pt = ps[i].ParameterType;
                        if (s == null) args[i] = ps[i].HasDefaultValue ? ps[i].DefaultValue : (pt.IsValueType ? Activator.CreateInstance(pt) : null);
                        else if (pt == typeof(int)) args[i] = int.Parse(s);
                        else if (pt == typeof(bool)) args[i] = s == "true";
                        else args[i] = s;
                    }
                    var c = m.Invoke(null, args) as StoreClient;
                    PlayerStore.Instance.storeClientManager.AddNextClient(c);
                    Log.Info("next: " + t.Name + "." + m.Name + " -> " + c?.identifier);
                    return;
                }
            }
            Log.Warn("next: no factory " + parts[0]);
        }

        /// <summary>flag &lt;PlayerStore bool field&gt; [true|false]: progression switches (isBargainIntroduced...).</summary>
        private static void Flag(string arg)
        {
            var parts = arg.Split(' ');
            var f = typeof(PlayerStore).GetField(parts[0], System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            if (f == null || f.FieldType != typeof(bool)) { Log.Warn("flag: no bool field " + parts[0]); return; }
            bool v = parts.Length < 2 || parts[1] != "false";
            f.SetValue(PlayerStore.Instance, v);
            Log.Info("flag: " + parts[0] + " = " + v);
        }

        private static void State()
        {
            var sb = new StringBuilder();
            sb.AppendLine("screen=" + (Nav.Navigator.Current?.Key ?? "none"));
            sb.AppendLine("section=" + Nav.Navigator.FocusedSection?.SafeName());
            sb.AppendLine("item=" + Nav.Navigator.FocusedItem?.SafeLabel());
            File.WriteAllText(Path.Combine(Log.PluginDir, "dev-state.txt"), sb.ToString());
        }

        /// <summary>Exports every client portrait in SpriteDict as PNG (to write appearance descriptions from). Dev only.</summary>
        private static void Sprites(string dir)
        {
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Log.PluginDir, "sprites");
            System.IO.Directory.CreateDirectory(dir);
            var d = SpriteDict.Instance;
            if (d == null || d.spriteDictionary == null) { Log.Warn("no SpriteDict"); return; }
            int n = 0;
            var index = new StringBuilder();
            foreach (var kv in d.spriteDictionary)
            {
                var sp = kv.Value;
                if (sp == null) continue;
                var tex = sp.texture;
                var r = sp.textureRect;
                var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(tex, rt);
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var outTex = new Texture2D((int)r.width, (int)r.height, TextureFormat.ARGB32, false);
                outTex.ReadPixels(new Rect(r.x, r.y, r.width, r.height), 0, 0);
                outTex.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                File.WriteAllBytes(Path.Combine(dir, kv.Key + ".png"), outTex.EncodeToPNG());
                UnityEngine.Object.Destroy(outTex);
                index.AppendLine(kv.Key);
                n++;
            }
            // Which pool each key belongs to (faction, gender).
            foreach (var f in typeof(SpriteDict).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public))
            {
                if (f.FieldType != typeof(System.Collections.Generic.List<SpriteDict.SpriteEntry>)) continue;
                var list = f.GetValue(d) as System.Collections.Generic.List<SpriteDict.SpriteEntry>;
                if (list == null) continue;
                foreach (var e in list) index.AppendLine("pool " + f.Name + " " + e.key);
            }
            File.WriteAllText(Path.Combine(dir, "index.txt"), index.ToString());
            Log.Info("exported " + n + " sprites to " + dir);
        }

        /// <summary>Half-fill every liquid container on the player's counter with liquid number N of Liquid.Liquids
        /// ("fill 0" water, "fill 0 2" half water half liquid 2).</summary>
        private static void Fill(string arg)
        {
            var ids = new System.Collections.Generic.List<int>();
            foreach (var a in (arg ?? "0").Split(' ')) if (int.TryParse(a, out int n)) ids.Add(n);
            if (ids.Count == 0) ids.Add(0);
            foreach (var it in EmporiumEntry.Instance.backInvinvElement.childItems)
            {
                if (it == null || !it.IsTag("LIQUID_CONTAINER_TAG")) continue;
                int cap = it.ReadTagInt("LIQUID_CONTAINER_CAPACITY");
                foreach (var lq in Liquid.Liquids) it.ModifyTag(lq.currentPart, st => st.Enable().SetInt(0));
                foreach (int i in ids)
                    if (i >= 0 && i < Liquid.Liquids.Count)
                        it.ModifyTag(Liquid.Liquids[i].currentPart, st => st.Enable().SetInt(cap / 2 / ids.Count));
            }
        }

        private static void Eval(string what)
        {
            var sb = new StringBuilder();
            foreach (var w in WindowsHandler.current?.visibleWindows ?? new System.Collections.Generic.List<PixelWindow>())
            {
                string field = "";
                if (EmporiumEntry.Instance != null)
                    foreach (var f in typeof(EmporiumEntry).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
                        if (f.FieldType == typeof(PixelWindow) && f.GetValue(EmporiumEntry.Instance) == w) field = f.Name;
                sb.AppendLine("pixelwindow " + w.titleString + " field=" + field + " stamp=" + w.focusStamp + " canMove=" + w.canMove + " innate=" + StoreUIManager.Instance?.IsInnateWindow(w));
            }
            if (CustomUIManager.Instance != null)
                foreach (var w in CustomUIManager.Instance.windowOrder)
                    sb.AppendLine("customwindow " + w.id + " layer=" + w.layerId + " visible=" + w.IsVisible + " alive=" + w.IsAlive);
            if (EmporiumEntry.Instance != null)
                foreach (var f in typeof(EmporiumEntry).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
                {
                    if (!typeof(GameInventory).IsAssignableFrom(f.FieldType)) continue;
                    var inv = f.GetValue(EmporiumEntry.Instance) as GameInventory;
                    if (inv?.childItems == null) continue;
                    var names = new System.Collections.Generic.List<string>();
                    foreach (var it in inv.childItems) if (it != null) names.Add(it.GetDisplayName() + "#" + it.identifier);
                    sb.AppendLine("inv " + f.Name + " (" + inv.GetType().Name + "): " + string.Join(", ", names));
                }
            File.WriteAllText(Path.Combine(Log.PluginDir, "dev-eval.txt"), sb.ToString());
        }

        /// <summary>Writes every active canvas (or the object named by arg) with components and texts.</summary>
        public static void Dump(string arg)
        {
            var sb = new StringBuilder();
            var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().ToList();
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (sc.isLoaded && sc != UnityEngine.SceneManagement.SceneManager.GetActiveScene()) roots.AddRange(sc.GetRootGameObjects());
            }
            // DontDestroyOnLoad objects
            var probe = new GameObject("probe");
            UnityEngine.Object.DontDestroyOnLoad(probe);
            roots.AddRange(probe.scene.GetRootGameObjects().Where(g => g != probe));
            UnityEngine.Object.Destroy(probe);
            foreach (var r in roots)
            {
                if (!string.IsNullOrEmpty(arg) && r.name != arg && r.transform.Find(arg) == null) continue;
                Walk(r.transform, 0, sb);
            }
            string path = Path.Combine(Log.PluginDir, "dev-dump.txt");
            File.WriteAllText(path, sb.ToString());
            Log.Info("UI dump written: " + path);
        }

        private static void Walk(Transform t, int depth, StringBuilder sb)
        {
            if (!t.gameObject.activeInHierarchy) return;
            sb.Append(' ', depth * 2).Append(t.name);
            var comps = t.GetComponents<Component>();
            foreach (var c in comps)
            {
                if (c == null || c is Transform || c is CanvasRenderer) continue;
                sb.Append(" [").Append(c.GetType().Name);
                if (c is TMP_Text tmp) sb.Append(" \"").Append((tmp.text ?? "").Replace("\n", "\\n")).Append('"');
                if (c is Selectable s && !s.interactable) sb.Append(" off");
                if (c is CanvasGroup cg) sb.Append(" a=").Append(cg.alpha.ToString("0.##"));
                if (c is Graphic gr) sb.Append(" col=").Append(ColorUtility.ToHtmlStringRGBA(gr.color)).Append(gr.enabled ? "" : " disabled");
                if (c is StoreUI su) sb.Append(" id=").Append(su.identifier);
                sb.Append(']');
            }
            sb.AppendLine();
            if (depth > 40) return;
            for (int i = 0; i < t.childCount; i++) Walk(t.GetChild(i), depth + 1, sb);
        }
    }
}
#endif
