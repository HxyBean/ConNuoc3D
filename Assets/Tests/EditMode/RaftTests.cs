using System.Collections.Generic;
using System.Linq;
using ConNuoc.Core;
using NUnit.Framework;
using static ConNuoc.Tests.TestLevels;

namespace ConNuoc.Tests
{
    /// <summary>CORE_MECHANICS §6 rafts, their place in the §4 turn order, replay and the Solver.</summary>
    public class RaftTests
    {
        static LevelData RaftLevel(string phase, string row, params string[] objects) =>
            LevelParser.Parse($"name: Raft test\nphase: {phase}\ngrid:\n{row}\nobjects:\n{string.Join("\n", objects)}\n", "raft");

        static GridPos P(int x, int y) => new GridPos(x, y);

        /// <summary>A strip of always-flooded tiles: only a raft gets Mây across.</summary>
        static LevelData FloodedStrip(bool withRaft = true) =>
            withRaft ? RaftLevel("1 up", "S 0 0 0 H", "raft 1,0") : Grid("1 up", "S 0 0 0 H");

        // ---- floating vs grounded ----

        // Owner decision 2026-11-12: a raft floats whenever its tile is flooded (water >= h), see NOTES.md.
        [TestCase(0, 0, true)]  // a height-0 tile is always flooded: its raft always floats
        [TestCase(1, 1, true)]  // water equal to the tile height: flooded, so floating
        [TestCase(3, 3, true)]
        [TestCase(1, 2, true)]
        [TestCase(1, 0, false)] // dry tile: grounded
        [TestCase(3, 2, false)]
        public void Raft_FloatsExactlyWhenItsTileIsFlooded(int height, int water, bool floating)
        {
            Assert.That(TideRules.IsRaftFloating(height, water), Is.EqualTo(floating));
            Assert.That(TideRules.IsRaftFloating(height, water), Is.EqualTo(!TideRules.IsDry(height, water)));
        }

        [Test]
        public void Raft_SwitchesBetweenGroundedAndFloatingWithTheTide()
        {
            var level = RaftLevel("0 up", "S 1 H", "raft 1,0");
            var session = new LevelSession(level);
            var seen = new List<bool> { TideRules.IsRaftFloating(session.State, level, 0) };
            for (int i = 0; i < 5; i++)
            {
                session.Apply(W);
                seen.Add(TideRules.IsRaftFloating(session.State, level, 0));
            }
            // water 0, 1, 2, 3, 2, 1 over a height-1 tile: grounded only while the tile is dry (water 0)
            Assert.That(seen, Is.EqualTo(new[] { false, true, true, true, true, true }));
        }

        [Test]
        public void Forecast_ShowsWhenARaftWillFloat()
        {
            var level = RaftLevel("0 up", "S 1 H", "raft 1,0");
            var floating = TideForecast.RaftFloatingAt(GameState.Initial(level), level, P(1, 0));
            Assert.That(floating, Is.EqualTo(new[] { false, true, true, true, true, true, false }));
        }

        // ---- riding across flooded tiles ----

        [Test]
        public void FloatingRaft_CarriesMayAcrossFloodedTiles()
        {
            var session = new LevelSession(FloodedStrip());
            var results = PlayAll(session, R, R, R, R);

            Assert.That(results.All(r => r.SpentBeat), Is.True);
            Assert.That(results[0].Next.Rafts[0], Is.EqualTo(P(1, 0)), "stepping onto a raft does not move it");
            Assert.That(results[1].Next.Rafts[0], Is.EqualTo(P(2, 0)));
            Assert.That(results[2].Next.Rafts[0], Is.EqualTo(P(3, 0)));
            Assert.That(results[3].Next.Rafts[0], Is.EqualTo(P(3, 0)), "the lighthouse is dry: Mây steps off");
            Assert.That(session.State.Won, Is.True);
            Assert.That(session.State.Steps, Is.EqualTo(4));
        }

        [Test]
        public void RaftFollowing_IsReportedForTheView()
        {
            var session = new LevelSession(FloodedStrip());
            var results = PlayAll(session, R, R);
            Assert.That(results[0].Events, Has.No.Member(TurnEvent.RaftMoved));
            Assert.That(results[1].Events,
                Is.EqualTo(new[] { TurnEvent.PlayerMoved, TurnEvent.RaftMoved, TurnEvent.TideChanged }));
        }

        [Test]
        public void SameStrip_WithoutRaft_SweepsMay()
        {
            Assert.That(new LevelSession(FloodedStrip(withRaft: false)).Apply(R).Swept, Is.True);
        }

        [Test]
        public void StandingOnFloatingRaft_IsSafe_AndWaitDoesNotMoveIt()
        {
            var session = Play(FloodedStrip(), R, R);
            var raftBefore = session.State.Rafts[0];
            foreach (var result in PlayAll(session, W, W, W))
                Assert.That(result.Outcome, Is.EqualTo(TurnOutcome.Waited));
            Assert.That(session.State.Rafts[0], Is.EqualTo(raftBefore));
        }

        // ---- a raft never enters a dry tile ----

        [Test]
        public void MovingToDryTile_MayStepsOff_RaftStays()
        {
            var level = RaftLevel("2 up", "S 0 4 H", "raft 1,0");
            var session = Play(level, R, R);
            Assert.That(session.State.Player, Is.EqualTo(P(2, 0)));
            Assert.That(session.State.Rafts[0], Is.EqualTo(P(1, 0)));
            Assert.That(session.State.IsOnRaft, Is.False);
        }

        [Test]
        public void TileDryWhenMoving_ButFloodedAfterTheBeat_RaftStays_AndMayIsSwept()
        {
            // Water 2 when Mây moves: the height-3 tile is dry, so the raft stays. Then the water rises to 3.
            var level = RaftLevel("1 up", "S 0 3 H", "raft 1,0");
            var session = Play(level, R);
            var result = session.Apply(R);

            Assert.That(result.Swept, Is.True);
            Assert.That(result.Attempted.Player, Is.EqualTo(P(2, 0)));
            Assert.That(result.Attempted.Rafts[0], Is.EqualTo(P(1, 0)));
            Assert.That(session.State.Player, Is.EqualTo(P(1, 0)), "turn cancelled: Mây is back on the raft");
        }

        [Test]
        public void TileFloodedWhenMoving_ButDryAfterTheBeat_RaftFollows_ThenGrounds()
        {
            // Water 2 when Mây moves: the height-2 tile is flooded, so the raft follows. Then the water falls to 1.
            var level = RaftLevel("3 down", "S 0 2 4 H", "raft 1,0");
            var session = Play(level, R, R);

            Assert.That(session.State.Rafts[0], Is.EqualTo(P(2, 0)));
            Assert.That(session.State.Tide.Level, Is.EqualTo(1));
            Assert.That(TideRules.IsRaftFloating(session.State, level, 0), Is.False);

            session.Apply(R);
            Assert.That(session.State.Player, Is.EqualTo(P(3, 0)));
            Assert.That(session.State.Rafts[0], Is.EqualTo(P(2, 0)), "a grounded raft stays put");
        }

        // ---- water equal to the tile height (owner decision 2026-11-12) ----

        [Test]
        public void RaftOnAJustFloodedTile_Floats_AndCarriesMayToAnotherJustFloodedTile()
        {
            // Water 1 rising: Mây steps on the raft (water 2). The height-2 raft tile is just flooded: floating.
            // Next move: the other height-2 tile is just flooded too, so the raft carries her (water 3).
            var level = RaftLevel("1 up", "S 2 2 H", "raft 1,0");
            var session = Play(level, R);
            Assert.That(TideRules.IsRaftFloating(session.State, level, 0), Is.True, "water 2 on a height-2 tile");

            var result = session.Apply(R);
            Assert.That(result.Outcome, Is.EqualTo(TurnOutcome.Moved));
            Assert.That(result.Next.Rafts[0], Is.EqualTo(P(2, 0)));
        }

        [Test]
        public void RaftBetweenHeight0Tiles_AlwaysMoves_EvenAtLowTide()
        {
            // The owner's case: raft on h0, h0 to the right, water 0. The raft follows, then the water is 1.
            var level = RaftLevel("1 down", "S 0 0 H", "raft 1,0");
            var session = Play(level, R);
            Assert.That(session.State.Tide.Level, Is.EqualTo(0));

            var result = session.Apply(R);
            Assert.That(result.Outcome, Is.EqualTo(TurnOutcome.Moved));
            Assert.That(result.Next.Rafts[0], Is.EqualTo(P(2, 0)));
            Assert.That(result.Next.Tide.Level, Is.EqualTo(1));
        }

        [TestCase("1 down")] // water 1 falling to 0
        [TestCase("1 up")]   // water 1 rising to 2
        public void RaftFromHeight1ToHeight0_AtWater1_Moves(string phase)
        {
            // Mây already stands on the raft when the water is 1 (she starts there: S is rock, so step on first).
            var level = RaftLevel(phase == "1 down" ? "2 down" : "0 up", "S 1 0 H", "raft 1,0");
            var session = Play(level, R);
            Assert.That(session.State.Tide.Level, Is.EqualTo(1));

            var result = session.Apply(R);
            Assert.That(result.Outcome, Is.EqualTo(TurnOutcome.Moved));
            Assert.That(result.Next.Rafts[0], Is.EqualTo(P(2, 0)));
        }

        // ---- grounded raft = a step of height h + 1 ----

        [Test]
        public void GroundedRaft_OnADryTile_IsSafe()
        {
            // Water 2 falling: Mây steps on the raft of a height-2 tile and the water drops to 1: dry tile, grounded.
            var level = RaftLevel("2 down", "S 2 H", "raft 1,0");
            var result = new LevelSession(level).Apply(R);

            Assert.That(result.Outcome, Is.EqualTo(TurnOutcome.Moved));
            Assert.That(TideRules.IsRaftFloating(result.Next, level, 0), Is.False, "raft is grounded");
            Assert.That(TideRules.IsDry(level.HeightAt(P(1, 0)) + 1, result.Next.Tide.Level), Is.True,
                "as a step of height h + 1 it is dry");
        }

        [Test]
        public void SameTile_WithoutRaft_Sweeps()
        {
            Assert.That(new LevelSession(Grid("1 up", "S 2 H")).Apply(R).Swept, Is.True);
        }

        [Test]
        public void GroundedRaft_DoesNotMove_MayLeavesItLikeANormalTile()
        {
            // Raft on a height-3 tile at water 2 is grounded; stepping onto the height-0 tile (still flooded after
            // the water falls to 1) sweeps Mây.
            var level = RaftLevel("3 down", "S 3 0 H", "raft 1,0");
            var session = Play(level, R);
            Assert.That(TideRules.IsRaftFloating(session.State, level, 0), Is.False);

            var result = session.Apply(R);
            Assert.That(result.Swept, Is.True);
            Assert.That(result.Attempted.Rafts[0], Is.EqualTo(P(1, 0)));
            Assert.That(session.State.Player, Is.EqualTo(P(1, 0)));
        }

        // ---- one raft per tile ----

        [Test]
        public void Parser_RejectsTwoRaftsOnOneTile()
        {
            var error = Assert.Throws<LevelParseException>(() =>
                RaftLevel("1 up", "S 0 0 H", "raft 1,0", "raft 1,0"));
            Assert.That(error.LineNumber, Is.EqualTo(7)); // the second "raft 1,0"
        }

        [Test]
        public void FloatingRaft_DoesNotEnterAnotherRaftsTile_MayChangesRafts()
        {
            var level = RaftLevel("1 up", "S 0 0 H", "raft 1,0", "raft 2,0");
            var session = Play(level, R);
            var result = session.Apply(R);

            Assert.That(result.Outcome, Is.EqualTo(TurnOutcome.Moved));
            Assert.That(result.Events, Has.No.Member(TurnEvent.RaftMoved));
            Assert.That(session.State.Rafts, Is.EqualTo(new[] { P(1, 0), P(2, 0) }));
            Assert.That(session.State.Player, Is.EqualTo(P(2, 0)));
            Assert.That(session.State.IsOnRaft, Is.True);
        }

        [Test]
        public void NoReachableState_EverHasTwoRaftsOnOneTile()
        {
            var level = RaftLevel("1 up", "S 0 0 0\n0 0 0 H", "raft 1,0", "raft 1,1");
            var seen = new HashSet<GameState>(GameState.SameSituation) { GameState.Initial(level) };
            var frontier = new Queue<GameState>(seen);
            bool anyRaftMoved = false;

            while (frontier.Count > 0)
            {
                var state = frontier.Dequeue();
                foreach (var action in new[] { U, D, L, R, W })
                {
                    var result = TideRules.Step(state, level, action);
                    if (!result.SpentBeat || !seen.Add(result.Next)) continue;
                    Assert.That(result.Next.Rafts.Distinct().Count(), Is.EqualTo(2), $"two rafts share a tile in {result.Next}");
                    anyRaftMoved |= result.Events.Contains(TurnEvent.RaftMoved);
                    frontier.Enqueue(result.Next);
                }
            }
            Assert.That(anyRaftMoved, Is.True, "the search must actually move rafts");
            Assert.That(seen.Count, Is.GreaterThan(20));
        }

        // ---- undo and ActionLog replay ----

        [Test]
        public void Undo_PutsTheRaftBack()
        {
            var session = Play(FloodedStrip(), R, R);
            Assert.That(session.State.Rafts[0], Is.EqualTo(P(2, 0)));
            session.Apply(GameAction.Undo);
            Assert.That(session.State.Rafts[0], Is.EqualTo(P(1, 0)));
        }

        [Test]
        public void ReplayWithRafts_RebuildsIdenticalStateAndUndoStack()
        {
            var level = FloodedStrip();
            // R onto the raft, R ride, W, R ride, Undo, L ride back.
            var original = Play(level, R, R, W, R, GameAction.Undo, L);
            Assert.That(original.State.Rafts[0], Is.EqualTo(P(1, 0)), "the raft rode back left");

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

        // ---- Solver ----

        [Test]
        public void Solver_UsesTheRaft()
        {
            var result = Solver.Solve(FloodedStrip());
            Assert.That(result.Par, Is.EqualTo(4));
            Assert.That(result.Solution, Is.EqualTo(new[] { R, R, R, R }));
        }

        [Test]
        public void Solver_WithoutTheRaft_FindsNoSolution()
        {
            Assert.That(Solver.Solve(FloodedStrip(withRaft: false)).Solved, Is.False);
        }

        [Test]
        public void Solver_ChangingRafts()
        {
            var level = RaftLevel("1 up", "S 0 0 H", "raft 1,0", "raft 2,0");
            var result = Solver.Solve(level);
            Assert.That(result.Par, Is.EqualTo(3));
            Assert.That(Play(level, result.Solution.ToArray()).State.Won, Is.True);
        }
    }
}
