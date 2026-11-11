using ConNuoc.Core;
using NUnit.Framework;

namespace ConNuoc.Tests
{
    /// <summary>§8 star rating and the 6-beat forecast used by the gauge and the long-press preview (§9, §11).</summary>
    public class ForecastAndStarsTests
    {
        [TestCase(9, 9, 3)]
        [TestCase(10, 9, 2)]
        [TestCase(12, 9, 2)]
        [TestCase(13, 9, 1)]
        [TestCase(5, 0, 1)]
        public void Stars_FollowPar(int steps, int par, int stars)
        {
            Assert.That(StarRating.For(steps, par), Is.EqualTo(stars));
        }

        [Test]
        public void SharedLevels_AreNowPlusSixBeats()
        {
            var state = GameState.Initial(TestLevels.Level04());
            Assert.That(TideForecast.SharedLevels(state), Is.EqualTo(new[] { 0, 1, 2, 3, 2, 1, 0 }));
        }

        [Test]
        public void DryAt_HeightTwoTile_FromLevelStart()
        {
            var level = TestLevels.Level04();
            var dry = TideForecast.DryAt(GameState.Initial(level), level, new GridPos(3, 3));
            Assert.That(dry, Is.EqualTo(new[] { true, true, false, false, false, true, true }));
        }

        [Test]
        public void DryAt_RockIsAlwaysDry()
        {
            var level = TestLevels.Level04();
            Assert.That(TideForecast.DryAt(GameState.Initial(level), level, level.Start), Has.All.True);
        }

        [Test]
        public void LevelsAt_LockedZoneStaysPut()
        {
            var level = LevelParser.Parse("name: T\nphase: 0 up\ngrid:\nS 2 1 H\nobjects:\nzone A: 2,0\n");
            var state = GameState.Initial(level).WithZoneLock(0, 1);
            Assert.That(TideForecast.LevelsAt(state, level, new GridPos(2, 0)), Has.All.EqualTo(1));
        }
    }
}
