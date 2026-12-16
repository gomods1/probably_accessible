#if DEV
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using ProbablyAccessible.Game;

namespace ProbablyAccessible.Core
{
    /// <summary>
    /// Development only: "postest [tries] [id filter]". For every item of the game, in each of the store's grids and every
    /// grid of the open windows: the positions offered are compared with a plain search through all squares and turns by
    /// the game's own check, then some are really used and what the mod said it would touch is compared with the game's
    /// own neighbours. Nothing is saved; run it on a test save and reload afterwards. Result: dev-postest.txt.
    /// </summary>
    internal static class PositionTest
    {
        private static List<string> _ids;
        private static int _i, _tries, _grids, _spots, _placed, _bad, _noShape;
        private static double _maxMs, _sumMs;
        private static string _maxWhat;
        private static readonly List<string> Out = new List<string>();
        private static readonly Random Rng = new Random(11);

        public static void Start(string arg)
        {
            var p = arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            _tries = p.Length > 0 ? int.Parse(p[0]) : 3;
            string filter = p.Length > 1 ? p[1] : "";
            _ids = DirectoryMaster.GetIdentifierList<GameItem>().Distinct().Where(x => x.Contains(filter)).ToList();
            _i = _grids = _spots = _placed = _bad = _noShape = 0; _maxMs = _sumMs = 0; Out.Clear();
            Log.Info("postest: " + _ids.Count + " items");
            Later.Run(0f, Slice);
        }

        public static void Shapes()
        {
            var l = new List<string>();
            foreach (string id in DirectoryMaster.GetIdentifierList<GameItem>().Distinct())
            {
                GameItem it = null;
                try { it = DirectoryMaster.Item(id); } catch { }
                if (it?.modifiedShape == null) continue;
                GeneralHelper.SetItemOwned(it, true);
                var g = new GameGridInventory(24, 24);
                var all = Spots.Find(it, g, -1);
                if (all.Count > 0 && !all[0].Full) l.Add(id + " " + all.Select(s => s.Width + "x" + s.Height + " " + s.Shape.orientation + (s.Shape.flipped ? "m" : "")).Distinct().Count() + " shapes, " + all[0].Width + "x" + all[0].Height + ", " + all[0].Cells.Count + " squares");
                try { it.Destroy(); } catch { }
            }
            File.WriteAllLines(Path.Combine(Log.PluginDir, "dev-shapes.txt"), l.ToArray());
            Log.Info("shapes: " + l.Count);
        }

        private static List<GameGridInventory> Grids()
        {
            var e = EmporiumEntry.Instance;
            var l = new List<GameGridInventory> { e.invElement as GameGridInventory, e.showcaseElement as GameGridInventory, e.backInvinvElement as GameGridInventory };
            foreach (var w in Items.OpenContainers())
                foreach (var inv in GraphUtils.FindChildrenType<GameInventory>(w)) if (inv is GameGridInventory g) l.Add(g);
            return l.Where(g => g != null).Distinct().ToList();
        }

        private static void Slice()
        {
            var sw = Stopwatch.StartNew();
            while (_i < _ids.Count && sw.ElapsedMilliseconds < 200)
            {
                string id = _ids[_i++];
                GameItem it = null;
                try { it = DirectoryMaster.Item(id); } catch (Exception ex) { Out.Add("cannot make " + id + ": " + ex.Message); }
                if (it == null) continue;
                try { One(id, it); }
                catch (Exception ex) { _bad++; Out.Add("EXCEPTION " + id + ": " + ex); }
                try { it.parentInventory?.Expel(it); it.Destroy(); } catch { }
            }
            if (_i < _ids.Count) { Later.Run(0f, Slice); return; }
            Out.Insert(0, string.Format("items {0}, item-grid pairs {1}, positions {2}, placed {3}, faults {4}, without a shape {5}; search: longest {6:0.0} ms ({7}), average {8:0.00} ms",
                _ids.Count, _grids, _spots, _placed, _bad, _noShape, _maxMs, _maxWhat, _sumMs / Math.Max(1, _grids)));
            File.WriteAllLines(Path.Combine(Log.PluginDir, "dev-postest.txt"), Out.ToArray());
            Log.Info("postest done: " + Out[0]);
        }

        private static HashSet<string> Plain(GameItem it, GameGridInventory g)
        {
            var l = new HashSet<string>();
            int m = Math.Max(it.modifiedShape.width, it.modifiedShape.height);
            foreach (bool f in new[] { false, true })
                for (int o = 0; o < 4; o++)
                    for (int y = -m; y < g.inventoryShape.height; y++)
                        for (int x = -m; x < g.inventoryShape.width; x++)
                        {
                            GridShape s = new GridShapeBuilder(it.modifiedShape).SetTransform(x, y, f, o);
                            if (g.TryInventorySlot(it, it.unitCount, s).numTransfer > 0) l.Add(Spots.Sign(s));
                        }
            return l;
        }

        private static string Neighbours(IEnumerable<(GameItem, int)> l) =>
            string.Join(" ", l.OrderBy(t => t.Item1.GetHashCode()).Select(t => t.Item1.GetHashCode() + ":" + t.Item2).ToArray());

        private static void One(string id, GameItem it)
        {
            GeneralHelper.SetItemOwned(it, true);
            if (it.modifiedShape == null) { _noShape++; return; }
            foreach (var g in Grids())
            {
                if (!Spots.May(it, g)) continue;
                _grids++;
                for (int t = 0; t <= _tries; t++)
                {
                    var sw = Stopwatch.StartNew();
                    var mine = Spots.Find(it, g, -1);
                    double ms = sw.Elapsed.TotalMilliseconds;
                    _sumMs += ms / (_tries + 1);
                    if (ms > _maxMs) { _maxMs = ms; _maxWhat = id + " in " + Items.PlaceName(g); }
                    // The plain search is slow: before the first move and after the last.
                    if (t == 0 || t == _tries)
                    {
                        var game = Plain(it, g);
                        if (it.parentInventory == g) game.Remove(Spots.Sign(it.modifiedShape));
                        var set = new HashSet<string>(mine.Select(s => Spots.Sign(s.Cells)));
                        if (t == 0) _spots += mine.Count;
                        if (set.Count != mine.Count) { _bad++; Out.Add("TWICE " + id + " in " + Items.PlaceName(g) + ": " + mine.Count + " listed, " + set.Count + " different"); }
                        if (!set.SetEquals(game)) { _bad++; Out.Add("DIFFERENT " + id + " in " + Items.PlaceName(g) + ": mod " + set.Count + ", game " + game.Count + (it.parentInventory == g ? ", already there" : "")); }
                    }
                    if (t == _tries || mine.Count == 0) break;
                    var spot = mine[Rng.Next(mine.Count)];
                    string said = Neighbours(spot.Touch), sign = Spots.Sign(spot.Cells), label = spot.Label();
                    int moved = Spots.Put(it, g, spot, -1, out var put);
                    if (moved < 1 || put != it || it.parentInventory != g) { _bad++; Out.Add("NOT PLACED " + id + " in " + Items.PlaceName(g) + ": " + label); break; }
                    _placed++;
                    string real = Neighbours(it.GetAdjacentGameItemsWithTouchingSides());
                    string near = string.Join(" ", it.FindAdjacentType<GameItem>().Where(o => o != it).Select(o => o.GetHashCode()).OrderBy(h => h).Select(h => h.ToString()).ToArray());
                    string saidNear = string.Join(" ", spot.Touch.Select(o => o.Item.GetHashCode()).OrderBy(h => h).Select(h => h.ToString()).ToArray());
                    var now = Spots.Current(it);
                    if (Spots.Sign(it.modifiedShape) != sign) { _bad++; Out.Add("ELSEWHERE " + id + ": " + label); }
                    else if (said != real || near != saidNear || Neighbours(now.Touch) != real) { _bad++; Out.Add("TOUCH " + id + ": said " + label + "; game " + real + " / " + near); }
                    if (now.Top != it.modifiedShape.IsTouchingTop() || now.Left != it.modifiedShape.IsTouchingLeft()) { _bad++; Out.Add("EDGE " + id + ": " + label); }
                }
                if (it.parentInventory == g) g.Expel(it);
            }
        }
    }
}
#endif
