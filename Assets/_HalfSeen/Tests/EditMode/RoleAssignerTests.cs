using System.Linq;
using HalfSeen.Core;
using HalfSeen.Roles;
using NUnit.Framework;

namespace HalfSeen.Tests
{
    public class RoleAssignerTests
    {
        [Test]
        public void ThreePlayers_GetThreeDifferentRoles()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                RoleType[] roles = RoleAssigner.Assign(3, new System.Random(seed));
                CollectionAssert.AreEquivalent(new[] { RoleType.Prism, RoleType.Cipher, RoleType.Atlas }, roles);
            }
        }

        [Test]
        public void AnyCount_AlwaysHasAtlas()
        {
            for (int count = 1; count <= 3; count++)
                Assert.IsTrue(RoleAssigner.Assign(count, new System.Random(count)).Contains(RoleType.Atlas));
        }
    }
}
