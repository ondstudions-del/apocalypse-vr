using Apocalypse.Core;
using NUnit.Framework;

namespace Apocalypse.Tests.EditMode
{
    public class DifficultyProfileTests
    {
        [Test]
        public void Easy_IsGentlerThanHard()
        {
            var easy = DifficultyProfile.CreateRuntime(DifficultyId.Easy);
            var hard = DifficultyProfile.CreateRuntime(DifficultyId.Hard);
            Assert.Less(easy.EnemyDamageMul, hard.EnemyDamageMul);
            Assert.Less(easy.EnemyHealthMul, hard.EnemyHealthMul);
            Assert.Greater(easy.RewardMul, hard.RewardMul);
        }
    }
}
