using ConNuoc.Core;
using NUnit.Framework;
using static ConNuoc.Tests.TestLevels;

namespace ConNuoc.Tests
{
    /// <summary>CORE_MECHANICS §13, rule cases on Level 04 "Hai lối".</summary>
    public class Level04Tests
    {
        static readonly GameAction[] LowerRoute = { D, D, R, W, R, R, R, U, U };

        [Test]
        public void RightTwiceFromStart_SecondMoveIsSwept()
        {
            var session = new LevelSession(Level04());
            var results = PlayAll(session, R, R);

            Assert.That(results[0].Outcome, Is.EqualTo(TurnOutcome.Moved));
            Assert.That(results[1].Swept, Is.True);
            // The swept move would have put Mây on height 1 with the water at 2.
            Assert.That(results[1].Attempted.Player, Is.EqualTo(new GridPos(3, 1)));
            Assert.That(session.Level.HeightAt(results[1].Attempted.Player), Is.EqualTo(1));
            Assert.That(results[1].Attempted.Tide.Level, Is.EqualTo(2));
            // State stays as after the first move.
            Assert.That(session.State.Player, Is.EqualTo(new GridPos(2, 1)));
            Assert.That(session.State.Steps, Is.EqualTo(1));
        }

        [Test]
        public void LowerRouteWithWait_WinsOnBeatNine()
        {
            var session = new LevelSession(Level04());
            var results = PlayAll(session, LowerRoute);

            for (int i = 0; i < results.Count; i++)
                Assert.That(results[i].SpentBeat, Is.True, $"action {i + 1} ({LowerRoute[i]}) was {results[i].Outcome}");
            Assert.That(results[results.Count - 1].Won, Is.True);
            Assert.That(session.State.Won, Is.True);
            Assert.That(session.State.Steps, Is.EqualTo(9));
            Assert.That(session.State.Player, Is.EqualTo(session.Level.Goal));
        }

        [Test]
        public void LowerRouteWithoutWait_FourthMoveIsSwept()
        {
            var session = new LevelSession(Level04());
            var results = PlayAll(session, D, D, R, R);

            for (int i = 0; i < 3; i++) Assert.That(results[i].SpentBeat, Is.True, $"move {i + 1}");
            Assert.That(results[3].Swept, Is.True);
            Assert.That(results[3].Attempted.Player, Is.EqualTo(new GridPos(3, 3)));
            Assert.That(session.Level.HeightAt(new GridPos(3, 3)), Is.EqualTo(2));
            Assert.That(results[3].Attempted.Tide.Level, Is.EqualTo(2));
            Assert.That(session.State.Steps, Is.EqualTo(3));
        }

        [Test]
        public void MoveIntoBorderWall_FromStart_IsBlocked()
        {
            var session = new LevelSession(Level04());
            var result = session.Apply(U);
            Assert.That(result.Blocked, Is.True);
            Assert.That(session.State.Steps, Is.EqualTo(0));
        }
    }
}
