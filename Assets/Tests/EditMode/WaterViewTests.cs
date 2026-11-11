using ConNuoc.Core;
using ConNuoc.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ConNuoc.Tests
{
    /// <summary>Which body of water covers which tile (01_CAU_TRUC_GAME.md §7.5): shared tide, one per zone, none on walls.</summary>
    public class WaterViewTests
    {
        static LevelData Level06() =>
            LevelParser.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Levels/06_cua_cong.txt").text, "06_cua_cong");

        static GridPos P(int x, int y) => new GridPos(x, y);

        [Test]
        public void Walls_HaveNoWater()
        {
            var level = Level06();
            Assert.AreEqual(WaterView.NoBody, WaterView.BodyIndexOf(level, P(0, 0)));
            Assert.AreEqual(WaterView.NoBody, WaterView.BodyIndexOf(level, P(2, 2)));
        }

        [Test]
        public void TilesOutsideZones_ShareTheTide()
        {
            var level = Level06();
            Assert.AreEqual(WaterView.SharedBody, WaterView.BodyIndexOf(level, level.Start));
            Assert.AreEqual(WaterView.SharedBody, WaterView.BodyIndexOf(level, P(1, 2)), "the lever tile of zone A is not in zone A");
        }

        [Test]
        public void ZoneTiles_GetTheirZonesBody_InFileOrder()
        {
            var level = Level06();
            Assert.AreEqual(1, WaterView.BodyIndexOf(level, P(3, 1)), "zone A");
            Assert.AreEqual(2, WaterView.BodyIndexOf(level, P(5, 3)), "zone B");
        }

        [Test]
        public void EveryTileOfABody_HasTheSameWaterLevel_InAnyReachableBeat()
        {
            var level = Level06();
            var session = new LevelSession(level);
            var solution = Solver.Solve(level).Solution;
            foreach (var action in solution)
            {
                session.Apply(action);
                AssertBodiesAreLevel(level, session.State);
            }
        }

        static void AssertBodiesAreLevel(LevelData level, GameState state)
        {
            var levelOfBody = new int[level.Zones.Count + 1];
            for (int i = 0; i < levelOfBody.Length; i++) levelOfBody[i] = -1;
            for (int y = 0; y < level.Height; y++)
            for (int x = 0; x < level.Width; x++)
            {
                int body = WaterView.BodyIndexOf(level, P(x, y));
                if (body == WaterView.NoBody) continue;
                int water = TideRules.WaterLevelAt(state, level, P(x, y));
                if (levelOfBody[body] < 0) levelOfBody[body] = water;
                Assert.AreEqual(levelOfBody[body], water, $"body {body} at {x},{y}, beat {state.Steps}");
            }
        }
    }
}
