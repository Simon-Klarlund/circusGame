namespace CircusGame.Lobby
{
    /// <summary>English text for the main menu and the lobby (CH-1, CH-2).</summary>
    public static class MainMenuTexts
    {
        public const string Tagline = "A travelling freakshow by day. A cigarette factory by night.";
        public const string NewGame = "New Game";
        public const string Continue = "Continue";
        public const string ContinueSoon = "Saved games are coming soon";
        public const string JoinGame = "Join Game";
        public const string Settings = "Settings";
        public const string Quit = "Quit";
        public const string Back = "Back";

        public const string NewGameTitle = "New Game";
        public const string NewGameBody = "Host a co-op game for 1 to 4 players. Friends join over LAN, Tailscale or a forwarded UDP port.";
        public const string Port = "Port (UDP)";
        public const string HostButton = "Open Lobby";

        public const string JoinTitle = "Join Game";
        public const string JoinBody = "Ask the host for their address (for example 192.168.1.20, or 100.x.y.z from Tailscale).";
        public const string HostAddress = "Host address";
        public const string JoinButton = "Join";

        public const string LobbyTitle = "Lobby";
        public const string ChapterLine = "Chapter 1: Braila";
        public const string InviteTitle = "Invite friends";
        public const string InviteBody = "Friends pick Join Game and type this address:";
        public const string Copy = "Copy";
        public const string Copied = "Copied!";
        public const string Players = "Crew";
        public const string HostTag = "HOST";
        public const string ReadyTag = "READY";
        public const string NotReadyTag = "not ready";
        public const string EmptySeat = "empty seat";
        public const string Ready = "Ready";
        public const string NotReady = "Not ready";
        public const string Play = "Play";
        public const string PlayWaiting = "Play (not everyone is ready)";
        public const string WaitingForHost = "Waiting for the host to press Play...";
        public const string Wardrobe = "O: change your look";
        public const string Leave = "Leave";
        public const string StopHosting = "Close lobby";
        public const string Connecting = "Connecting...";
        public const string Cancel = "Cancel";
        public const string Unknown = "unknown";

        public const string Credits = "Credits";
        public const string StageBuilder = "Stage builder (prototype)";
        public const string Kicker = "THE TRAVELLING FAMILY CIRCUS PRESENTS";

        /// <summary>The credits card (ST-4): the team, then the free assets from Assets/ThirdParty/CREDITS.md.</summary>
        public static readonly string[] CreditLines =
        {
            "<b>Made by</b>  Peter & Simown",
            "<b>Built with</b>  Unity 6 and a lot of cheap cigarettes",
            "",
            "<b>Free assets (CC0)</b>",
            "Kenney: city, car, nature, furniture, food and survival kits, UI and sounds",
            "Quaternius: cars, base characters and animations",
            "Poly Haven: skies and textures  ·  ambientCG: materials and decals",
            "",
            "<b>Fonts (SIL OFL 1.1)</b>",
            "Rye, Sancreek, Ruslan Display, Alfa Slab One, Oswald, IBM Plex Sans",
            "",
            "Full list: Assets/ThirdParty/CREDITS.md",
        };

        public const string PortError = "The port must be a number between 1 and 65535.";

        /// <summary>The name shown for a player seat (slot is 0-based).</summary>
        public static string PlayerName(int slot) => slot >= 0 ? $"Player {slot + 1}" : "Player";

        public static string ReadyCount(int ready, int others) => $"{ready}/{others} ready";
    }
}
