using BepInEx.Configuration;

namespace ProbablyAccessible.Core
{
    /// <summary>
    /// Mod settings. Stored by BepInEx in BepInEx/config; players change them in the mod's settings screen inside the
    /// game's options (never by editing the file).
    /// </summary>
    internal static class Settings
    {
        private static ConfigFile _file;
        private static BepInEx.Configuration.ConfigEntry<bool> _debugLog, _interruptOnFocus, _position, _announceClients, _describeClients, _readDialogue, _autoReadNotifications, _hints, _money, _live, _worth;
        private static BepInEx.Configuration.ConfigEntry<bool> _listFlagged, _countFlagged, _listBuyer;
        private static BepInEx.Configuration.ConfigEntry<string> _backend;

        public static void Init(ConfigFile file)
        {
            _file = file;
            _debugLog = file.Bind("General", "DebugLog", false, "Extra diagnostic lines in the BepInEx log.");
            _backend = file.Bind("Speech", "Backend", "Auto", "Prism backend name, or Auto.");
            _interruptOnFocus = file.Bind("Speech", "InterruptOnFocus", false,
                "When moving focus with the arrows, the new item cuts off the previous item's speech (the only place the mod interrupts).");
            _position = file.Bind("Speech", "Position", false, "Say the position in the list after each item.");
            _readDialogue = file.Bind("Gameplay", "ReadDialogue", true, "Speak dialogue lines as they appear.");
            _announceClients = file.Bind("Gameplay", "AnnounceClients", true, "Announce clients arriving and leaving.");
            _describeClients = file.Bind("Gameplay", "DescribeClients", true, "Describe how a customer looks when they come to the counter.");
            _autoReadNotifications = file.Bind("Gameplay", "ReadNotifications", true, "Speak on-screen notifications as they appear.");
            _hints = file.Bind("Gameplay", "ReadHints", true, "Speak the tutorial's hints as they appear.");
            _money = file.Bind("Gameplay", "AnnounceMoney", true, "Say when the player's money changes.");
            _live = file.Bind("Gameplay", "LiveReadings", true, "Say a focused reading's new values as they change.");
            _worth = file.Bind("Items", "WorthOnFocus", true, "Say an item's estimated worth, and what was paid for it, on focus.");
            // Aids that do some of the player's searching: opt-in, so every default here is false.
            _listFlagged = file.Bind("Extra help", "ListFlaggedGoods", false, "A store section listing every stolen or contraband item you own.");
            _countFlagged = file.Bind("Extra help", "CountFlaggedGoods", false, "Say how many stolen or contraband items each place holds.");
            _listBuyer = file.Bind("Extra help", "ListBuyerGoods", false, "A store section listing your goods the customer would buy.");
        }

        public static bool DebugLog { get => _debugLog?.Value ?? false; set { if (_debugLog != null) _debugLog.Value = value; } }
        public static string SpeechBackend => _backend?.Value ?? "Auto";
        public static bool InterruptOnFocus { get => _interruptOnFocus?.Value ?? false; set { if (_interruptOnFocus != null) _interruptOnFocus.Value = value; } }
        public static bool SayPosition { get => _position?.Value ?? false; set { if (_position != null) _position.Value = value; } }
        public static bool ReadDialogue { get => _readDialogue?.Value ?? true; set { if (_readDialogue != null) _readDialogue.Value = value; } }
        public static bool AnnounceClients { get => _announceClients?.Value ?? true; set { if (_announceClients != null) _announceClients.Value = value; } }
        public static bool DescribeClients { get => _describeClients?.Value ?? true; set { if (_describeClients != null) _describeClients.Value = value; } }
        public static bool ReadNotifications { get => _autoReadNotifications?.Value ?? true; set { if (_autoReadNotifications != null) _autoReadNotifications.Value = value; } }
        public static bool ReadHints { get => _hints?.Value ?? true; set { if (_hints != null) _hints.Value = value; } }
        public static bool AnnounceMoney { get => _money?.Value ?? true; set { if (_money != null) _money.Value = value; } }
        public static bool LiveReadings { get => _live?.Value ?? true; set { if (_live != null) _live.Value = value; } }
        public static bool WorthOnFocus { get => _worth?.Value ?? true; set { if (_worth != null) _worth.Value = value; } }
        public static bool ListFlagged { get => _listFlagged?.Value ?? false; set { if (_listFlagged != null) _listFlagged.Value = value; } }
        public static bool CountFlagged { get => _countFlagged?.Value ?? false; set { if (_countFlagged != null) _countFlagged.Value = value; } }
        public static bool ListBuyerGoods { get => _listBuyer?.Value ?? false; set { if (_listBuyer != null) _listBuyer.Value = value; } }

        public static void Save() { try { _file?.Save(); } catch { } }
    }
}
