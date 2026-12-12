namespace HalfSeen.Replay
{
    /// <summary>
    /// Where each value sits in a replay frame, and how finely it is sent:
    /// [time] [per player: eye x, y, z, yaw, pitch] [loot x, y, z, qx, qy, qz, qw, value] [per laser: start xyz, end xyz].
    /// </summary>
    public readonly struct ReplayLayout
    {
        public const int PlayerFloats = 5;
        public const int LootFloats = 8;
        public const int LaserFloats = 6;

        private const float TimeScale = 1000f;     // 1 ms, up to 32 s
        private const float PositionScale = 100f;  // 1 cm, up to 327 m
        private const float AngleScale = 100f;     // 0.01 degree
        private const float RotationScale = 30000f;
        private const float ValueScale = 1f;       // whole dollars, up to $32,767

        public readonly int Players;
        public readonly int Lasers;

        public ReplayLayout(int players, int lasers)
        {
            Players = players;
            Lasers = lasers;
        }

        public int Stride => 1 + Players * PlayerFloats + LootFloats + Lasers * LaserFloats;
        public int PlayerAt(int player) => 1 + player * PlayerFloats;
        public int LootAt => 1 + Players * PlayerFloats;
        public int LaserAt(int laser) => LootAt + LootFloats + laser * LaserFloats;

        public float[] Scales()
        {
            var scales = new float[Stride];
            scales[0] = TimeScale;
            for (int p = 0; p < Players; p++)
            {
                int at = PlayerAt(p);
                scales[at] = scales[at + 1] = scales[at + 2] = PositionScale;
                scales[at + 3] = scales[at + 4] = AngleScale;
            }
            int loot = LootAt;
            scales[loot] = scales[loot + 1] = scales[loot + 2] = PositionScale;
            for (int i = 3; i < 7; i++) scales[loot + i] = RotationScale;
            scales[loot + 7] = ValueScale;
            for (int l = 0; l < Lasers; l++)
            {
                int at = LaserAt(l);
                for (int i = 0; i < LaserFloats; i++) scales[at + i] = PositionScale;
            }
            return scales;
        }
    }
}
