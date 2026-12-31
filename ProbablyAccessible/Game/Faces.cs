using ProbablyAccessible.Core;
using ProbablyAccessible.Nav;
using UnityEngine;

namespace ProbablyAccessible.Game
{
    /// <summary>
    /// What faces look like, where the game asks the player to recognise one: the security wanted list and the
    /// clients drawn with the same art. Descriptions are written from the game's sprites (Lang: look_spriteName) and
    /// say what a sighted player sees, never whether a client is wanted: matching them is the player's call.
    /// </summary>
    internal static class Faces
    {
        /// <summary>The sprite key of the picture an image actually shows (morning visitors draw a random face of
        /// their own, not the blueprint's). Several keys can share one sprite; the preferred key wins when it does.</summary>
        public static string ShownKey(SpriteRenderer img, string preferred = null)
        {
            try
            {
                var sp = img != null ? img.sprite : null;
                var dict = SpriteDict.Instance?.spriteDictionary;
                if (sp == null || dict == null) return null;
                if (!string.IsNullOrEmpty(preferred) && dict.TryGetValue(preferred, out var p) && p == sp) return preferred;
                foreach (var kv in dict) if (kv.Value == sp) return kv.Key;
            }
            catch { }
            return null;
        }

        /// <summary>The colour of the customer's speech bubble, which the game picks from the client's faction or an
        /// explicit colour (DialogUIManager.SetClientBubbleColor). Said as a colour, never as the faction it stands for:
        /// the player learns the link as a sighted player does.</summary>
        public static string BubbleColour()
        {
            try
            {
                var ci = PlayerStore.Instance?.currentClientInstance;
                var list = StoreUIManager.Instance?.dialogBubbleList;
                if (ci == null || list == null) return null;
                var c = ci.GetClientBlueprint();
                string key;
                string bc = c.bubbleColor;
                if (string.IsNullOrEmpty(bc) || bc.Equals("DEFAULT"))
                {
                    string f = c.clientFaction ?? "";
                    key = f == "FACTION_SECURITY" ? "sec" : f == "FACTION_BLACK_MARKET" ? "dark" : f == "FACTION_REVOLUTION" ? "greenrev"
                        : f == "FACTION_UPPER_LEVEL" || f == "FACTION_TOURIST" ? "upper" : "default";
                }
                else key = list.IsContainKey(bc) ? bc : "default";
                var sp = list.IsContainKey(key + "p") ? list.GetSprite(key + "p") : list.IsContainKey(key) ? list.GetSprite(key) : null;
                if (sp == null) return null;
                string n = sp.name.ToLowerInvariant();
                if (n.Contains("pink")) n = "pink";
                else if (n.Contains("sci")) n = "sci";
                else foreach (var suf in new[] { "_pointed", "_point", "_p" }) if (n.EndsWith(suf)) { n = n.Substring(0, n.Length - suf.Length); break; }
                return Loc.Has("bubble_" + n) ? Loc.T("bubble_" + n) : null;
            }
            catch { return null; }
        }

        /// <summary>The look of a figure standing in the store (the two beside the counter in the morning scenes).</summary>
        public static string LookOf(StoreClientMono figure)
        {
            if (figure == null || !figure.gameObject.activeSelf) return null;
            return Look(ShownKey(figure.image));
        }

        public static string Look(string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName)) return null;
            string id = spriteName.ToLowerInvariant();
            string key = "look_" + (FaceTable.Twin.TryGetValue(id, out var twin) ? twin : id);
            if (!Loc.Has(key)) return null;
            string face = Features(id);
            return Loc.T(key) + (face.Length > 0 ? " " + face : "");
        }

        /// <summary>Eyes, mouth and the side of the head, in the same form for every portrait (FaceTable). The side line is
        /// said for everybody, "nothing" included: said only when something is there, the line itself would give it away.</summary>
        private static string Features(string id)
        {
            var parts = FaceTable.Row(id)?.Split('|');
            if (parts == null) return "";
            var l = new System.Collections.Generic.List<string>();
            if (parts[0] != "-") l.Add(Loc.T("face_eyes", Words("eye_", parts[0])));
            if (parts.Length > 1 && parts[1] != "-") l.Add(Loc.T("face_mouth", Words("mouth_", parts[1])));
            if (parts.Length > 2 && parts[2] != "-") l.Add(Loc.T("face_side", Words("side_", parts[2])));
            return string.Join(" ", l);
        }

        private static string Words(string prefix, string list)
        {
            var words = new System.Collections.Generic.List<string>();
            foreach (var w in list.Split(',')) words.Add(Loc.T(prefix + w));
            string sep = Loc.T("face_sep");
            return string.Join(sep == "," ? ", " : sep, words);
        }

        /// <summary>How the customer at the counter moves (StoreClientMono's idle animation), said for every customer:
        /// speaking up only for the unusual ones would point them out.</summary>
        public static string IdleTell()
        {
            try
            {
                var m = StoreUIManager.Instance != null ? StoreUIManager.Instance.clientGameObject : null;
                var c = PlayerStore.Instance?.currentClientInstance?.GetClientBlueprint();
                if (m == null || c == null || m.idleDecisionClient != c || !IdleAnimator.GloballyEnabled) return null;
                if (m.idleSuppressed) return Loc.T("tell_still");
                return Loc.T(m.idleShakeHorizontal ? "tell_twitch" : "tell_sway");
            }
            catch { }
            return null;
        }

        public static string ClientLook()
        {
            try
            {
                string bp = PlayerStore.Instance?.currentClientInstance?.GetClientBlueprint()?.spriteName;
                return Look(ShownKey(StoreUIManager.Instance?.clientGameObject?.image, bp) ?? bp);
            }
            catch { return null; }
        }

        public static void Install()
        {
            Panels.Readers.Add(ReadWanted);
        }

        /// <summary>The wanted list: one entry per criminal, with name, reward, whether caught, and the face.</summary>
        private static bool ReadWanted(GameObject go, NavSection sec)
        {
            var elems = go.GetComponentsInChildren<WantedElement>();
            if (elems.Length == 0) return false;
            sec.Add(new NavItem { Key = sec.Key + "/note", Label = () => Loc.T("wanted_note"), IsText = true });
            foreach (var e in elems)
            {
                var el = e;
                sec.Add(new NavItem
                {
                    Key = sec.Key + "/w:" + el.identifier,
                    Label = () =>
                    {
                        string name = UiWalk.Read(el.transform.Find("Name")?.GetComponent<TMPro.TMP_Text>());
                        string reward = UiWalk.Read(el.transform.Find("Reward")?.GetComponent<TMPro.TMP_Text>());
                        string l = name + ", " + Loc.T("wanted_reward", reward);
                        if (el.cross != null && el.cross.activeSelf) l += ", " + Loc.T("wanted_caught");
                        // The poster is the same drawing cropped to head and collar, in greys: everything it shows, in the
                        // same words as at the counter, except colours and the clothes below the collar.
                        string pk = "poster_" + (el.identifier ?? "").ToLowerInvariant();
                        string look = Loc.Has(pk) ? (Loc.T(pk) + " " + Features(pk)).TrimEnd() : Look(el.identifier);
                        if (look != null) l += ". " + look;
                        return l;
                    },
                    IsText = true,
                });
            }
            var close = go.transform.Find("CloseButton")?.GetComponent<UnityEngine.UI.Button>();
            if (close != null) sec.Add(UiWalk.ButtonItem(close, sec.Key + "/", () => Loc.T("ui_close")));
            return true;
        }
    }
}
