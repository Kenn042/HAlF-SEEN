using FishNet.Broadcast;

namespace HalfSeen.Net
{
    /// <summary>Browser room leader to dedicated server: start, watch replay or return.</summary>
    public struct LobbyActionRequest : IBroadcast
    {
        public byte Action;
    }
}
