using System.Collections.Generic;
using ConNuoc.Core;
using ConNuoc.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ConNuoc.Tests
{
    /// <summary>
    /// "What you see is the rule" over real play (stage 4): along every level's Solver solution, Mây never
    /// looks under water on an accepted turn, every floating raft has water under it and every grounded raft
    /// lies on its tile. A swept turn does look under water.
    /// </summary>
    public class BoardLookTests
    {
        const float Tolerance = 1e-5f;
        readonly BoardMetrics metrics = new BoardMetrics();

        static IEnumerable<string> LevelIds()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:TextAsset", new[] { "Assets/Levels" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith(".txt") && !path.Contains("/Bonus/")) yield return System.IO.Path.GetFileNameWithoutExtension(path);
            }
        }

        static LevelData Load(string id) =>
            LevelParser.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/Levels/{id}.txt").text, id);

        [TestCaseSource(nameof(LevelIds))]
        public void AlongTheSolution_MayAndRaftsLookLikeTheRules(string id)
        {
            var level = Load(id);
            var session = new LevelSession(level);
            AssertLooksRight(level, session.State);
            foreach (var action in Solver.Solve(level).Solution)
            {
                session.Apply(action);
                AssertLooksRight(level, session.State);
            }
            Assert.IsTrue(session.State.Won, "the solution must win");
        }

        [Test]
        public void SweptTurn_LooksUnderWater()
        {
            var level = Load("04_hai_loi");
            var session = new LevelSession(level);
            session.Apply(GameAction.Right);
            var swept = session.Apply(GameAction.Right);
            Assert.IsTrue(swept.Swept);
            var attempted = swept.Attempted;
            float water = metrics.WaterY(TideRules.WaterLevelAt(attempted, level, attempted.Player));
            Assert.Less(metrics.StandY(level, attempted, attempted.Player), water, "she sinks below the surface");
        }

        void AssertLooksRight(LevelData level, GameState state)
        {
            string at = $"beat {state.Steps}";
            float stand = metrics.StandY(level, state, state.Player);
            float water = metrics.WaterY(TideRules.WaterLevelAt(state, level, state.Player));
            Assert.Greater(stand, water, $"{at}: Mây must stand above the water");
            for (int i = 0; i < state.Rafts.Count; i++) AssertRaftLooksRight(level, state, i, at);
        }

        void AssertRaftLooksRight(LevelData level, GameState state, int raft, string at)
        {
            var tile = state.Rafts[raft];
            int height = level.HeightAt(tile);
            int water = TideRules.WaterLevelAt(state, level, tile);
            float bottom = metrics.RaftBottomY(height, water);
            if (TideRules.IsRaftFloating(state, level, raft))
                Assert.Greater(bottom, metrics.TopY(height), $"{at}: floating raft {raft} needs water under it");
            else
                Assert.AreEqual(metrics.TopY(height), bottom, Tolerance, $"{at}: grounded raft {raft} lies on its tile");
            Assert.Greater(metrics.RaftDeckY(height, water), metrics.WaterY(water), $"{at}: raft {raft} deck above water");
        }
    }
}
