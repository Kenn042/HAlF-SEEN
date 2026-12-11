namespace HalfSeen.Core
{
    /// <summary>Round flow after the lobby. See MASTER_PROMPT 7.7.</summary>
    public enum RoundPhase
    {
        Waiting,
        Briefing,
        Heist,
        Vote,
        Result,
        Replay
    }
}
