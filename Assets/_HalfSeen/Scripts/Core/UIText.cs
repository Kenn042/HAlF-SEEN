using UnityEngine;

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
        public const string PickUpLoot = "E  Pick up the loot";
        public const string DropLoot = "E  Drop  (look down first to set it down gently)";
        public const string LootShattered = "The loot shattered!";
        public const string PanelPrompt = "Type the 4-digit code  -  Backspace to delete  -  Enter to submit";
        public const string PanelIdle = "ENTER CODE";
        public const string PanelLocked = "LOCKED";
        public const string DoorOpen = "VAULT OPEN";
        public static string Alarm(float seconds) => $"ALARM!  Wrong code: -{seconds:F0} s";
        public static string PanelLog(string code, int player, int secondsLeft, bool correct) =>
            $"Last code: {code}  by P{player}  at {TimeLeft(secondsLeft)}  {(correct ? "OPEN" : "WRONG")}";
        public const string PingReady = "Q  Laser Ping  ready";
        public static string PingCooldown(float seconds) => $"Q  Laser Ping  {Mathf.CeilToInt(seconds)} s";
        public static string PingBy(int player) => $"LASER PING by P{player}: everyone sees the lasers";
        public static string LootValue(float dollars, float fraction) =>
            $"LOOT  ${dollars:N0}  ({fraction * 100f:F0}%)";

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

        public const string YourRole = "YOUR ROLE";
        public const string Briefing = "BRIEFING";
        public static string StartsIn(int seconds) => $"The heist starts in {seconds}";
        public static string TimeLeft(int seconds) => $"{seconds / 60}:{seconds % 60:00}";

        public static string RoleGoal(RoleType role)
        {
            switch (role)
            {
                case RoleType.Prism: return "You see the lasers. Nobody else does. Guide ATLAS through them.";
                case RoleType.Cipher: return "You see the hidden UV codes. Find the vault code and tell the team.";
                case RoleType.Atlas: return "You see no hazards at all. Only you can carry the loot. Listen to the others.";
                default: return string.Empty;
            }
        }

        public static string RoleControls(RoleType role)
        {
            const string move = "WASD move  -  Mouse look  -  Shift sprint  -  Ctrl crouch";
            switch (role)
            {
                case RoleType.Prism: return move + "\nQ  Laser Ping: shows every laser to everyone for a few seconds";
                case RoleType.Cipher: return move + "\nE  use the code panel by the vault door";
                case RoleType.Atlas: return move + "\nE  pick up / drop the loot (look down to set it down gently), and use the lift";
                default: return move;
            }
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
