using FishNet.Broadcast;

namespace HalfSeen.Net
{
    /// <summary>Server to clients: who is in the lobby, in player order.</summary>
    public struct LobbyStateBroadcast : IBroadcast
    {
        public int[] ClientIds;
    }
}
