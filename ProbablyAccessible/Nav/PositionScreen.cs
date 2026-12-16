using System;
using System.Collections.Generic;
using System.Linq;
using ProbablyAccessible.Core;
using ProbablyAccessible.Game;
using ProbablyAccessible.Speech;
using UnityEngine;

namespace ProbablyAccessible.Nav
{
    /// <summary>
    /// Choosing the exact position of an item: the place (when there is more than one), what it should touch (or every
    /// position), then the positions. Enter goes in and puts it there, Backspace goes back one step. With the mouse this
    /// is dragging, with E, Q and F to turn and mirror; here every turn that fits is in the list.
    /// </summary>
    internal sealed class PositionScreen : NavScreen
    {
        private enum Step { Places, Touching, Positions }

        /// <summary>With no more positions than this, they are listed at once, without asking what to touch.</summary>
        private const int Few = 10;

        private static GameItem _it;
        private static int _count = -1;
        private static Step _step;
        private static GameInventory _inv;
        private static string _touch = "all";
        private static bool _choosePlace, _direct;
        /// <summary>Entry to land on when a step opens: the one gone into before, on the way back.</summary>
        private static string _start;
        /// <summary>Numbers the steps taken: a new section key each time, so the navigator announces it.</summary>
        private static int _visit;

        public static bool IsOpen => _it != null;

        /// <summary>Open for the item (count units of it, -1 for all). With a grid: the positions in it. Without: the places first.</summary>
        public static void Open(GameItem it, int count = -1, GameGridInventory grid = null)
        {
            if (!Items.CanTake(it, out string why)) { SpeechOut.Focus(why); return; }
            Spots.Forget();
            _it = it; _count = count; _start = null; _touch = "all"; _inv = null;
            if (grid != null) { _choosePlace = false; EnterPlace(grid); return; }
            var places = Places(it);
            if (places.Count == 0) { Close(); SpeechOut.Focus(Loc.T("pos_nowhere", Items.Name(it))); return; }
            _choosePlace = places.Count > 1 || !(places[0] is GameGridInventory);
            if (_choosePlace) Go(Step.Places, null);
            else EnterPlace((GameGridInventory)places[0]);
        }

        public static void Close() { _it = null; _inv = null; Spots.Forget(); }

        private static void EnterPlace(GameGridInventory grid)
        {
            var all = Spots.All(_it, grid, _count);
            if (all.Count == 0)
            {
                SpeechOut.Focus(Loc.T(grid == _it.parentInventory ? "pos_no_other" : "pos_no_room", Items.Name(_it), PlaceOf(grid)));
                if (!_choosePlace) Close();
                return;
            }
            _inv = grid;
            _direct = all.Count <= Few;
            _touch = "all";
            Go(_direct ? Step.Positions : Step.Touching, null);
        }

        private static void Go(Step s, string start)
        {
            _step = s; _start = start; _visit++;
            Navigator.RefreshSoon(0f);
        }

        private static string PlaceOf(GameInventory inv)
        {
            string n = Items.PlaceName(inv);
            if (!string.IsNullOrEmpty(n)) return n;
            foreach (var w in Items.OpenContainers())
                try { if (GraphUtils.FindChildrenType<GameInventory>(w).Contains(inv)) return Items.WindowName(w); } catch { }
            return Loc.T("place_container");
        }

        /// <summary>The grid it lies in, then every other grid and slot in reach that takes this kind of item, room or not.</summary>
        private static List<GameInventory> Places(GameItem it)
        {
            var l = new List<GameInventory>();
            void Add(GameInventory inv)
            {
                if (inv == null || l.Contains(inv)) return;
                if (inv is GameGridInventory ? Spots.May(it, inv) : inv != it.parentInventory && Items.CanAccept(inv, it)) l.Add(inv);
            }
            if (it.parentInventory is GameGridInventory own) Add(own);
            foreach (var p in Items.StorePlaces()) Add(p.Node as GameInventory);
            foreach (var w in Items.OpenContainers())
            {
                if (w.parentItems != null && w.parentItems.Contains(it)) continue;
                try { foreach (var inv in GraphUtils.FindChildrenType<GameInventory>(w)) Add(inv); } catch { }
            }
            return l;
        }

        // ---------------------------------------------------------------- screen

        public override string Key => "positions";
        public override string Name => _it == null ? "" : Title();
        public override bool IsOverlay => true;
        public override float RefreshInterval => 0.5f;
        public override void OnEnter() => InputGate.ModalOpen = true;
        public override void OnExit() => InputGate.ModalOpen = false;

        public override bool IsActive()
        {
            if (_it == null) return false;
            if (!Items.Alive(_it)) { Close(); return false; }
            return true;
        }

        private static string Title()
        {
            switch (_step)
            {
                case Step.Places: return Loc.T("pos_title_place", Items.Name(_it));
                case Step.Touching: return Loc.T("pos_title_touch", Items.Name(_it), PlaceOf(_inv));
                default: return _direct ? Loc.T("pos_title_touch", Items.Name(_it), PlaceOf(_inv)) : TouchName(_touch);
            }
        }

        public override void Build(List<NavSection> sections)
        {
            var sec = new NavSection("positions:" + _visit, () => _it == null ? "" : Title()) { DefaultItemKey = _start };
            if (_step == Step.Places) BuildPlaces(sec);
            else
            {
                // The place went away (its window closed, the game moved on): nothing left to choose in it.
                if (!Places(_it).Contains(_inv)) { Close(); SpeechOut.Focus(Loc.T("menu_closed")); return; }
                var all = Spots.All(_it, (GameGridInventory)_inv, _count);
                if (_step == Step.Touching) BuildTouching(sec, all); else BuildPositions(sec, all);
                if (_step == Step.Touching || _direct) sec.Intro = Now;
            }
            sections.Add(sec);
        }

        /// <summary>Where it lies now, said on the way in: what the choice is compared with.</summary>
        private static string Now()
        {
            if (_it == null || _it.parentInventory != _inv) return null;
            var s = Spots.Current(_it);
            return s == null ? null : Loc.T("pos_now", s.Touches(), s.Place());
        }

        private static void BuildPlaces(NavSection sec)
        {
            sec.Intro = () => Loc.T("pos_places_hint");
            foreach (var p in Places(_it))
            {
                var inv = p;
                string name = PlaceOf(inv);
                if (inv is GameGridInventory grid)
                {
                    int n = Spots.All(_it, grid, _count).Count;
                    if (grid == _it.parentInventory) name = Loc.T("pos_here", name);
                    sec.Add(new NavItem { Key = "pl:" + inv.GetHashCode(), Label = () => Loc.T("pos_count", name, n), Activate = () => EnterPlace(grid) });
                }
                else
                    sec.Add(new NavItem { Key = "pl:" + inv.GetHashCode(), Label = () => Loc.T("pos_slot", name), Activate = () => IntoSlot(inv) });
            }
        }

        /// <summary>What to touch: "all", "none", an edge, or "n:" and a name (several Energy Cells are one choice; each
        /// position's details say which of them it touches).</summary>
        private static string TouchName(string key)
        {
            switch (key)
            {
                case "all": return Loc.T("pos_all");
                case "none": return Loc.T("pos_touching_nothing");
                case "top": case "bottom": case "left": case "right": return Loc.T("pos_touching", Loc.T("edge_" + key));
                default: return Loc.T("pos_touching", key.Substring(2));
            }
        }

        private static int SidesWith(Spot s, string name)
        {
            int n = 0;
            foreach (var (o, sides) in s.Touch) if (Items.Name(o) == name) n += sides;
            return n;
        }

        private static string Which(GameItem o)
        {
            string at = Spots.Current(o)?.Place();
            return at == null ? Items.Summary(o) : Loc.T("pos_which", Items.Summary(o), at);
        }

        private static List<Spot> Chosen(List<Spot> all, string key)
        {
            switch (key)
            {
                case "all": return all;
                case "none": return all.FindAll(s => s.TouchesNothing);
                case "top": return all.FindAll(s => s.Top);
                case "bottom": return all.FindAll(s => s.Bottom);
                case "left": return all.FindAll(s => s.Left);
                case "right": return all.FindAll(s => s.Right);
            }
            string name = key.Substring(2);
            // The most contact with the chosen item first; the rest of the order stays (top row first).
            return all.Where(s => SidesWith(s, name) > 0).OrderByDescending(s => SidesWith(s, name)).ToList();
        }

        private static void BuildTouching(NavSection sec, List<Spot> all)
        {
            void Add(string key, Func<List<string>> details = null)
            {
                int n = Chosen(all, key).Count;
                if (n == 0 && key != "all") return;
                string name = TouchName(key);
                sec.Add(new NavItem
                {
                    Key = key,
                    Label = () => Loc.T("pos_count", name, n),
                    Details = details,
                    Activate = () => { _touch = key; Go(Step.Positions, null); },
                });
            }
            Add("all");
            var byName = new Dictionary<string, List<GameItem>>();
            var names = new List<string>();
            foreach (var o in _inv.childItems)
            {
                if (o == null || (o == _it && _count < 1)) continue;
                string n = Items.Name(o);
                if (!byName.ContainsKey(n)) { byName[n] = new List<GameItem>(); names.Add(n); }
                byName[n].Add(o);
            }
            foreach (var n in names)
            {
                var same = byName[n];
                // One of them: all about it. Several: each one's short line and where it lies.
                Add("n:" + n, () => same.Count == 1 ? Items.Details(same[0]) : same.ConvertAll(Which));
            }
            foreach (string edge in new[] { "top", "bottom", "left", "right" }) Add(edge);
            Add("none");
        }

        private static void BuildPositions(NavSection sec, List<Spot> all)
        {
            sec.EmptyText = Loc.T("pos_gone");
            foreach (var p in Chosen(all, _touch))
            {
                var s = p;
                sec.Add(new NavItem
                {
                    Key = "p" + s.Key,
                    Label = s.Label,
                    Details = () =>
                    {
                        var d = new List<string>();
                        string sq = s.Squares();
                        if (sq != null) d.Add(sq);
                        foreach (var (o, n) in s.Touch) d.Add(n > 1 ? Loc.T("item_touch_sides", Which(o), n) : Which(o));
                        return d;
                    },
                    Activate = () => PutAt(s),
                });
            }
        }

        // ---------------------------------------------------------------- doing it

        private static void IntoSlot(GameInventory slot)
        {
            var it = _it; int part = _count;
            var before = it.parentInventory;
            string name = PlaceOf(slot);
            int moved = Items.MoveTo(it, slot, part);
            if (moved == 0) { SpeechOut.Focus(Loc.T("move_refused", Items.Name(it), name)); return; }
            if (Holding.Active && Holding.Item == it) Holding.Cancel(false);
            Close();
            if (part > 0 && Items.Alive(it) && it.parentInventory == before) SpeechOut.Focus(Loc.T("move_part_done", moved, Items.Name(it), name));
            else Items.ReportMove(it, before);
            Navigator.RefreshSoon();
        }

        private static void PutAt(Spot s)
        {
            var it = _it; var grid = (GameGridInventory)_inv;
            if (!Items.CanTake(it, out string why)) { SpeechOut.Focus(why); return; }
            string name = Items.Name(it), place = PlaceOf(grid);
            int had = it.unitCount;
            int moved = Spots.Put(it, grid, s, _count, out var placed);
            if (moved == 0) { SpeechOut.Focus(Loc.T("pos_gone")); Navigator.RefreshSoon(0f); return; }
            if (Holding.Active && Holding.Item == it) Holding.Cancel(false);
            Items.Sound(placed);
            Close();
            // What it touches is read from the game after the move, not repeated from the list.
            var now = Spots.Current(placed) ?? s;
            SpeechOut.Focus(moved < had ? Loc.T("pos_done_part", moved, had, name, place, now.Place(), now.Touches()) : Loc.T("pos_done", name, place, now.Place(), now.Touches()));
            Navigator.RefreshSoon();
        }

        public override bool Back()
        {
            if (_step == Step.Positions && !_direct) { Go(Step.Touching, _touch); return true; }
            if (_step != Step.Places && _choosePlace) { string was = "pl:" + _inv.GetHashCode(); _inv = null; Go(Step.Places, was); return true; }
            Close();
            SpeechOut.Focus(Loc.T("menu_closed"));
            return true;
        }

        public override bool HandleKeys()
        {
            if (!Keys.Down(KeyCode.Escape)) return false;
            Close();
            SpeechOut.Focus(Loc.T("menu_closed"));
            return true;
        }
    }
}
