using System;
using ProbablyAccessible.Core;
using ProbablyAccessible.Game;
using ProbablyAccessible.Speech;
using UnityEngine;

namespace ProbablyAccessible.Nav
{
    /// <summary>
    /// The game's own item keys, which it applies to whatever is under the mouse pointer: sort (S), trash (Delete), pin
    /// (P) and the toolbox (1 to 9). In the store they act on the focused item or section instead, and are hidden from the
    /// game. The keys are read from the game's bindings, so a rebound key keeps working.
    /// </summary>
    internal static class ItemKeys
    {
        private static readonly KeyCode[] Toolbox = new KeyCode[9];
        private static KeyCode _sort, _trash, _pin;
        private static float _readAt = -10f;

        public static void Install() => InputGate.AlsoOwned.Add(Owns);

        private static void ReadBindings()
        {
            if (Time.unscaledTime - _readAt < 1f) return;
            _readAt = Time.unscaledTime;
            _sort = KeyBindHelper.Get(KeyBindHelper.SORT_MENU);
            _trash = KeyBindHelper.Get(KeyBindHelper.TRASH_ITEM);
            _pin = KeyBindHelper.Get(KeyBindHelper.PIN_MODE);
            for (int i = 0; i < Toolbox.Length; i++) Toolbox[i] = KeyBindHelper.Get(KeyBindHelper.ToolboxSlot(i));
        }

        private static bool Owns(KeyCode k)
        {
            if (k == KeyCode.None || k >= KeyCode.Mouse0 || !InputGate.NavActive || !(Navigator.Current is Screens.StoreScreen)) return false;
            ReadBindings();
            return k == _sort || k == _trash || k == _pin || Array.IndexOf(Toolbox, k) >= 0;
        }

        public static bool HandleKeys()
        {
            ReadBindings();
            if (Pressed(_sort)) { if (Free()) Sort(); return true; }
            if (Pressed(_trash)) { if (Free()) Trash(); return true; }
            if (Pressed(_pin)) { if (Free()) Pin(); return true; }
            for (int i = 0; i < Toolbox.Length; i++)
                if (Pressed(Toolbox[i])) { Equip(i); return true; }
            return false;
        }

        private static bool Pressed(KeyCode k) => k < KeyCode.Mouse0 && Keys.Plain(k);

        private static bool Free()
        {
            if (!Holding.Active) return true;
            SpeechOut.Focus(Loc.T("hold_busy"));
            return false;
        }

        private static GameItem Focused()
        {
            var it = Navigator.FocusedItem?.Target as GameItem;
            if (it == null || !Items.Alive(it)) { SpeechOut.Focus(Loc.T("key_no_item")); return null; }
            return it;
        }

        /// <summary>The inventory the focused item lies in; on anything else, the one its section offers to sort.</summary>
        private static void Sort()
        {
            if (Navigator.FocusedItem?.Target is GameItem it && it.parentInventory is GameGridInventory grid && SortNav.May(grid))
            {
                SortNav.Open(grid, Items.PlaceName(grid));
                return;
            }
            var entry = Navigator.FocusedSection?.Items.Find(i => i.Key != null && i.Key.EndsWith("/" + SortNav.Key));
            if (entry != null) entry.Activate();
            else SpeechOut.Focus(Loc.T("key_no_sort"));
        }

        private static void Trash()
        {
            var it = Focused();
            if (it == null) return;
            if (!ItemMenu.CanTrash(it)) { SpeechOut.Focus(Items.CanTake(it, out string why) ? Loc.T("act_not_now") : why); return; }
            ItemMenu.Trash(it);
            Navigator.RefreshSoon();
        }

        private static void Pin()
        {
            var it = Focused();
            if (it == null) return;
            if (!ItemPinHelper.MayPin(it)) { SpeechOut.Focus(Loc.T("act_not_now")); return; }
            ItemPinHelper.TogglePinned(it);
            SpeechOut.Focus(Loc.T(ItemPinHelper.IsPinned(it) ? "act_pinned" : "act_unpinned", Items.Name(it)));
        }

        /// <summary>The game's toolbox key (ToolboxHelper.TryToggleEquipSlot): equip the tool in that slot, or put it away.</summary>
        private static void Equip(int slot)
        {
            if (DialogUIManager.Instance != null && DialogUIManager.Instance.IsChoice()) return;
            if (Holding.Active && !Holding.Use) { SpeechOut.Focus(Loc.T("hold_busy")); return; }
            var box = ToolboxHelper.FindToolboxInReach();
            if (box == null) { SpeechOut.Focus(Loc.T("toolbox_none")); return; }
            var slots = ToolboxHelper.GetToolboxSlots(box);
            if (slot >= slots.Count || slot >= ToolboxHelper.GetUnlockedSlots(box)) { SpeechOut.Focus(Loc.T("toolbox_locked", slot + 1)); return; }
            var tool = slots[slot].childItem;
            if (tool == null) { SpeechOut.Focus(Loc.T("toolbox_empty", slot + 1)); return; }
            if (Holding.Active && Holding.Item == tool) { Holding.Cancel(); return; }
            if (!tool.MaySelectSlotItem() || !tool.CanSelectSlotItem()) { SpeechOut.Focus(Items.Name(tool) + ". " + Loc.T("act_not_now")); return; }
            Holding.StartUse(tool, true);
        }
    }
}
