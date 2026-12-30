using System;
using System.Collections.Generic;
using ConNuoc.Core;
using NUnit.Framework;

namespace ConNuoc.Tests
{
    /// <summary>CORE_MECHANICS §3: the 6-beat ping-pong tide.</summary>
    public class TidePhaseTests
    {
        static IEnumerable<int> Levels(TidePhase start, int beats)
        {
            var phase = start;
            for (int i = 0; i < beats; i++)
            {
                phase = phase.Next();
                yield return phase.Level;
            }
        }

        [Test]
        public void Cycle_FromZeroUp_PingPongs()
        {
            Assert.That(Levels(new TidePhase(0, true), 7), Is.EqualTo(new[] { 1, 2, 3, 2, 1, 0, 1 }));
        }

        [Test]
        public void Cycle_FromTwoDown_PingPongs()
        {
            Assert.That(Levels(new TidePhase(2, false), 6), Is.EqualTo(new[] { 1, 0, 1, 2, 3, 2 }));
        }

        [TestCase(0, true)]
        [TestCase(1, true)]
        [TestCase(2, true)]
        [TestCase(3, false)]
        [TestCase(2, false)]
        [TestCase(1, false)]
        public void Cycle_ReturnsToStart_AfterSixBeats(int level, bool rising)
        {
            var start = new TidePhase(level, rising);
            Assert.That(start.Advance(TidePhase.CycleLength), Is.EqualTo(start));
        }

        [Test]
        public void TopOfTide_DeclaredUp_TurnsAroundToFalling()
        {
            var phase = new TidePhase(3, rising: true);
            Assert.That(phase.Rising, Is.False);
            Assert.That(phase.Next().Level, Is.EqualTo(2));
        }

        [Test]
        public void BottomOfTide_DeclaredDown_TurnsAroundToRising()
        {
            var phase = new TidePhase(0, rising: false);
            Assert.That(phase.Rising, Is.True);
            Assert.That(phase.Next().Level, Is.EqualTo(1));
        }

        [TestCase(-1)]
        [TestCase(4)]
        public void Level_OutsideZeroToThree_Throws(int level)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TidePhase(level, true));
        }
    }
}
