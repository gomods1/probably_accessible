using System;
using ProbablyAccessible.Core;
using ProbablyAccessible.Game;
using ProbablyAccessible.Speech;

namespace ProbablyAccessible.Patches
{
    /// <summary>What happens in the store that a sighted player notices without acting: dialogue lines, arrivals, toasts.</summary>
    internal static class StorePatches
    {
        public static void Install()
        {
            var t = typeof(DialogUIManager);
            PatchAll.Hook(t, "DisplayClientText", typeof(StorePatches), postfix: nameof(ClientLine));
            PatchAll.Hook(t, "DisplaySecText", typeof(StorePatches), postfix: nameof(SecLine));
            PatchAll.Hook(t, "DisplayerPlayerText", typeof(StorePatches), postfix: nameof(PlayerLine));
            PatchAll.Hook(t, "PlayClientSingleText", typeof(StorePatches), postfix: nameof(SingleLine));
            var ph = typeof(DialoguePhoneUIManager);
            PatchAll.Hook(ph, "DisplayClientText", typeof(StorePatches), postfix: nameof(PhoneLine));
            PatchAll.Hook(ph, "DisplayerPlayerText", typeof(StorePatches), postfix: nameof(PlayerLine));
            PatchAll.Hook(typeof(ReputationUIManager), "Notify", typeof(StorePatches), postfix: nameof(Toast));
            PatchAll.Hook(typeof(ReputationUIManager), "NotifyReputation", typeof(StorePatches), postfix: nameof(Toast));
            PatchAll.Hook(typeof(StoreUIManager), "OnNextClientArrived", typeof(StorePatches), postfix: nameof(Arrived));
            PatchAll.Hook(typeof(PlayerStore), "SetupWaitingClient", typeof(StorePatches), postfix: nameof(Waiting));
            PatchAll.Hook(typeof(PlayerStore), "DismissCurrentClient", typeof(StorePatches), prefix: nameof(LeavingPrefix), postfix: nameof(LeavingPostfix));
            PatchAll.Hook(typeof(RichTextBuilder), "Build", typeof(StorePatches), prefix: nameof(BuildPrefix), postfix: nameof(BuildPostfix));
        }

        private static string ClientName()
        {
            try
            {
                var c = PlayerStore.Instance?.currentClientInstance?.GetClientBlueprint();
                if (c != null) return TextClean.Clean(c.displayName);
            }
            catch { }
            return Loc.T("speaker_customer");
        }

        private static void ClientLine(Dialogue dialogue) => DialogueText.Line(ClientName(), dialogue?.plainText);

        private static void SecLine(Dialogue dialogue)
        {
            string who;
            try { who = TextClean.Clean(LocHelper.GetLocalizedClientName("name_security_officer")); }
            catch { who = Loc.T("speaker_security"); }
            DialogueText.Line(who, dialogue?.plainText);
        }

        private static void PhoneLine(Dialogue dialogue)
        {
            string who;
            try
            {
                var c = PhoneUIManager.Instance?.currentPhoneClient;
                who = c != null ? TextClean.Clean(c.GetLocalizedDisplayName()) : Loc.T("speaker_caller");
            }
            catch { who = Loc.T("speaker_caller"); }
            DialogueText.Line(who, dialogue?.plainText);
        }

        private static void PlayerLine(Dialogue dialogue) => DialogueText.Line(Loc.T("speaker_you"), dialogue?.plainText);

        private static void SingleLine(string text)
        {
            string t = text;
            try { t = LocGenderHelper.ResolveForCurrentClient(text); } catch { }
            DialogueText.Line(ClientName(), t);
        }

        private static void Toast(ReputationUIManager __instance)
        {
            try
            {
                if (!Settings.ReadNotifications || __instance.reputationNotifierTMP == null) return;
                string s = TextClean.Clean(__instance.reputationNotifierTMP.text);
                if (!string.IsNullOrEmpty(s)) SpeechOut.Event(s);
            }
            catch (Exception ex) { RateLimited.Warn("toast", "Toast read failed: " + ex.Message); }
        }

        /// <summary>Someone already in the store when the shutter opens (reputation perks, Lou): no arrival walk.</summary>
        private static void Waiting()
        {
            try
            {
                if (!Settings.AnnounceClients) return;
                if (PlayerStore.Instance?.currentClientInstance == null) return;
                string look = Settings.DescribeClients ? Faces.ClientLook() : null;
                string bubble = Faces.BubbleColour();
                string side = Game.StatusReport.Security();
                SpeechOut.Event(Loc.T("client_waiting", ClientName()) + (bubble != null ? " " + Loc.T("bubble_line", bubble) : "") + (look != null ? " " + look : "") + (string.IsNullOrEmpty(side) ? "" : " " + side));
            }
            catch (Exception ex) { RateLimited.Warn("waiting", "Waiting client read failed: " + ex.Message); }
        }

        private static float _leftAt = -100f;

        /// <summary>A customer changing over: one just left, or the next is walking in. Panels that change meanwhile
        /// (the tablet emptying and refilling) are spoken after the arrival line, not before it.</summary>
        public static bool ClientChanging()
        {
            var ps = PlayerStore.Instance;
            if (ps == null || ps.storeState != PlayerStore.StoreState.OPEN) return false;
            if (ps.currentClientInstance != null) return !ps.isClientArrived;
            return UnityEngine.Time.unscaledTime - _leftAt < 4f;
        }

        private static void Arrived()
        {
            try
            {
                if (!Settings.AnnounceClients) return;
                var ci = PlayerStore.Instance?.currentClientInstance;
                if (ci == null) return;
                string look = Settings.DescribeClients ? Faces.ClientLook() : null;
                string bubble = Faces.BubbleColour();
                SpeechOut.Event(Loc.T("client_arrived", ClientName()) + (bubble != null ? " " + Loc.T("bubble_line", bubble) : "") + (look != null ? " " + look : ""));
            }
            catch (Exception ex) { RateLimited.Warn("arrive", "Arrival read failed: " + ex.Message); }
        }

        private static void LeavingPrefix(PlayerStore __instance, out string __state)
        {
            __state = null;
            try { if (__instance.currentClientInstance != null) __state = ClientName(); } catch { }
        }

        private static void LeavingPostfix(PlayerStore __instance, string __state)
        {
            try
            {
                if (__state == null || __instance.currentClientInstance != null) return;
                _leftAt = UnityEngine.Time.unscaledTime;
                if (!Settings.AnnounceClients) return;
                SpeechOut.Event(Loc.T("client_left", __state));
                // The customer counter dropping to 0 and the walkers stopping: nobody else is coming today.
                if (__instance.storeState == PlayerStore.StoreState.OPEN && __instance.storeClientManager?.clientStack != null
                    && __instance.storeClientManager.clientStack.Count == 0)
                    SpeechOut.Event(Loc.T("queue_empty"));
            }
            catch { }
        }

        /// <summary>While the mod builds an item tooltip, lift the pixel font's hard wrap so lines are whole sentences.</summary>
        private static void BuildPrefix(RichTextBuilder __instance, out int __state)
        {
            __state = -1;
            if (!Items.NoWrap) return;
            __state = __instance.maxCharWidth;
            __instance.maxCharWidth = 100000;
        }

        private static void BuildPostfix(RichTextBuilder __instance, int __state)
        {
            if (__state >= 0) __instance.maxCharWidth = __state;
        }
    }

    /// <summary>The conversation at the counter: the last line, and every line kept in the Story buffer.</summary>
    internal static class DialogueText
    {
        public static string LastLine;

        public static void Line(string speaker, string text)
        {
            try
            {
                string t = TextClean.Clean(text);
                if (string.IsNullOrEmpty(t)) return;
                // A line of only invisible characters (a pause in the game's script) has nothing to say.
                bool any = false;
                foreach (char ch in t) if (char.IsLetterOrDigit(ch) || char.IsPunctuation(ch) || char.IsSymbol(ch)) { any = true; break; }
                if (!any) return;
                // A beat of dots ("...", the inspector searching): silence in the bubble, and nothing after cleanup.
                if (t.Trim('.', '\u2026', ' ').Length == 0) return;
                string line = string.IsNullOrEmpty(speaker) ? t : speaker + ": " + t;
                LastLine = line;
                SpeechOut.Story(line, Settings.ReadDialogue);
                Nav.Navigator.RefreshSoon();
            }
            catch (Exception ex) { RateLimited.Warn("dlgline", "Dialogue line failed: " + ex.Message); }
        }

        public static bool Typing()
        {
            try
            {
                var d = DialogUIManager.Instance;
                if (d != null && d.IsAnyBubbleTyping()) return true;
                var p = DialoguePhoneUIManager.Instance;
                return p != null && p.currentDialog != null && p.IsAnyBubbleTyping();
            }
            catch { return false; }
        }
    }
}
