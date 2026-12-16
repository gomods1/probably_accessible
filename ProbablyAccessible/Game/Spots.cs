using System;
using System.Collections.Generic;
using System.Text;
using ProbablyAccessible.Core;

namespace ProbablyAccessible.Game
{
    /// <summary>One position of an item in a grid: where, turned how, and everything it touches there.</summary>
    internal sealed class Spot
    {
        public GridShape Shape;
        /// <summary>Its top left square, counted from 1 (of the squares it fills, not of its picture's frame).</summary>
        public int Row, Column;
        public int Width, Height;
        /// <summary>Squares filled, as (x, y) in the grid.</summary>
        public List<(int X, int Y)> Cells;
        /// <summary>Items touched, with how many square edges are in contact.</summary>
        public readonly List<(GameItem Item, int Sides)> Touch = new List<(GameItem, int)>();
        public bool Top, Left, Right, Bottom;
        /// <summary>The item fits its grid in more than one shape, so each position says its own.</summary>
        public bool SayShape;

        public string Key => Shape.minX + "," + Shape.minY + "," + Shape.orientation + "," + (Shape.flipped ? 1 : 0);
        public bool Full => Cells.Count == Width * Height;
        public bool TouchesNothing => Touch.Count == 0 && !Top && !Left && !Right && !Bottom;

        /// <summary>"Energy Cell (along 2 squares), Rat ×2, top edge"; null when it touches nothing.</summary>
        public string TouchText()
        {
            var l = new List<string>();
            foreach (var (i, n) in Touch) l.Add(n > 1 ? Loc.T("item_touch_sides", Items.Name(i), n) : Items.Name(i));
            string items = Items.CountedNames(l);
            var all = new List<string>();
            if (items.Length > 0) all.Add(items);
            if (Top) all.Add(Loc.T("edge_top"));
            if (Bottom) all.Add(Loc.T("edge_bottom"));
            if (Left) all.Add(Loc.T("edge_left"));
            if (Right) all.Add(Loc.T("edge_right"));
            return all.Count == 0 ? null : string.Join(", ", all.ToArray());
        }

        /// <summary>The touch text as a sentence.</summary>
        public string Touches()
        {
            string t = TouchText();
            return t == null ? Loc.T("pos_touches_nothing") : Loc.T("pos_touches", t);
        }

        public string Place() => Loc.T("pos_at", Row, Column);

        public string Label()
        {
            string l = Touches() + " " + Place();
            if (!SayShape) return l;
            l += ", " + Loc.T("pos_size", Width, Height);
            // Only a shape with gaps looks different when it is turned half round or mirrored.
            if (!Full)
            {
                l += ", " + Loc.T("turn_" + Shape.orientation % 4);
                if (Shape.flipped) l += ", " + Loc.T("turn_mirrored");
            }
            return l;
        }

        /// <summary>Row by row, the squares a shape with gaps fills; null for a full rectangle.</summary>
        public string Squares()
        {
            if (Full) return null;
            var rows = new SortedDictionary<int, List<int>>();
            foreach (var (x, y) in Cells)
            {
                if (!rows.TryGetValue(y, out var cols)) rows[y] = cols = new List<int>();
                cols.Add(x);
            }
            var parts = new List<string>();
            foreach (var r in rows)
            {
                r.Value.Sort();
                var runs = new List<string>();
                for (int i = 0; i < r.Value.Count;)
                {
                    int j = i;
                    while (j + 1 < r.Value.Count && r.Value[j + 1] == r.Value[j] + 1) j++;
                    runs.Add(j > i ? Loc.T("pos_range", r.Value[i] + 1, r.Value[j] + 1) : (r.Value[i] + 1).ToString());
                    i = j + 1;
                }
                parts.Add(Loc.T(r.Value.Count == 1 ? "pos_row_square" : "pos_row_squares", r.Key + 1, string.Join(", ", runs.ToArray())));
            }
            return Loc.T("pos_squares", string.Join("; ", parts.ToArray()));
        }
    }

    /// <summary>
    /// Every position where an item fits in a grid, in every turn and mirrored, with what it would touch. The game
    /// decides what fits (the same check as its mouse drop and its own search); this only goes through the squares.
    /// What touches what matters to power blocks, reactors, eel tanks, repackagers, modules and ruined machines.
    /// </summary>
    internal static class Spots
    {
        /// <summary>The item's squares in one turn, measured from its frame's corner.</summary>
        private sealed class Footprint
        {
            public bool Flipped;
            public int Orientation;
            public List<(int X, int Y)> Cells;
            public int MinX, MinY, Width, Height;
        }

        private static List<(int X, int Y)> CellsOf(GridShape s)
        {
            var l = new List<(int, int)>();
            for (int y = s.minY; y <= s.maxY; y++)
                for (int x = s.minX; x <= s.maxX; x++)
                    if (s.Get(x, y) == 1) l.Add((x, y));
            return l;
        }

        private static void Bounds(List<(int X, int Y)> cells, out int minX, out int minY, out int w, out int h)
        {
            minX = int.MaxValue; minY = int.MaxValue;
            int maxX = int.MinValue, maxY = int.MinValue;
            foreach (var (x, y) in cells)
            {
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
            w = maxX - minX + 1; h = maxY - minY + 1;
        }

        /// <summary>The turns that fill different squares: one for a square item, two for a bar, up to eight for an odd
        /// shape. Of turns that fill the same squares the first wins, and the item's present one is tried first.</summary>
        private static List<Footprint> Footprints(GameItem it)
        {
            var found = new List<Footprint>();
            var seen = new HashSet<string>();
            var cur = it.modifiedShape;
            var turns = new List<(bool, int)> { (cur.flipped, cur.orientation % 4) };
            foreach (bool f in new[] { false, true })
                foreach (int o in new[] { 0, 3, 2, 1 }) turns.Add((f, o));
            foreach (var (f, o) in turns)
            {
                GridShape s = new GridShapeBuilder(cur).SetTransform(0, 0, f, o);
                var cells = CellsOf(s);
                if (cells.Count == 0) continue;
                Bounds(cells, out int mx, out int my, out int w, out int h);
                var sb = new StringBuilder();
                foreach (var (x, y) in cells) sb.Append(x - mx).Append(',').Append(y - my).Append(' ');
                if (!seen.Add(sb.ToString())) continue;
                found.Add(new Footprint { Flipped = f, Orientation = o, Cells = cells, MinX = mx, MinY = my, Width = w, Height = h });
            }
            return found;
        }

        private static GameItem[,] Owners(GameGridInventory grid, GameItem without)
        {
            int w = grid.inventoryShape.width, h = grid.inventoryShape.height;
            var own = new GameItem[w, h];
            foreach (var o in grid.childItems)
            {
                if (o == null || o == without || o.modifiedShape == null) continue;
                foreach (var (x, y) in CellsOf(o.modifiedShape))
                    if (x >= 0 && y >= 0 && x < w && y < h) own[x, y] = o;
            }
            return own;
        }

        private static void FillTouch(Spot s, GameItem[,] own)
        {
            int w = own.GetLength(0), h = own.GetLength(1);
            var order = new List<GameItem>();
            var sides = new Dictionary<GameItem, int>();
            void Look(int x, int y)
            {
                if (x < 0 || y < 0 || x >= w || y >= h) return;
                var o = own[x, y];
                if (o == null) return;
                if (sides.ContainsKey(o)) sides[o]++;
                else { sides[o] = 1; order.Add(o); }
            }
            foreach (var (x, y) in s.Cells)
            {
                Look(x + 1, y); Look(x - 1, y); Look(x, y + 1); Look(x, y - 1);
                if (y == h - 1) s.Bottom = true;
                if (x == w - 1) s.Right = true;
            }
            // Top and left as the game asks it, for the modules that count on them.
            s.Top = s.Shape.IsTouchingTop();
            s.Left = s.Shape.IsTouchingLeft();
            // The longest contact first.
            order.Sort((a, b) => sides[b] != sides[a] ? sides[b].CompareTo(sides[a]) : string.Compare(Items.Name(a), Items.Name(b), StringComparison.CurrentCulture));
            foreach (var o in order) s.Touch.Add((o, sides[o]));
        }

        /// <summary>own: who lies on each square, without the item itself.</summary>
        private static Spot Make(GridShape shape, List<(int X, int Y)> cells, GameItem[,] own)
        {
            Bounds(cells, out int mx, out int my, out int w, out int h);
            var s = new Spot { Shape = shape, Cells = cells, Row = my + 1, Column = mx + 1, Width = w, Height = h };
            FillTouch(s, own);
            return s;
        }

        /// <summary>Where the item lies now; null when it is not in a grid.</summary>
        public static Spot Current(GameItem it)
        {
            if (!(it?.parentInventory is GameGridInventory grid) || it.modifiedShape == null) return null;
            var cells = CellsOf(it.modifiedShape);
            return cells.Count == 0 ? null : Make(it.modifiedShape, cells, Owners(grid, it));
        }

        /// <summary>May the player put the item in this grid at all, room or not.</summary>
        public static bool May(GameItem it, GameInventory inv)
        {
            try { return it != null && inv != null && GeneralHelper.MayPlayerInsertInto(inv) && inv.MayHaveValidInventorySlot(it); }
            catch { return false; }
        }

        private sealed class Kept { public string State; public List<Spot> Spots; }
        private static GameItem _keptFor;
        private static readonly Dictionary<GameGridInventory, Kept> Cache = new Dictionary<GameGridInventory, Kept>();

        /// <summary>All the positions for count units of the item (-1: all of it), top row first. Where it lies now is not
        /// one of them. Kept until something in the grid moves: the menu asks twice a second.</summary>
        public static List<Spot> All(GameItem it, GameGridInventory grid, int count)
        {
            if (it?.modifiedShape == null || grid?.inventoryShape == null) return new List<Spot>();
            if (_keptFor != it) { Cache.Clear(); _keptFor = it; }
            var sb = new StringBuilder();
            void Shape(GameItem o)
            {
                var s = o.modifiedShape;
                sb.Append('|').Append(o.GetHashCode()).Append(',').Append(s.minX).Append(',').Append(s.minY).Append(',').Append(s.orientation)
                    .Append(s.flipped).Append(s.width).Append('x').Append(s.height).Append(',').Append(o.unitCount);
            }
            sb.Append(count);
            Shape(it);
            foreach (var o in grid.childItems) if (o?.modifiedShape != null) Shape(o);
            string state = sb.ToString();
            if (Cache.TryGetValue(grid, out var kept) && kept.State == state) return kept.Spots;
            var found = Find(it, grid, count);
            Cache[grid] = new Kept { State = state, Spots = found };
            return found;
        }

        public static void Forget() { Cache.Clear(); _keptFor = null; }

        public static List<Spot> Find(GameItem it, GameGridInventory grid, int count)
        {
            var found = new List<Spot>();
            if (!May(it, grid)) return found;
            int units = count > 0 ? count : it.unitCount;
            bool whole = units >= it.unitCount;
            var room = grid.inventoryShape;
            int gw = room.width, gh = room.height;
            // A stack taken in part leaves the rest where it lies: that rest is in the way, and can be touched.
            var own = Owners(grid, whole ? it : null);
            string now = it.parentInventory == grid && whole ? Sign(CellsOf(it.modifiedShape)) : null;
            var prints = Footprints(it);
            var outer = grid.BeginSlotSearch(it);
            try
            {
                foreach (var p in prints)
                    for (int y = 0; y + p.Height <= gh; y++)
                        for (int x = 0; x + p.Width <= gw; x++)
                        {
                            int dx = x - p.MinX, dy = y - p.MinY;
                            bool free = true;
                            foreach (var (cx, cy) in p.Cells)
                                if (own[cx + dx, cy + dy] != null || room.Get(cx + dx, cy + dy) != 0) { free = false; break; }
                            if (!free) continue;
                            GridShape shape = new GridShapeBuilder(it.modifiedShape).SetTransform(dx, dy, p.Flipped, p.Orientation);
                            if (grid.TrySearchPosition(it, units, shape).numTransfer < 1) continue;
                            var cells = new List<(int X, int Y)>();
                            foreach (var (cx, cy) in p.Cells) cells.Add((cx + dx, cy + dy));
                            if (now != null && Sign(cells) == now) continue;
                            var s = Make(shape, cells, own);
                            s.SayShape = prints.Count > 1;
                            found.Add(s);
                        }
            }
            finally { grid.EndSlotSearch(outer); }
            found.Sort((a, b) => a.Row != b.Row ? a.Row.CompareTo(b.Row) : a.Column != b.Column ? a.Column.CompareTo(b.Column)
                : a.Height != b.Height ? a.Height.CompareTo(b.Height) : string.CompareOrdinal(a.Key, b.Key));
            return found;
        }

        /// <summary>The squares as text, to compare two positions.</summary>
        internal static string Sign(List<(int X, int Y)> cells)
        {
            var l = new List<(int X, int Y)>(cells);
            l.Sort();
            var sb = new StringBuilder();
            foreach (var (x, y) in l) sb.Append(x).Append(',').Append(y).Append(' ');
            return sb.ToString();
        }

        internal static string Sign(GridShape s) => Sign(CellsOf(s));

        /// <summary>Put the item there, as a mouse drop does (ItemMouseDragHandler.EndDrag). Returns how many units went,
        /// and the item now lying there (a part of a stack is a new one).</summary>
        public static int Put(GameItem it, GameGridInventory grid, Spot spot, int count, out GameItem placed)
        {
            placed = null;
            if (!GeneralHelper.MayPlayerInsertInto(grid)) return 0;
            var slot = grid.TryInventorySlot(it, count > 0 ? count : it.unitCount, spot.Shape);
            if (slot == null || slot.numTransfer < 1) return 0;
            int moved;
            try { moved = slot.TryAcceptOnce(); }
            finally
            {
                it.Validate();
                if (it.parentInventory == null) it.Destroy();
            }
            placed = slot.item;
            if (moved > 0) Tablet.NoteMove();
            return moved;
        }
    }
}
