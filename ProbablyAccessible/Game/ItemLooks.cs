using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using ProbablyAccessible.Core;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// What an item's picture shows, in words: Lang "pic_&lt;sheet&gt;_&lt;picture&gt;", from the picture drawn right now, so
    /// a worn, opened, lit or locked version has its own sentence. Pictures that differ only in a level the item's
    /// other lines already give (a battery's bars, bottles in a crate) share the sentence of their family: the name
    /// without its number. The sentences are neutral (they never say what a clue means) and never say left or right,
    /// since items can be turned and mirrored. What the game draws over the picture (a wine label, the plant growing in a
    /// unit) follows as "pic_over_&lt;picture&gt;". A picture without words, or one from a game mod, says nothing.
    /// </summary>
    internal static class ItemLooks
    {
        private static readonly Regex Level = new Regex(@"_?\d+$", RegexOptions.Compiled);

        public static string Of(GameItem it)
        {
            string look = Picture(it);
            if (look == null) return null;
            var parts = new List<string> { look };
            try
            {
                var over = it.getItemSpriteModifierForItemFunc?.Invoke(it);
                if (over != null)
                    foreach (var o in over)
                    {
                        string key = o.sprite == null ? null : "pic_over_" + o.sprite.name.ToLowerInvariant();
                        if (key != null && Loc.Has(key)) parts.Add(Loc.T(key));
                    }
            }
            catch (Exception ex) { RateLimited.Warn("look:over", "Item overlay read failed: " + ex.Message); }
            return string.Join(". ", parts.ToArray());
        }

        private static string Picture(GameItem it)
        {
            if (it == null || it.useSpriteFromMod || string.IsNullOrEmpty(it.spriteAtlasPath) || string.IsNullOrEmpty(it.spritePath)) return null;
            string sheet = it.spriteAtlasPath.Substring(it.spriteAtlasPath.LastIndexOf('/') + 1);
            if (sheet.StartsWith("items_")) sheet = sheet.Substring(6);
            string pic = it.spritePath.ToLowerInvariant();
            string key = "pic_" + sheet + "_" + pic;
            if (Loc.Has(key)) return Loc.T(key);
            string family = "pic_" + sheet + "_" + Level.Replace(pic, "");
            if (Loc.Has(family)) return Loc.T(family);
            RateLimited.Warn("look:" + key, "No words for item picture " + it.spriteAtlasPath + "/" + it.spritePath);
            return null;
        }
    }
}
