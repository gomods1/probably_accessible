using ProbablyAccessible.Core;
using ProbablyAccessible.Nav;

namespace ProbablyAccessible.Screens
{
    /// <summary>Screen priority: the first active one wins. Modals first, then windows, then the base scenes.</summary>
    internal static class Registry
    {
        public static void RegisterAll()
        {
            Navigator.Register(new ItemMenu());
            Navigator.Register(new PositionScreen());
            Navigator.AutoFocus.Add("positions"); // each step of that menu is a new section
            Navigator.Register(new OverlayMenu());
            Navigator.Register(new ConfirmScreen());
            Navigator.Register(new MenuDialogScreen());
            Navigator.Register(new SpecializationScreen());
            Navigator.Register(new PerksScreen());
            Navigator.Register(new DifficultyScreen());
            Navigator.Register(new LoadGameScreen());
            Navigator.Register(new TransitScreen());
            Navigator.Register(new ExtraHelpScreen());
            Navigator.Register(new OptionsScreen());
            Navigator.Register(new CreditsScreen());
            Navigator.Register(new ModSettingsScreen());
            Navigator.Register(new CustomWindowScreen());
            Navigator.Register(new ModsScreen());
            Navigator.Register(new WelcomeScreen());
            Navigator.Register(new PanelScreen("playtest_end", () => Loc.T("scr_notice"), () => MainMenuUIController.Instance != null ? MainMenuUIController.Instance.playtestEndedPanel : null));
            // The end of a run: the reason is the screen's name, the description its message.
            Navigator.Register(new RunSummaryScreen());
            Navigator.Register(new PanelScreen("gameover",
                () => GameOverUIManager.Instance != null ? TextClean.Clean(GameOverUIManager.Instance.reason.text) : Loc.T("scr_gameover"),
                () => GameOverUIManager.Instance != null ? GameOverUIManager.Instance.uiPanel : null)
            {
                // The description, then the one picture every ending shows (the game types the text out under it).
                MessageFn = () => TextClean.Clean(GameOverUIManager.Instance.description.text) + " " + Loc.T("gameover_picture"),
                TextsAreMessage = true,
            });
            Navigator.Register(new PanelScreen("escape", () => Loc.T("scr_escape"), () => StoreUIManager.Instance != null && StoreUIManager.Instance.escapeUIManager != null ? StoreUIManager.Instance.escapeUIManager.menuPanel : null)
            {
                CloseAction = () => StoreUIManager.Instance?.escapeUIManager?.OnResume(),
                // The corner "Join our Discord" button repeats the menu's own Discord button.
                Skip = go => go.name == "DemoButtonGroup",
                TextsAreMessage = true,
            });
            Navigator.Register(new ShootingScreen());
            Navigator.Register(new StoreScreen());
            Navigator.Register(new MainMenuScreen());
        }
    }
}
