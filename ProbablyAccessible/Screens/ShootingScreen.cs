using System.Collections.Generic;
using ProbablyAccessible.Core;
using ProbablyAccessible.Game;
using ProbablyAccessible.Nav;
using ProbablyAccessible.Speech;
using UnityEngine;

namespace ProbablyAccessible.Screens
{
    /// <summary>
    /// The shotgun raised at the customer (StoreUIManager.isShootingMode). The game fires on a left click and lowers the
    /// gun on a right click; the store's panels are hidden meanwhile. Here: the target, Fire (asks for a second Enter:
    /// a shot cannot be taken back), Lower the shotgun, and the conversation. Backspace lowers the gun.
    /// </summary>
    internal sealed class ShootingScreen : NavScreen
    {
        private static StoreUIManager M => StoreUIManager.Instance;

        public override string Key => "shooting";
        public override string Name => Loc.T("scr_shooting");
        public override bool IsActive() => M != null && M.isShootingMode;
        // Over the store: lowering the gun goes back to where focus was, without the store's opening announcement.
        public override bool IsOverlay => true;

        public override string Message() => Target();

        private static string Target()
        {
            var c = PlayerStore.Instance?.currentClientInstance?.GetClientBlueprint();
            if (c == null) return Loc.T("hud_no_client");
            string name = TextClean.Clean(c.displayName);
            if (M.isShot) return Loc.T("shoot_down", name);
            if (M.pendingSurvivedShot != null) return Loc.T("shoot_standing", name);
            return Loc.T("shoot_target", name);
        }

        private float _armedUntil;

        public override void Build(List<NavSection> sections)
        {
            var act = new NavSection("shoot", () => Loc.T("sec_shooting"));
            act.Add(new NavItem
            {
                Key = "target",
                Label = Target,
                Details = () =>
                {
                    var l = new List<string>();
                    string look = Faces.ClientLook();
                    if (!string.IsNullOrEmpty(look)) l.Add(look);
                    string tell = Faces.IdleTell();
                    if (!string.IsNullOrEmpty(tell)) l.Add(tell);
                    return l;
                },
                IsText = true,
            });
            act.Add(new NavItem
            {
                Key = "fire",
                Label = () => Loc.T("shoot_fire") + (CanFire() ? "" : ", " + Loc.T("state_unavailable")),
                Activate = () =>
                {
                    if (!CanFire()) { SpeechOut.Focus(Loc.T("shoot_cannot")); return; }
                    if (Time.unscaledTime > _armedUntil)
                    {
                        _armedUntil = Time.unscaledTime + 3f;
                        SpeechOut.Focus(Loc.T("obj_confirm", Loc.T("shoot_fire")));
                        return;
                    }
                    _armedUntil = 0f;
                    M.Shoot();
                },
            });
            act.Add(new NavItem { Key = "lower", Label = () => Loc.T("shoot_lower"), Activate = Lower });
            sections.Add(act);
            StoreScreen.DialogueSections(sections);
        }

        private static bool CanFire() => M.arm != null && M.arm.activeSelf && M.CanShoot();

        private static void Lower() => M.ExitShootingMode();

        public override bool Back() { Lower(); return true; }

        public override bool HandleKeys() => StatusReport.HandleKeys();

        public override List<string> HelpLines() => new List<string> { Loc.T("help_shooting") };

        // ---------------------------------------------------------------- events (polled from StatusReport.Tick)

        private static bool _wasShooting, _wasDown, _wasStanding;

        public static void Tick()
        {
            if (M == null) { _wasShooting = _wasDown = _wasStanding = false; return; }
            bool shooting = M.isShootingMode;
            bool down = M.isShot && M.body != null && M.body.activeSelf;
            bool standing = M.pendingSurvivedShot != null;
            var c = PlayerStore.Instance?.currentClientInstance?.GetClientBlueprint();
            string name = c != null ? TextClean.Clean(c.displayName) : "";
            if (down && !_wasDown) SpeechOut.Event(Loc.T("shoot_collapses", name));
            if (standing && !_wasStanding) SpeechOut.Event(Loc.T("shoot_survives", name));
            if (!shooting && _wasShooting) SpeechOut.Event(Loc.T("shoot_lowered"));
            _wasShooting = shooting; _wasDown = down; _wasStanding = standing;
        }
    }
}
