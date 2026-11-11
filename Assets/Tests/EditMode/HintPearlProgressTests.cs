using System.IO;
using System.Linq;
using ConNuoc.Core;
using ConNuoc.Game;
using NUnit.Framework;
using UnityEngine;
using static ConNuoc.Tests.TestLevels;

namespace ConNuoc.Tests
{
    /// <summary>§8 pearls, hint tiers (§9, owner decisions) and the progress JSON (§10).</summary>
    public class HintPearlProgressTests
    {
        static LevelData Parse(string phase, string grid, params string[] objects) =>
            LevelParser.Parse($"name: T\nphase: {phase}\ngrid:\n{grid}\nobjects:\n{string.Join("\n", objects)}\n", "t");

        static GridPos P(int x, int y) => new GridPos(x, y);

        // ---- pearls ----

        [Test]
        public void Pearl_IsPickedUpWhenAnAcceptedTurnEndsOnIt()
        {
            var level = Parse("0 up", "S 4 H", "pearl 1,0");
            var result = new LevelSession(level).Apply(R);
            Assert.That(result.Next.PearlsCollected[0], Is.True);
            Assert.That(result.Events, Has.Member(TurnEvent.PearlCollected));
            Assert.That(result.Next.PearlCount, Is.EqualTo(1));
        }

        [Test]
        public void Pearl_OnAFloodedTile_IsNotPickedUpBySweptTurn()
        {
            var level = Parse("0 up", "S 1 H", "pearl 1,0");
            var result = new LevelSession(level).Apply(R);
            Assert.That(result.Swept, Is.True);
            Assert.That(result.Attempted.PearlsCollected[0], Is.False);
            Assert.That(result.Next.PearlCount, Is.EqualTo(0));
        }

        [Test]
        public void Pearl_IsPickedUpFromARaft()
        {
            var level = Parse("1 up", "S 0 0 0 H", "raft 1,0", "pearl 2,0");
            var session = Play(level, R, R);
            Assert.That(session.State.Rafts[0], Is.EqualTo(P(2, 0)));
            Assert.That(session.State.PearlsCollected[0], Is.True);
        }

        [Test]
        public void Pearl_UndoPutsItBack_AndReplayKeepsIt()
        {
            var level = Parse("0 up", "S 4 4 H", "pearl 1,0");
            var session = Play(level, R, R);
            var restored = ActionLog.Replay(level, ActionLog.Deserialize(session.Log.Serialize()));
            Assert.That(restored.State, Is.EqualTo(session.State));

            session.Apply(GameAction.Undo);
            session.Apply(GameAction.Undo);
            Assert.That(session.State.PearlCount, Is.EqualTo(0));
        }

        [Test]
        public void Pearl_IsCountedOnce_EvenWhenWalkingBackOverIt()
        {
            var level = Parse("0 up", "S 4 4 H", "pearl 1,0");
            var result = Play(level, R, R, L).State;
            Assert.That(result.PearlCount, Is.EqualTo(1));
        }

        [Test]
        public void Pearls_DoNotChangePar()
        {
            var level = Parse("0 up", "S 4 4 H\n4 4 4 4", "pearl 1,1");
            Assert.That(Solver.Solve(level).Par, Is.EqualTo(3));
        }

        // ---- hint plan (Solver driven) ----

        [Test]
        public void Hint_Level04_RouteIsTheLowerPath()
        {
            var level = Level04();
            var plan = HintPlanner.Plan(level, GameState.Initial(level));
            Assert.That(plan.Solvable, Is.True);
            Assert.That(plan.FromStart, Is.False);
            Assert.That(plan.Route, Has.Member(P(3, 3)), "the height-2 tile of the lower path");
            Assert.That(plan.Route, Has.No.Member(P(3, 1)), "never the height-1 tiles of the upper path");
            Assert.That(plan.Route.Last(), Is.EqualTo(level.Goal));
        }

        [Test]
        public void Hint_Level04_KeyBeatIsTheWaitBeforeTheSandTile()
        {
            var level = Level04();
            var plan = HintPlanner.Plan(level, GameState.Initial(level));
            Assert.That(plan.KeyKind, Is.EqualTo(HintKeyKind.Wait));
            Assert.That(plan.KeyTile, Is.EqualTo(P(2, 3)));
            Assert.That(plan.KeyBeat, Is.EqualTo(4));
            Assert.That(plan.ActionsBeforeKey, Is.EqualTo(3));
        }

        [Test]
        public void Hint_FromMidLevel_PlansFromTheCurrentState()
        {
            var level = Level04();
            var state = Play(level, D, D).State;
            var plan = HintPlanner.Plan(level, state);
            Assert.That(plan.Route.First(), Is.EqualTo(P(1, 3)));
            Assert.That(plan.Solution.Count, Is.EqualTo(7));
            Assert.That(plan.KeyBeat, Is.EqualTo(4), "beats count from the level start");
        }

        [Test]
        public void Hint_KeyBeatCanBeALeverPull()
        {
            var level = Parse("0 up", "4 S 1 H", "gate 0,0 zone A", "zone A: 2,0");
            var plan = HintPlanner.Plan(level, GameState.Initial(level));
            Assert.That(plan.KeyKind, Is.EqualTo(HintKeyKind.Lever));
            Assert.That(plan.KeyTile, Is.EqualTo(P(0, 0)));
            Assert.That(plan.KeyBeat, Is.EqualTo(1));
        }

        [Test]
        public void Hint_WhenTheCurrentStateCannotWin_PlansFromAReset()
        {
            // Riding the raft to the dead end leaves it stranded: the lighthouse is unreachable from there.
            var level = Parse("1 up", "0 S 0 0 H", "raft 2,0");
            var stuck = GameState.Initial(level).WithRaftAt(0, P(0, 0));
            Assert.That(Solver.Solve(level, stuck).Solved, Is.False);

            var plan = HintPlanner.Plan(level, stuck);
            Assert.That(plan.Solvable, Is.True);
            Assert.That(plan.FromStart, Is.True);
            Assert.That(plan.Route.First(), Is.EqualTo(level.Start));
        }

        [Test]
        public void Hint_SolutionReplaysToAWin()
        {
            var level = Level04();
            var plan = HintPlanner.Plan(level, GameState.Initial(level));
            Assert.That(Play(level, plan.Solution.ToArray()).State.Won, Is.True);
        }

        // ---- hint unlocking ----

        [Test]
        public void HintTracker_LockedAtFirst()
        {
            var hints = new HintTracker();
            Assert.That(hints.IsAvailable, Is.False);
            Assert.That(hints.Advance(), Is.EqualTo(0));
        }

        [Test]
        public void HintTracker_OpensAfterTwoMinutes()
        {
            var hints = new HintTracker();
            hints.AddPlayTime(119f);
            Assert.That(hints.IsAvailable, Is.False);
            hints.AddPlayTime(1f);
            Assert.That(hints.IsAvailable, Is.True);
        }

        [Test]
        public void HintTracker_OpensAfterFiveResets()
        {
            var hints = new HintTracker();
            for (int i = 0; i < 4; i++) hints.RecordReset();
            Assert.That(hints.IsAvailable, Is.False);
            hints.RecordReset();
            Assert.That(hints.IsAvailable, Is.True);
        }

        [Test]
        public void HintTracker_EachPressOpensTheNextTier_UpToThree()
        {
            var hints = new HintTracker();
            hints.AddPlayTime(HintTracker.UnlockSeconds);
            Assert.That(new[] { hints.Advance(), hints.Advance(), hints.Advance(), hints.Advance() },
                Is.EqualTo(new[] { 1, 2, 3, 3 }));
        }

        // ---- progress JSON ----

        string folder;

        [SetUp]
        public void MakeFolder()
        {
            folder = Path.Combine(Path.GetTempPath(), "ConNuocTests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
        }

        [TearDown]
        public void RemoveFolder()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        [Test]
        public void Progress_RoundTripsThroughJson_AndLeavesNoTempFile()
        {
            string path = Path.Combine(folder, ProgressStore.FileName);
            var data = new ProgressData();
            data.RecordWin("04_hai_loi", 10, 9, new[] { true, false, true });
            data.settings.haptics = false;
            ProgressStore.Save(data, path);
            ProgressStore.Save(data, path); // second save goes through the replace path

            var loaded = ProgressStore.Load(path);
            Assert.That(loaded.IsCleared("04_hai_loi"), Is.True);
            Assert.That(loaded.StarsFor("04_hai_loi"), Is.EqualTo(2));
            Assert.That(loaded.Find("04_hai_loi").pearls, Is.EquivalentTo(new[] { 0, 2 }));
            Assert.That(loaded.settings.haptics, Is.False);
            Assert.That(File.Exists(path + ".tmp"), Is.False);
        }

        [Test]
        public void Progress_MissingOrCorruptFile_GivesFreshProgress()
        {
            string path = Path.Combine(folder, ProgressStore.FileName);
            Assert.That(ProgressStore.Load(path).levels, Is.Empty);
            File.WriteAllText(path, "{ not json");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("starting fresh"));
            Assert.That(ProgressStore.Load(path).levels, Is.Empty);
        }

        [Test]
        public void Progress_KeepsBestStarsAndSteps()
        {
            var data = new ProgressData();
            data.RecordWin("a", 9, 9, new bool[0]);
            data.RecordWin("a", 14, 9, new bool[0]);
            Assert.That(data.StarsFor("a"), Is.EqualTo(3));
            Assert.That(data.Find("a").bestSteps, Is.EqualTo(9));
        }

        [Test]
        public void Progress_PearlsAddUpAcrossWins_WithoutDuplicates()
        {
            var data = new ProgressData();
            data.RecordWin("a", 5, 5, new[] { true, false });
            data.RecordWin("a", 5, 5, new[] { true, true });
            data.RecordWin("b", 5, 5, new[] { true });
            Assert.That(data.TotalPearls, Is.EqualTo(3));
        }

        [Test]
        public void Database_UnlocksLevelsInOrder_AndBonusAtTenPearls()
        {
            var database = ScriptableObject.CreateInstance<LevelDatabase>();
            database.SetLevels(new[] { Text("01"), Text("02"), Text("03") }, new[] { Text("b1") });
            var data = new ProgressData();

            Assert.That(database.IsUnlocked(0, data), Is.True);
            Assert.That(database.IsUnlocked(1, data), Is.False);
            data.RecordWin("01", 3, 3, new bool[0]);
            Assert.That(database.IsUnlocked(1, data), Is.True);
            Assert.That(database.IsUnlocked(2, data), Is.False);

            Assert.That(database.IsBonus(3), Is.True);
            Assert.That(database.IsUnlocked(3, data), Is.False);
            data.RecordWin("02", 3, 3, Enumerable.Repeat(true, 10).ToArray());
            Assert.That(database.IsUnlocked(3, data), Is.True);
            Assert.That(database.NextIndex(2), Is.EqualTo(-1), "the regular path ends before the bonus levels");
            Object.DestroyImmediate(database);
        }

        static TextAsset Text(string name) => new TextAsset("name: x\nphase: 0 up\ngrid:\nS H\n") { name = name };
    }
}
