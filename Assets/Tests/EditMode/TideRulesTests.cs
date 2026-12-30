using ConNuoc.Core;
using NUnit.Framework;
using static ConNuoc.Tests.TestLevels;

namespace ConNuoc.Tests
{
    /// <summary>CORE_MECHANICS §2–5 on small purpose-built boards.</summary>
    public class TideRulesTests
    {
        static StepResult Step(LevelData level, GameState state, GameAction action) =>
            TideRules.Step(state, level, action);

        static StepResult StepFromStart(LevelData level, GameAction action) =>
            Step(level, GameState.Initial(level), action);

        // ---- §2 dry / flooded ----

        [TestCase(1, 0, true)]
        [TestCase(1, 1, false)]
        [TestCase(2, 1, true)]
        [TestCase(2, 3, false)]
        [TestCase(0, 0, false)]
        [TestCase(3, 3, false)]
        public void Tile_IsDry_OnlyWhenHeightAboveWater(int height, int water, bool dry)
        {
            Assert.That(TideRules.IsDry(height, water), Is.EqualTo(dry));
        }

        [Test]
        public void Rock_StartAndLighthouse_NeverFlood()
        {
            var level = Grid("0 up", "S 4 H");
            var state = GameState.Initial(level);
            for (int beat = 0; beat < TidePhase.CycleLength; beat++)
            {
                for (int x = 0; x < 3; x++)
                    Assert.That(TideRules.IsDry(state, level, new GridPos(x, 0)), Is.True, $"x={x} tide {state.Tide}");
                state = state.WithTide(state.Tide.Next());
            }
        }

        [Test]
        public void Wall_NeverFloods()
        {
            var level = Grid("2 up", "S # H");
            var state = GameState.Initial(level).WithTide(new TidePhase(3, false));
            Assert.That(TideRules.IsDry(state, level, new GridPos(1, 0)), Is.True);
        }

        [Test]
        public void Moves_FollowGridAxes_YIsDown()
        {
            var level = Grid("0 up", "4 4 4", "4 S 4", "4 4 H");
            var start = GameState.Initial(level);
            Assert.That(Step(level, start, U).Next.Player, Is.EqualTo(new GridPos(1, 0)));
            Assert.That(Step(level, start, D).Next.Player, Is.EqualTo(new GridPos(1, 2)));
            Assert.That(Step(level, start, L).Next.Player, Is.EqualTo(new GridPos(0, 1)));
            Assert.That(Step(level, start, R).Next.Player, Is.EqualTo(new GridPos(2, 1)));
        }

        // ---- §3 every Move/Wait spends exactly one beat ----

        [Test]
        public void Move_AdvancesTideOneBeat()
        {
            var result = StepFromStart(Grid("0 up", "S 4 H"), R);
            Assert.That(result.Outcome, Is.EqualTo(TurnOutcome.Moved));
            Assert.That(result.Next.Tide, Is.EqualTo(new TidePhase(1, true)));
            Assert.That(result.Next.Steps, Is.EqualTo(1));
        }

        [Test]
        public void Wait_AdvancesTideOneBeat()
        {
            var result = StepFromStart(Grid("2 up", "S 4 H"), W);
            Assert.That(result.Outcome, Is.EqualTo(TurnOutcome.Waited));
            Assert.That(result.Next.Tide, Is.EqualTo(new TidePhase(3, false)));
            Assert.That(result.Next.Steps, Is.EqualTo(1));
        }

        [Test]
        public void TideFollowsCycle_OverManyTurns()
        {
            var level = Grid("0 up", "S 4 H");
            var session = Play(level, W, W, W, W, W, W, W);
            Assert.That(session.State.Tide, Is.EqualTo(new TidePhase(1, true)));
            Assert.That(session.State.Steps, Is.EqualTo(7));
        }

        [Test]
        public void Undo_Reset_Hint_AreNotTurnsForTideRules()
        {
            var level = Grid("0 up", "S 4 H");
            var start = GameState.Initial(level);
            foreach (var action in new[] { GameAction.Undo, GameAction.Reset, GameAction.Hint })
            {
                var result = Step(level, start, action);
                Assert.That(result.Outcome, Is.EqualTo(TurnOutcome.Ignored), action.ToString());
                Assert.That(result.Next, Is.SameAs(start), action.ToString());
            }
        }

        // ---- §4.1 illegal moves: bump, no beat ----

        [Test]
        public void MoveIntoWall_IsBlocked_AndSpendsNoBeat()
        {
            var level = Grid("0 up", "# S H");
            var start = GameState.Initial(level);
            var result = Step(level, start, L);
            Assert.That(result.Blocked, Is.True);
            Assert.That(result.Next, Is.SameAs(start));
            Assert.That(result.Events, Is.EqualTo(new[] { TurnEvent.PlayerBumped }));
        }

        [TestCase(Direction.Left)]
        [TestCase(Direction.Up)]
        [TestCase(Direction.Down)]
        public void MoveOffGrid_IsBlocked_AndSpendsNoBeat(Direction direction)
        {
            var level = Grid("0 up", "S 0 H");
            var start = GameState.Initial(level);
            var result = Step(level, start, GameAction.Move(direction));
            Assert.That(result.Blocked, Is.True);
            Assert.That(result.Next.Steps, Is.EqualTo(0));
            Assert.That(result.Next.Tide, Is.EqualTo(start.Tide));
        }

        // ---- §4.3 then §4.5: safety is checked AFTER the water changes ----

        [Test]
        public void SafetyUsesNewWaterLevel_DryTileThatFloodsThisBeat_Sweeps()
        {
            // Tile height 1 is dry at water 0, but the move raises the water to 1.
            var result = StepFromStart(Grid("0 up", "S 1 H"), R);
            Assert.That(result.Swept, Is.True);
        }

        [Test]
        public void SafetyUsesNewWaterLevel_FloodedTileThatDriesThisBeat_IsSafe()
        {
            // Tile height 2 is flooded at water 2, but the falling tide makes it 1 on arrival.
            var result = StepFromStart(Grid("2 down", "S 2 H"), R);
            Assert.That(result.Outcome, Is.EqualTo(TurnOutcome.Moved));
            Assert.That(result.Next.Player, Is.EqualTo(new GridPos(1, 0)));
        }

        // ---- §4.5 swept: the turn is cancelled ----

        [Test]
        public void Swept_RestoresStateFromBeforeTheTurn()
        {
            var level = Grid("0 up", "S 1 H");
            var start = GameState.Initial(level);
            var result = Step(level, start, R);
            Assert.That(result.Next, Is.SameAs(start));
            Assert.That(result.Next.Steps, Is.EqualTo(0));
            Assert.That(result.Next.Tide, Is.EqualTo(new TidePhase(0, true)));
            Assert.That(result.SpentBeat, Is.False);
        }

        [Test]
        public void Swept_ReportsAttemptedStateAndEventsForTheView()
        {
            var result = StepFromStart(Grid("0 up", "S 1 H"), R);
            Assert.That(result.Attempted.Player, Is.EqualTo(new GridPos(1, 0)));
            Assert.That(result.Attempted.Tide.Level, Is.EqualTo(1));
            Assert.That(result.Events,
                Is.EqualTo(new[] { TurnEvent.PlayerMoved, TurnEvent.TideChanged, TurnEvent.Swept }));
        }

        // ---- §4.3 locked zones keep their level (gate rules come later; lock set by hand here) ----

        [Test]
        public void LockedZone_KeepsItsWaterLevel_WhileTideMoves()
        {
            var level = LevelParser.Parse("name: T\nphase: 0 up\ngrid:\nS 2 1 H\nobjects:\nzone A: 2,0\n");
            var state = GameState.Initial(level).WithZoneLock(0, 0);
            var result = TideRules.Step(state, level, W);
            Assert.That(result.Next.Tide.Level, Is.EqualTo(1));
            Assert.That(TideRules.WaterLevelAt(result.Next, level, new GridPos(2, 0)), Is.EqualTo(0));
            Assert.That(TideRules.WaterLevelAt(result.Next, level, new GridPos(1, 0)), Is.EqualTo(1));
        }

        // ---- §4.6 win ----

        [Test]
        public void ReachingLighthouse_WinsTheLevel()
        {
            var result = StepFromStart(Grid("0 up", "S H"), R);
            Assert.That(result.Won, Is.True);
            Assert.That(result.Next.Won, Is.True);
            Assert.That(result.Next.Steps, Is.EqualTo(1));
            Assert.That(result.Events, Has.Member(TurnEvent.Won));
        }

        [Test]
        public void ActionsAfterWinning_AreIgnored()
        {
            var level = Grid("0 up", "S H");
            var won = StepFromStart(level, R).Next;
            var result = Step(level, won, W);
            Assert.That(result.Outcome, Is.EqualTo(TurnOutcome.Ignored));
            Assert.That(result.Next, Is.SameAs(won));
        }

        [Test]
        public void NotOnLighthouse_DoesNotWin()
        {
            var result = StepFromStart(Grid("0 up", "S 4 H"), R);
            Assert.That(result.Next.Won, Is.False);
            Assert.That(result.Events, Has.No.Member(TurnEvent.Won));
        }

        // ---- §5 Wait ----

        [Test]
        public void Wait_KeepsPlayerInPlace()
        {
            var level = Grid("0 up", "S 4 H");
            var result = StepFromStart(level, W);
            Assert.That(result.Next.Player, Is.EqualTo(level.Start));
            Assert.That(result.Events, Is.EqualTo(new[] { TurnEvent.PlayerWaited, TurnEvent.TideChanged }));
        }

        [Test]
        public void Wait_OnTileThatFloods_Sweeps()
        {
            var level = Grid("0 up", "S 2 H");
            var session = new LevelSession(level);
            Assert.That(session.Apply(R).Outcome, Is.EqualTo(TurnOutcome.Moved)); // water 1, tile 2 dry
            var wait = session.Apply(W);                                         // water would be 2
            Assert.That(wait.Swept, Is.True);
            Assert.That(session.State.Tide.Level, Is.EqualTo(1));
            Assert.That(session.State.Steps, Is.EqualTo(1));
        }

        [Test]
        public void Wait_OnRock_IsAlwaysSafe()
        {
            var level = Grid("0 up", "S 0 H");
            var session = new LevelSession(level);
            foreach (var result in PlayAll(session, W, W, W, W, W, W))
                Assert.That(result.Outcome, Is.EqualTo(TurnOutcome.Waited));
            Assert.That(session.State.Steps, Is.EqualTo(6));
        }

        // ---- determinism ----

        [Test]
        public void SameInput_GivesEqualResult()
        {
            var level = TestLevels.Level04();
            var a = Play(level, D, D, R, W, R, R);
            var b = Play(level, D, D, R, W, R, R);
            Assert.That(a.State, Is.EqualTo(b.State));
            Assert.That(a.State, Is.Not.SameAs(b.State));
        }
    }
}
