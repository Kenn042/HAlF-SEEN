using FishNet.Broadcast;

namespace HalfSeen.Net
{
    /// <summary>Server to one client: why it is about to be disconnected.</summary>
    public struct JoinRefusedBroadcast : IBroadcast
    {
        public bool RoomFull;
    }
}
