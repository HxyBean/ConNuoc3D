using System.Collections.Generic;
using ConNuoc.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ConNuoc.Tests
{
    /// <summary>Level fixtures and small helpers shared by the EditMode tests.</summary>
    static class TestLevels
    {
        public const string Level04Path = "Assets/Levels/04_hai_loi.txt";

        /// <summary>The real Level 04 file from the project, so the tests also guard the data.</summary>
        public static LevelData Level04()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(Level04Path);
            Assert.That(asset, Is.Not.Null, $"Missing {Level04Path}");
            return LevelParser.Parse(asset.text, "04_hai_loi");
        }

        /// <summary>A tiny level from grid rows, e.g. Grid("0 up", "S 1 H").</summary>
        public static LevelData Grid(string phase, params string[] rows)
        {
            var text = $"name: Test\nphase: {phase}\ngrid:\n{string.Join("\n", rows)}\n";
            return LevelParser.Parse(text, "test");
        }

        /// <summary>Plays actions through a session and returns it.</summary>
        public static LevelSession Play(LevelData level, params GameAction[] actions)
        {
            var session = new LevelSession(level);
            foreach (var action in actions) session.Apply(action);
            return session;
        }

        /// <summary>Plays actions one by one, returning every result (for checking a specific turn).</summary>
        public static List<StepResult> PlayAll(LevelSession session, params GameAction[] actions)
        {
            var results = new List<StepResult>();
            foreach (var action in actions) results.Add(session.Apply(action));
            return results;
        }

        public static readonly GameAction U = GameAction.Up;
        public static readonly GameAction D = GameAction.Down;
        public static readonly GameAction L = GameAction.Left;
        public static readonly GameAction R = GameAction.Right;
        public static readonly GameAction W = GameAction.Wait;
    }
}
