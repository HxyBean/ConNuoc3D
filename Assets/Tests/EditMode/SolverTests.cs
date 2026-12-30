using System.Linq;
using ConNuoc.Core;
using NUnit.Framework;
using static ConNuoc.Tests.TestLevels;

namespace ConNuoc.Tests
{
    /// <summary>§8 par and §13 "Solver returns par = 9" for Level 04.</summary>
    public class SolverTests
    {
        [Test]
        public void Level04_ParIsNine()
        {
            var result = Solver.Solve(Level04());
            TestContext.WriteLine($"Level 04: par {result.Par}, solution {string.Join(" ", result.Solution)}, " +
                                  $"{result.StatesExplored} states explored");
            Assert.That(result.Solved, Is.True);
            Assert.That(result.Par, Is.EqualTo(9));
        }

        [Test]
        public void Level04_DeclaredParMatchesSolver()
        {
            var level = Level04();
            Assert.That(Solver.Solve(level).Par, Is.EqualTo(level.Par));
        }

        [Test]
        public void Level04_SolutionReplaysToAWinInParBeats()
        {
            var level = Level04();
            var result = Solver.Solve(level);
            var session = Play(level, result.Solution.ToArray());
            Assert.That(session.State.Won, Is.True);
            Assert.That(session.State.Steps, Is.EqualTo(result.Par));
            Assert.That(session.Log.Count, Is.EqualTo(result.Solution.Count), "every solver action must be accepted");
        }

        [Test]
        public void Level04_UpperRouteCannotWin_SoSolutionUsesLowerRow()
        {
            // Two height-1 tiles in a row would need water 0 on two consecutive beats: impossible.
            var level = Level04();
            var result = Solver.Solve(level);
            var session = new LevelSession(level);
            foreach (var action in result.Solution)
            {
                session.Apply(action);
                Assert.That(session.State.Player, Is.Not.EqualTo(new GridPos(3, 1)), "solution entered the upper row");
            }
            Assert.That(result.Solution.Count(a => a == W), Is.EqualTo(1), "Level 04 needs exactly one Wait");
        }

        [Test]
        public void Solution_IsDeterministic()
        {
            var level = Level04();
            Assert.That(Solver.Solve(level).Solution, Is.EqualTo(Solver.Solve(level).Solution));
        }

        [Test]
        public void AdjacentLighthouse_ParIsOne()
        {
            var result = Solver.Solve(Grid("0 up", "S H"));
            Assert.That(result.Par, Is.EqualTo(1));
            Assert.That(result.Solution, Is.EqualTo(new[] { R }));
        }

        [Test]
        public void LevelThatNeedsWaiting_FindsTheWaits()
        {
            // Height-1 tile is only dry at water 0: from 0 up the next water 0 is 6 beats away.
            var result = Solver.Solve(Grid("0 up", "S 1 H"));
            Assert.That(result.Par, Is.EqualTo(7));
            Assert.That(result.Solution, Is.EqualTo(new[] { W, W, W, W, W, R, R }));
        }

        [Test]
        public void WalledOffLighthouse_IsUnsolvable()
        {
            var result = Solver.Solve(Grid("0 up", "S # H"));
            Assert.That(result.Solved, Is.False);
            Assert.That(result.HitStateLimit, Is.False);
            Assert.That(result.Par, Is.EqualTo(-1));
            Assert.That(result.Solution, Is.Empty);
        }

        [Test]
        public void TileThatAlwaysFloods_IsUnsolvable()
        {
            Assert.That(Solver.Solve(Grid("0 up", "S 0 H")).Solved, Is.False);
        }

        [Test]
        public void StateLimit_StopsSearchAndSaysSo()
        {
            var result = Solver.Solve(Level04(), stateLimit: 3);
            Assert.That(result.Solved, Is.False);
            Assert.That(result.HitStateLimit, Is.True);
        }

        [Test]
        public void SolveFromMidLevel_GivesRemainingBeats()
        {
            var level = Level04();
            var session = Play(level, D, D, R, W);
            var result = Solver.Solve(level, session.State);
            Assert.That(result.Par, Is.EqualTo(5)); // R R R U U
        }

        [Test]
        public void SameSituation_IgnoresStepCount()
        {
            var level = Grid("0 up", "S 4 H");
            var start = GameState.Initial(level);
            var sixWaitsLater = Play(level, W, W, W, W, W, W).State;
            Assert.That(sixWaitsLater, Is.Not.EqualTo(start));
            Assert.That(GameState.SameSituation.Equals(sixWaitsLater, start), Is.True);
            Assert.That(GameState.SameSituation.GetHashCode(sixWaitsLater),
                Is.EqualTo(GameState.SameSituation.GetHashCode(start)));
        }
    }
}
