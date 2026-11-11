using ConNuoc.Core;
using ConNuoc.Game;
using NUnit.Framework;
using static ConNuoc.Tests.TestLevels;

namespace ConNuoc.Tests
{
    /// <summary>Locks the 3D contract of 01_CAU_TRUC_GAME.md §7: what the board shows must match TideRules.</summary>
    public class BoardMetricsTests
    {
        const float Tolerance = 1e-5f;
        readonly BoardMetrics metrics = new BoardMetrics();

        [Test]
        public void DefaultMetrics_AreValid() => Assert.IsTrue(metrics.IsValid(out var reason), reason);

        // ---- dry / flooded (§7.2) ----

        [Test]
        public void TileLooksFlooded_ExactlyWhenHeightIsAtMostWater()
        {
            for (int h = 0; h <= LevelData.RockHeight; h++)
            for (int w = 0; w <= 3; w++)
            {
                bool looksFlooded = metrics.TopY(h) < metrics.WaterY(w);
                Assert.AreEqual(!TideRules.IsDry(h, w), looksFlooded, $"h{h} w{w}");
            }
        }

        [Test]
        public void WaterSurface_StaysAtLeastHalfAStepFromEveryTileTop()
        {
            for (int h = 0; h <= LevelData.RockHeight; h++)
            for (int w = 0; w <= 3; w++)
            {
                float distance = System.Math.Abs(metrics.TopY(h) - metrics.WaterY(w));
                Assert.GreaterOrEqual(distance, metrics.Gap - Tolerance, $"h{h} w{w}");
            }
        }

        // ---- rafts (§7.3) ----

        [Test]
        public void FloatingRaftOnJustFloodedTile_HasWaterUnderIt()
        {
            // Owner decision 2026-11-12: water = h floats the raft, with only G of water above the tile top.
            for (int h = 0; h <= 3; h++)
                Assert.Greater(metrics.RaftBottomY(h, h), metrics.TopY(h), $"h{h} w{h}");
        }

        [Test]
        public void GroundedRaft_RestsOnTheTileTop()
        {
            for (int h = 1; h <= 3; h++)
            for (int w = 0; w < h; w++)
                Assert.AreEqual(metrics.TopY(h), metrics.RaftBottomY(h, w), Tolerance, $"h{h} w{w}");
        }

        [Test]
        public void FloatingRaft_HasWaterUnderIt_AndItsDeckAboveWater()
        {
            for (int h = 0; h <= 3; h++)
            for (int w = h; w <= 3; w++)
            {
                Assert.Greater(metrics.RaftBottomY(h, w), metrics.TopY(h), $"h{h} w{w}");
                Assert.Greater(metrics.RaftDeckY(h, w), metrics.WaterY(w), $"h{h} w{w}");
            }
        }

        [Test]
        public void DeepDraftOnTinySteps_IsReportedInvalid()
        {
            var deep = new BoardMetrics { step = 0.1f, raftDraft = 0.08f };
            Assert.IsFalse(deep.IsValid(out _));
            Assert.LessOrEqual(deep.RaftBottomY(1, 1), deep.TopY(1), "with these numbers the raft sinks into its tile");
        }

        // ---- walls (NOTES.md, step 0.5) ----

        [Test]
        public void Level04_BackRowWallIsTall_InnerWallMatchesRock()
        {
            var level = Level04();
            float rock = metrics.TopY(LevelData.RockHeight);
            Assert.Greater(metrics.WallTopY(level, new GridPos(1, 0)), rock, "back row: nothing behind");
            Assert.Greater(metrics.WallTopY(level, new GridPos(0, 1)), rock, "a wall behind it");
            Assert.AreEqual(rock, metrics.WallTopY(level, new GridPos(2, 2)), Tolerance, "a height-3 tile behind it");
        }

        [Test]
        public void RingOutsideTheGrid_FrontRowStaysLow_InFrontOfOpenTiles()
        {
            // Level 12 has no border: its last row (y = 10) is open ground, so the ring in front of it
            // must not stand taller than rock and hide that row's water.
            var level = LevelParser.Parse(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.TextAsset>(
                "Assets/Levels/12_hai_dang_cuoi.txt").text, "12_hai_dang_cuoi");
            float rock = metrics.TopY(LevelData.RockHeight);
            Assert.AreEqual(rock, metrics.WallTopY(level, new GridPos(0, level.Height)), Tolerance, "front ring before H");
            Assert.Greater(metrics.WallTopY(level, new GridPos(3, -1)), rock, "back ring: nothing behind");
            Assert.Greater(metrics.WallTopY(level, new GridPos(-1, 5)), rock, "side ring: off the grid behind it");
        }

        [Test]
        public void BlockTopY_UsesWallHeightForWalls_AndTileHeightOtherwise()
        {
            var level = Level04();
            Assert.AreEqual(metrics.WallTopY(level, new GridPos(2, 2)), metrics.BlockTopY(level, new GridPos(2, 2)), Tolerance);
            Assert.AreEqual(metrics.TopY(3), metrics.BlockTopY(level, new GridPos(2, 1)), Tolerance);
        }

        // ---- where Mây stands (§7.4) ----

        [Test]
        public void StandY_IsTheTileTop_WithoutARaft()
        {
            var level = Level04();
            var state = new LevelSession(level).State;
            Assert.AreEqual(metrics.TopY(LevelData.RockHeight), metrics.StandY(level, state, level.Start), Tolerance);
        }

        [Test]
        public void StandY_IsTheRaftDeck_OnARaft()
        {
            var level = LevelParser.Parse("name: T\nphase: 1 up\ngrid:\nS 0 H\nobjects:\nraft 1,0\n", "raft");
            var state = new LevelSession(level).State;
            var raftTile = new GridPos(1, 0);
            Assert.AreEqual(metrics.RaftDeckY(0, 1), metrics.StandY(level, state, raftTile), Tolerance);
        }
    }
}
