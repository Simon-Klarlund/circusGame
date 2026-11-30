namespace CircusGame.Networking
{
    /// <summary>
    /// Shared network constants for the co-op session.
    /// </summary>
    public static class NetworkDefaults
    {
        /// <summary>The game is designed for 1 to 4 players. Milestone 1 is tested with 2.</summary>
        public const int MaxPlayers = 4;

        /// <summary>UDP port used for direct IP / LAN sessions (forward this port, or use Tailscale).</summary>
        public const ushort Port = 7777;

        public const string LoopbackAddress = "127.0.0.1";

        /// <summary>The host listens on every network interface, so LAN and Tailscale peers can reach it.</summary>
        public const string ListenOnAllAddresses = "0.0.0.0";
    }
}
