namespace HalfSeen.Core
{
    /// <summary>Single source of truth for layer indices, names and masks.</summary>
    public static class GameLayers
    {
        public const int LaserVisuals = 8;
        public const int CipherUV = 9;
        public const int AcousticWaves = 10;
        public const int PowerCables = 11;
        public const int Environment = 12;
        public const int Player = 13;
        public const int Loot = 14;

        public const int FirstIndex = LaserVisuals;

        /// <summary>Names in index order, starting at <see cref="FirstIndex"/>.</summary>
        public static readonly string[] Names =
        {
            "LaserVisuals", "CipherUV", "AcousticWaves", "PowerCables",
            "Environment", "Player", "Loot"
        };

        /// <summary>Everything a laser beam can hit.</summary>
        public const int LaserHitMask = (1 << Environment) | (1 << Player) | (1 << Loot);

        private const int SensorMask =
            (1 << LaserVisuals) | (1 << CipherUV) | (1 << AcousticWaves) | (1 << PowerCables);

        /// <summary>Camera culling mask for a role: everything except other roles' sensor layers.</summary>
        public static int CullingMaskFor(RoleType role)
        {
            int mask = ~SensorMask;
            if (role == RoleType.Prism) mask |= 1 << LaserVisuals;
            if (role == RoleType.Cipher) mask |= 1 << CipherUV;
            return mask;
        }
    }
}
