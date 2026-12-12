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
        public static string PingBy(int player) => $"LASER PING by P{player}: everyone sees the lasers";

        public const string Host = "HOST";
        public const string Join = "JOIN";
        public const string Quit = "QUIT";
        public const string Start = "START";
        public const string Leave = "LEAVE";
        public const string Lobby = "LOBBY";
        public const string IpPlaceholder = "Host IP, e.g. 192.168.0.10";
        public const string StartingHost = "Starting host...";
        public const string HostFailed = "Could not start the host. Is another game already running?";
        public const string WebAddressPlaceholder = "wss://your-game-server.example";
        public const string WebAddressInvalid = "Enter a WebSocket URL, without a path.";
        public const string WebJoinFailed = "Could not connect to the game server.";
        public const string JoinFailed = "Could not connect. Check the IP and the firewall.";
        public const string RoomFull = "Room is full.";
        public const string GameInProgress = "That game has already started.";
        public const string ConnectionLost = "Connection lost.";
        public const string WaitingForHost = "Waiting for the host to start...";

        public static string Connecting(string ip) => $"Connecting to {ip}...";
        public static string YourIp(string ip) => $"Your IP: {ip}";

        public const string Play = "PLAY";
        public const string OrJoin = "OR JOIN A FRIEND";
        public const string HostIpHint = "Tell the other players this IP";
        public const string SlotWaiting = "Waiting...";
        public const string SlotReady = "Ready";
        public const string SlotYou = "YOU";
        public const string SlotHost = "HOST";
        public static string PlayerName(int number) => $"Player {number}";
        public static string NeedPlayers(int have, int need) => $"Waiting for players  {have}/{need}";
        public const string Loot = "LOOT";
        public const string LaserPing = "LASER PING";
        public const string Ready = "READY";
        public const string Controls = "CONTROLS";
        public static string Seconds(float seconds) => $"{Mathf.CeilToInt(seconds)} s";
        public static string Dollars(float dollars) => $"${dollars:N0}";
        public static string Percent(float fraction) => $"{fraction * 100f:F0}%";

        public static string RoleTagline(RoleType role)
        {
            switch (role)
            {
                case RoleType.Prism: return "Sees the lasers";
                case RoleType.Cipher: return "Reads the hidden codes";
                case RoleType.Atlas: return "Sees nothing. Carries the loot.";
                default: return string.Empty;
            }
        }

        // ----- Lift, Double Agent -----
        public const string ExtractPrompt = "E  Ride the lift out with the loot";
        public const string DoubleAgent = "DOUBLE AGENT";
        public const string SecretRole = "YOUR ROLE  -  SECRETLY THE DOUBLE AGENT";
        public const string TraitorGoal =
            "You are the double agent. Make the loot arrive damaged or late, and do not get voted out. Nobody else knows.";

        // ----- Vote -----
        public const string Vote = "VOTE";
        public const string VoteQuestion = "Who was the double agent?";
        public const string NoTraitorOption = "There was no traitor";
        public static string VotesCast(int cast, int of) => $"{cast}/{of} voted";
        public static string YouVoted(string choice) => $"You voted: {choice}. Waiting for the others...";
        public static string VoteEndsIn(int seconds) => $"Vote ends in {seconds}";
        public static string VoteOption(int player, RoleType role) => $"{PlayerName(player)}  -  {RoleName(role)}";

        public static string HeistEndLine(HeistEnd reason, float v, float startValue)
        {
            string value = $"{Dollars(v * startValue)} ({Percent(v)})";
            switch (reason)
            {
                case HeistEnd.Extracted: return $"The loot reached the lift: {value}";
                case HeistEnd.Shattered: return "The loot shattered. Nothing to sell.";
                default:
                    return v > 0f ? $"Time ran out with the loot on the lift: {value}" : "Time ran out. The loot never left the vault.";
            }
        }

        // ----- Result -----
        public const string Result = "RESULT";
        public const string TeamPayout = "TEAM PAYOUT";
        public const string AgentPayout = "AGENT PAYOUT";
        public const string Votes = "VOTES";
        public const string NoVote = "no vote";
        public const string NoTraitorReveal = "There was no traitor.";
        public const string PlayAgain = "PLAY AGAIN";
        public const string WaitingForHostNext = "Waiting for the host...";
        public static string TraitorReveal(int player, RoleType role) =>
            $"The double agent was {PlayerName(player)} ({RoleName(role)})";
        public static string VoteLine(string voter, string choice) => $"{voter}  ->  {choice}";
        public static string ChoiceName(int choice) => choice == 0 ? NoTraitorOption : PlayerName(choice);

        public static string OutcomeName(Outcome outcome)
        {
            switch (outcome)
            {
                case Outcome.CleanHeist: return "CLEAN HEIST";
                case Outcome.TeamWin: return "TEAM WIN";
                case Outcome.HiddenAgent: return "HIDDEN AGENT";
                case Outcome.PyrrhicDraw: return "PYRRHIC DRAW";
                case Outcome.AuditVictory: return "AUDIT VICTORY";
                case Outcome.ParanoiaComedy: return "PARANOIA COMEDY";
                default: return "FAILED HEIST";
            }
        }

        public static string OutcomeLine(Outcome outcome)
        {
            switch (outcome)
            {
                case Outcome.CleanHeist: return "The loot came out almost perfect, and nobody got away with lying.";
                case Outcome.TeamWin: return "The loot came out in one piece, more or less. The team gets paid.";
                case Outcome.HiddenAgent: return "The loot came out, but the double agent fooled you and takes a cut.";
                case Outcome.PyrrhicDraw: return "You caught the double agent, but the loot was ruined.";
                case Outcome.AuditVictory: return "The loot was ruined and the double agent got away with it.";
                case Outcome.ParanoiaComedy: return "There was no traitor. You voted out an innocent friend.";
                default: return "No traitor, just a bad night. The loot was lost.";
            }
        }

        // ----- Replay -----
        public const string WatchReplay = "WATCH REPLAY";
        public const string ReplayTitle = "REPLAY  -  WHAT EVERYONE REALLY SAW";
        public const string Pause = "PAUSE";
        public const string PlayButton = "PLAY";
        public const string Restart = "RESTART";
        public const string Skip = "SKIP";
        public const string ReplayLoading = "Loading the replay...";
        public static string ReplayTime(float now, float total) => $"{now:F1} / {total:F1} s";
        public static string ReplayEventName(int type, int player)
        {
            string who = player > 0 ? "  " + PlayerName(player) : string.Empty;
            switch (type)
            {
                case 0: return "LASER HIT" + who;
                case 1: return "LOOT DAMAGED";
                case 2: return "CODE ENTERED" + who;
                case 3: return "WRONG CODE" + who;
                default: return "LASER PING" + who;
            }
        }

        // ----- Round stats -----
        public const string Stats = "ROUND STATS";
        public static string MostLaserHits(int player, int count) => $"Most laser hits: {PlayerName(player)} ({count})";
        public const string NoLaserHits = "Nobody touched a laser";
        public static string MostWrongCodes(int player, int count) => $"Wrong codes: {PlayerName(player)} ({count})";
        public const string NoWrongCodes = "No wrong codes";
        public static string LootDamage(float dollars, int hits) => $"Loot damage: {Dollars(dollars)} in {hits} hit{(hits == 1 ? "" : "s")}";
        public const string NoLootDamage = "The loot was never scratched";
        public static string HeistTime(float seconds) => $"Heist time: {TimeLeft(Mathf.RoundToInt(seconds))}";

        // ----- Demo debug panel (host only) -----
        public const string DebugTitle = "DEMO  -  F9";
        public static string DebugFps(float fps) => $"FPS  {fps:F0}";
        public static string DebugPing(long ms) => $"Ping  {ms} ms";
        public static string DebugPhase(string phase, int seconds) => $"Phase  {phase}  ({seconds} s)";
        public static string DebugPlayer(int player, RoleType role, bool traitor) =>
            $"{PlayerName(player)}  {RoleName(role)}{(traitor ? "  <color=#FF4538>TRAITOR</color>" : "")}";
        public static string DebugTraitor(int player) => $"Double agent: {PlayerName(player)}";

        public static string QualityPreset(bool laptop) => laptop ? "Quality: LAPTOP   (F10)" : "Quality: HIGH   (F10)";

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
