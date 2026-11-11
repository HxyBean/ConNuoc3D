using System.Collections.Generic;
using System.Linq;
using ConNuoc.Core;
using ConNuoc.Input;
using NUnit.Framework;
using static ConNuoc.Tests.TestLevels;

namespace ConNuoc.Tests
{
    /// <summary>CORE_MECHANICS §7 gates and zones: lever pulls, lock/unlock timing, several zones, input, replay, Solver.</summary>
    public class GateTests
    {
        static LevelData Parse(string phase, string grid, params string[] objects) =>
            LevelParser.Parse($"name: Gate test\nphase: {phase}\ngrid:\n{grid}\nobjects:\n{string.Join("\n", objects)}\n", "gate");

        static GridPos P(int x, int y) => new GridPos(x, y);

        /// <summary>Lever (0,0) left of Mây; zone A is the height-1 tile between Mây and the lighthouse.</summary>
        static LevelData OneZone(string phase = "0 up") =>
            Parse(phase, "4 S 1 H", "gate 0,0 zone A", "zone A: 2,0");

        static int ZoneWater(GameState state, LevelData level, GridPos tile) => TideRules.WaterLevelAt(state, level, tile);

        // ---- the pull itself ----

        [Test]
        public void MoveTowardLever_PullsIt_MayStaysPut_OneBeat()
        {
            var level = OneZone();
            var result = new LevelSession(level).Apply(L);

            Assert.That(result.Outcome, Is.EqualTo(TurnOutcome.LeverPulled));
            Assert.That(result.Next.Player, Is.EqualTo(P(1, 0)));
            Assert.That(result.Next.Steps, Is.EqualTo(1));
            Assert.That(result.Next.Tide.Level, Is.EqualTo(1));
            Assert.That(result.Events, Is.EqualTo(new[] { TurnEvent.LeverPulled, TurnEvent.TideChanged }));
        }

        [Test]
        public void MoveBesideLever_NotTowardIt_IsANormalMove()
        {
            var level = TwoZones();
            var result = new LevelSession(level).Apply(D); // lever A is left, lever B is right
            Assert.That(result.Outcome, Is.EqualTo(TurnOutcome.Moved));
            Assert.That(result.Next.ZoneLockLevels, Has.All.EqualTo(GameState.ZoneUnlocked));
        }

        // ---- lock timing ----

        [Test]
        public void FirstPull_LocksTheLevelTheZoneHasNow_BeforeThisBeatChangesIt()
        {
            var level = OneZone("2 up");
            var next = new LevelSession(level).Apply(L).Next;
            Assert.That(next.ZoneLockLevels[0], Is.EqualTo(2), "locked at the level when pulled, not the new 3");
            Assert.That(next.Tide.Level, Is.EqualTo(3));
            Assert.That(ZoneWater(next, level, P(2, 0)), Is.EqualTo(2));
        }

        [Test]
        public void LockedZone_HoldsItsLevel_WhileTheSharedTideCycles()
        {
            var level = OneZone();
            var session = Play(level, L);
            foreach (int expectedShared in new[] { 2, 3, 2, 1, 0, 1 })
            {
                session.Apply(W);
                Assert.That(session.State.Tide.Level, Is.EqualTo(expectedShared));
                Assert.That(ZoneWater(session.State, level, P(2, 0)), Is.EqualTo(0));
            }
        }

        [Test]
        public void Lock_KeepsTheZoneDry_SoMayCanCross()
        {
            var session = Play(OneZone(), L, R, R);
            Assert.That(session.State.Won, Is.True);
            Assert.That(session.State.Steps, Is.EqualTo(3));
        }

        [Test]
        public void WithoutThePull_TheSameStepIsSwept()
        {
            Assert.That(new LevelSession(OneZone()).Apply(R).Swept, Is.True);
        }

        [Test]
        public void LockPulledFromInsideTheZone_SavesMayThisBeat()
        {
            // Mây stands on the height-1 zone tile at water 0. Waiting would raise it to 1 and sweep her;
            // pulling locks the zone at 0 before the water changes.
            var level = Parse("0 up", "S 1 4\n4 4 H", "gate 2,0 zone A", "zone A: 1,0");
            var inZone = GameState.Initial(level).WithPlayer(P(1, 0));

            Assert.That(TideRules.Step(inZone, level, W).Swept, Is.True);
            var pull = TideRules.Step(inZone, level, R);
            Assert.That(pull.Outcome, Is.EqualTo(TurnOutcome.LeverPulled));
            Assert.That(ZoneWater(pull.Next, level, P(1, 0)), Is.EqualTo(0));
        }

        // ---- unlock timing ----

        [Test]
        public void SecondPull_RejoinsTheSharedTide_InThatSameBeat()
        {
            var level = OneZone();
            var session = Play(level, L, W);              // locked at 0, shared now 2
            var result = session.Apply(L);                // unlock; shared goes to 3

            Assert.That(result.Outcome, Is.EqualTo(TurnOutcome.LeverPulled));
            Assert.That(result.Next.IsZoneLocked(0), Is.False);
            Assert.That(ZoneWater(result.Next, level, P(2, 0)), Is.EqualTo(3), "jumps straight to the shared level");

            session.Apply(W);
            Assert.That(ZoneWater(session.State, level, P(2, 0)), Is.EqualTo(session.State.Tide.Level));
        }

        [Test]
        public void UnlockThatFloodsMay_IsSwept_AndTheZoneStaysLocked()
        {
            var level = Parse("1 up", "S 1 4\n4 4 H", "gate 2,0 zone A", "zone A: 1,0");
            var lockedInZone = GameState.Initial(level).WithPlayer(P(1, 0)).WithZoneLock(0, 0);

            var result = TideRules.Step(lockedInZone, level, R);
            Assert.That(result.Swept, Is.True);
            Assert.That(result.Events, Is.EqualTo(new[] { TurnEvent.LeverPulled, TurnEvent.TideChanged, TurnEvent.Swept }));
            Assert.That(result.Attempted.IsZoneLocked(0), Is.False);
            Assert.That(result.Next, Is.SameAs(lockedInZone));
        }

        // ---- two zones with different phases ----

        /// <summary>Mây between lever A (left) and lever B (right); zone A = (0,1) height 1, zone B = (1,1) height 2.</summary>
        static LevelData TwoZones() => Parse("0 up", "4 S 4\n1 2 H",
            "gate 0,0 zone A", "gate 2,0 zone B", "zone A: 0,1", "zone B: 1,1");

        [Test]
        public void TwoZones_LockedAtDifferentBeats_HoldDifferentLevels()
        {
            var level = TwoZones();
            var session = Play(level, L, W, R); // A locks at 0, B locks at 2, shared now 3

            Assert.That(session.State.Tide.Level, Is.EqualTo(3));
            Assert.That(ZoneWater(session.State, level, P(0, 1)), Is.EqualTo(0));
            Assert.That(ZoneWater(session.State, level, P(1, 1)), Is.EqualTo(2));

            session.Apply(W);
            Assert.That(session.State.Tide.Level, Is.EqualTo(2));
            Assert.That(ZoneWater(session.State, level, P(0, 1)), Is.EqualTo(0));
            Assert.That(ZoneWater(session.State, level, P(1, 1)), Is.EqualTo(2));
        }

        [Test]
        public void TwoZones_UnlockingOne_LeavesTheOtherLocked()
        {
            var level = TwoZones();
            var session = Play(level, L, W, R, W, W, L); // ... unlock A while the shared tide goes 1 → 0

            Assert.That(session.State.Tide.Level, Is.EqualTo(0));
            Assert.That(session.State.IsZoneLocked(0), Is.False);
            Assert.That(ZoneWater(session.State, level, P(0, 1)), Is.EqualTo(0));
            Assert.That(ZoneWater(session.State, level, P(1, 1)), Is.EqualTo(2), "zone B is still held");

            session.Apply(W);
            Assert.That(ZoneWater(session.State, level, P(0, 1)), Is.EqualTo(1), "A follows the shared tide again");
            Assert.That(ZoneWater(session.State, level, P(1, 1)), Is.EqualTo(2));
        }

        [Test]
        public void TwoZones_ForecastDiffersPerZone()
        {
            var level = TwoZones();
            var state = Play(level, L, W, R).State;
            Assert.That(TideForecast.LevelsAt(state, level, P(0, 1)), Has.All.EqualTo(0));
            Assert.That(TideForecast.LevelsAt(state, level, P(1, 1)), Has.All.EqualTo(2));
            Assert.That(TideForecast.LevelsAt(state, level, P(2, 1)), Is.EqualTo(new[] { 3, 2, 1, 0, 1, 2, 3 }));
        }

        // ---- rafts and levers ----

        [Test]
        public void PullFromARaft_TheRaftStaysPut()
        {
            var level = Parse("1 up", "S 0 4 H", "raft 1,0", "gate 2,0 zone A", "zone A: 1,0");
            var session = Play(level, R);
            var result = session.Apply(R);

            Assert.That(result.Outcome, Is.EqualTo(TurnOutcome.LeverPulled));
            Assert.That(result.Next.Player, Is.EqualTo(P(1, 0)));
            Assert.That(result.Next.Rafts[0], Is.EqualTo(P(1, 0)));
            Assert.That(TideRules.IsRaftFloating(result.Next, level, 0), Is.True, "locked at 2 over a height-0 tile");
        }

        // ---- input: swipe toward or tap the adjacent lever ----

        [Test]
        public void TapOnAdjacentLever_IsAMoveTowardIt_WhichPullsIt()
        {
            var level = OneZone();
            var state = GameState.Initial(level);
            var tap = TapMapper.Map(P(0, 0), state.Player, insideBoard: true);

            Assert.That(tap.Kind, Is.EqualTo(TapKind.Move));
            Assert.That(tap.Action, Is.EqualTo(L));
            Assert.That(TideRules.Step(state, level, tap.Action).Outcome, Is.EqualTo(TurnOutcome.LeverPulled));
        }

        [Test]
        public void SwipeTowardLever_PullsIt()
        {
            var level = OneZone();
            var swipe = GestureMath.ClassifySwipe(-60f, 5f, GestureMath.DpToPixels(GestureMath.SwipeThresholdDp, 160f));
            Assert.That(swipe, Is.EqualTo(Direction.Left));
            var result = TideRules.Step(GameState.Initial(level), level, GameAction.Move(swipe.Value));
            Assert.That(result.Outcome, Is.EqualTo(TurnOutcome.LeverPulled));
        }

        [Test]
        public void TapOnLeverTwoTilesAway_IsOnlyAPreview()
        {
            var level = TwoZones();
            var tap = TapMapper.Map(P(0, 0), P(2, 1), insideBoard: true);
            Assert.That(tap.Kind, Is.EqualTo(TapKind.Preview));
        }

        // ---- undo, replay, Solver ----

        [Test]
        public void Undo_RestoresTheLock()
        {
            var session = Play(OneZone(), L);
            Assert.That(session.State.IsZoneLocked(0), Is.True);
            session.Apply(GameAction.Undo);
            Assert.That(session.State.IsZoneLocked(0), Is.False);
        }

        [Test]
        public void ReplayWithLeverPulls_RebuildsIdenticalStateAndUndoStack()
        {
            var level = TwoZones();
            var original = Play(level, L, W, R, W, GameAction.Undo, W, L, R);
            var restored = ActionLog.Replay(level, ActionLog.Deserialize(original.Log.Serialize()));

            Assert.That(restored.State, Is.EqualTo(original.State));
            Assert.That(restored.Undo.Count, Is.EqualTo(original.Undo.Count));
            Assert.That(Drain(restored), Is.EqualTo(Drain(original)));
        }

        static List<GameState> Drain(LevelSession session)
        {
            var states = new List<GameState>();
            while (session.Undo.TryPop(out var state)) states.Add(state);
            return states;
        }

        [Test]
        public void Solver_PullsTheLeverWhenItIsShorter()
        {
            var result = Solver.Solve(OneZone());
            Assert.That(result.Par, Is.EqualTo(3));
            Assert.That(result.Solution, Is.EqualTo(new[] { L, R, R }));
        }

        [Test]
        public void Solver_SameBoardWithoutGate_NeedsToWaitForLowTide()
        {
            Assert.That(Solver.Solve(Grid("0 up", "4 S 1 H")).Par, Is.EqualTo(7));
        }

        [Test]
        public void Solver_SolutionsUsingLevers_ReplayToAWin()
        {
            var level = TwoZones();
            var result = Solver.Solve(level);
            Assert.That(result.Solved, Is.True);
            var session = Play(level, result.Solution.ToArray());
            Assert.That(session.State.Won, Is.True);
            Assert.That(session.State.Steps, Is.EqualTo(result.Par));
        }
    }
}
