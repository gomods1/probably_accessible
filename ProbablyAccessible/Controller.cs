using System;
using ProbablyAccessible.Core;
using ProbablyAccessible.Speech;
using UnityEngine;

namespace ProbablyAccessible
{
    /// <summary>
    /// The per-frame driver on a DontDestroyOnLoad host. Order each frame: input claims, speech queue, deferred jobs,
    /// global keys (review buffers, help, HUD), then the navigation layer.
    /// </summary>
    internal sealed class Controller : MonoBehaviour
    {

        private void Start()
        {
            Buffers.Init(Game.StatusReport.Lines, Help.HelpSystem.Lines);
            Screens.Registry.RegisterAll();
            InputGate.EscapeOwned = () => Nav.Holding.Active || Nav.ItemMenu.Item != null || Nav.OverlayMenu.IsOpen || Nav.PositionScreen.IsOpen || Screens.ExtraHelpScreen.IsOpen;
            Nav.Navigator.HoldAnnouncements = () => Game.StatusReport.InStore && Patches.StorePatches.ClientChanging();
            Game.Hints.Install();
            Nav.ItemKeys.Install();
            Game.Tablet.Install();
            Game.Faces.Install();
            Game.CalendarPanel.Install();
            Game.ReputationPanel.Install();
            Game.WildNetworkPanel.Install();
            Game.ScannerPanels.Install();
            Game.Documents.Install();
            Game.InspectionPanel.Install();
            Game.RecordPanel.Install();
            Game.ScratcherPanel.Install();
            Screens.RunSummaryScreen.Install();
            Game.RecorderPanel.Install();
            Game.PhonePanel.Install();
            Game.OutsidePanels.Install();
            Game.PcPanel.Install();
            Game.CommissaryPanel.Install();
            Game.ExchangePanel.Install();
            Game.LatePanels.Install();
            Game.LatePickers.Install();
        }

        private void Update()
        {
            try
            {
                InputGate.Tick();
                SpeechOut.Tick();
                Later.Tick();
#if DEV
                ModDev.Tick();
#endif
                GlobalKeys();
                if (Game.StatusReport.InStore) { Game.Hints.Tick(); Game.StatusReport.Tick(); Game.PhonePanel.Tick(); }
                else Game.StatusReport.Reset();
                Nav.Navigator.Tick();
            }
            catch (Exception ex)
            {
                RateLimited.Warn("ctrl", "Controller update failed: " + ex);
            }
        }

        private void GlobalKeys()
        {
            // F1: the Help buffer, made current, first line read; Control Up and Down go through it.
            if (Keys.Plain(KeyCode.F1))
            {
                InputGate.Claim(KeyCode.F1);
                Buffers.Help.Refresh();
                Buffers.Select(Buffers.Help);
                Buffers.Help.ResetCursor(0);
                SpeechOut.Say(Loc.T("help_open", Buffers.Help.Count) + " " + (Buffers.Help.First() ?? ""));
                return;
            }
            if (Keys.Ctrl && !Keys.Alt)
            {
                if (Keys.Repeat(KeyCode.UpArrow)) { InputGate.Claim(KeyCode.UpArrow); Buffers.Deeper(); }
                else if (Keys.Repeat(KeyCode.DownArrow)) { InputGate.Claim(KeyCode.DownArrow); Buffers.TowardTop(); }
                else if (Keys.Down(KeyCode.LeftArrow)) { InputGate.Claim(KeyCode.LeftArrow); Buffers.Switch(-1); }
                else if (Keys.Down(KeyCode.RightArrow)) { InputGate.Claim(KeyCode.RightArrow); Buffers.Switch(1); }
                else if (Keys.Down(KeyCode.Home)) { InputGate.Claim(KeyCode.Home); Buffers.Home(); }
                else if (Keys.Down(KeyCode.End)) { InputGate.Claim(KeyCode.End); Buffers.End(); }
            }
        }

        private void OnApplicationQuit()
        {
            SpeechOut.Shutdown();
            Log.Close();
        }
    }
}
