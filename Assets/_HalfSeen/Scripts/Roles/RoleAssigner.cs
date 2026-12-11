using System;
using HalfSeen.Core;

namespace HalfSeen.Roles
{
    /// <summary>Gives every player a different role. Plain C# so it can be tested.</summary>
    public static class RoleAssigner
    {
        /// <summary>
        /// Returns one role per player, in player order. ATLAS is always included,
        /// so a 2-player demo still has a carrier.
        /// </summary>
        public static RoleType[] Assign(int playerCount, Random random)
        {
            if (playerCount < 1 || playerCount > 3)
                throw new ArgumentOutOfRangeException(nameof(playerCount));

            RoleType[] sensors = { RoleType.Prism, RoleType.Cipher };
            if (random.Next(2) == 1) (sensors[0], sensors[1]) = (sensors[1], sensors[0]);

            var roles = new RoleType[playerCount];
            roles[0] = RoleType.Atlas;
            for (int i = 1; i < playerCount; i++) roles[i] = sensors[i - 1];

            // Shuffle who gets which role (Fisher-Yates).
            for (int i = roles.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (roles[i], roles[j]) = (roles[j], roles[i]);
            }
            return roles;
        }
    }
}
