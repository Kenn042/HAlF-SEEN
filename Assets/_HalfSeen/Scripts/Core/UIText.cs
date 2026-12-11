namespace HalfSeen.Core
{
    /// <summary>All player-facing text. Keep every UI string here so it can be localised later.</summary>
    public static class UIText
    {
        public const string GameTitle = "HALF-SEEN";
        public const string Pitch = "Everyone sees half. Someone is lying.";

        public const string RolePrism = "PRISM";
        public const string RoleCipher = "CIPHER";
        public const string RoleAtlas = "ATLAS";

        public const string OnlyAtlasCanCarry = "Only ATLAS can carry this.";

        public const string Host = "HOST";
        public const string Join = "JOIN";
        public const string Quit = "QUIT";
        public const string Start = "START";
        public const string Leave = "LEAVE";
        public const string Lobby = "LOBBY";
        public const string IpPlaceholder = "Host IP, e.g. 192.168.0.10";
        public const string StartingHost = "Starting host...";
        public const string HostFailed = "Could not start the host. Is another game already running?";
        public const string JoinFailed = "Could not connect. Check the IP and the firewall.";
        public const string RoomFull = "Room is full.";
        public const string GameInProgress = "That game has already started.";
        public const string ConnectionLost = "Connection lost.";
        public const string WaitingForHost = "Waiting for the host to start...";

        public static string Connecting(string ip) => $"Connecting to {ip}...";
        public static string YourIp(string ip) => $"Your IP: {ip}";

        public static string LobbySlot(int number, bool taken, bool isLocal)
        {
            if (!taken) return $"Player {number}: <color=#777777>waiting</color>";
            return $"Player {number}: ready{(isLocal ? " (you)" : string.Empty)}";
        }

        public static string RoleName(RoleType role)
        {
            switch (role)
            {
                case RoleType.Prism: return RolePrism;
                case RoleType.Cipher: return RoleCipher;
                case RoleType.Atlas: return RoleAtlas;
                default: return string.Empty;
            }
        }
    }
}
