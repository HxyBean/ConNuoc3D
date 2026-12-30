using ConNuoc.Core;
using ConNuoc.Game;
using NUnit.Framework;

namespace ConNuoc.Tests
{
    /// <summary>§9 turn pacing and the "3 inputs during an animation → 2 run" case of §13.</summary>
    public class TurnQueueTests
    {
        [Test]
        public void ThreeMovesDuringAnimation_OnlyTwoRun()
        {
            var queue = new TurnQueue();
            int executed = 0;

            Assert.That(queue.Submit(GameAction.Right), Is.EqualTo(QueueDecision.RunNow));
            executed++;
            queue.BeginTurnAnimation();

            Assert.That(queue.Submit(GameAction.Right), Is.EqualTo(QueueDecision.Queued));
            Assert.That(queue.Submit(GameAction.Right), Is.EqualTo(QueueDecision.Dropped));

            while (queue.Finish(out _))
            {
                executed++;
                queue.BeginTurnAnimation();
            }

            Assert.That(executed, Is.EqualTo(2));
        }

        [Test]
        public void Idle_RunsImmediately()
        {
            Assert.That(new TurnQueue().Submit(GameAction.Wait), Is.EqualTo(QueueDecision.RunNow));
        }

        [Test]
        public void UndoDuringAnimation_ClearsQueueAndInterrupts()
        {
            var queue = new TurnQueue();
            queue.Submit(GameAction.Down);
            queue.BeginTurnAnimation();
            queue.Submit(GameAction.Down);

            Assert.That(queue.Submit(GameAction.Undo), Is.EqualTo(QueueDecision.RunNowInterrupting));
            Assert.That(queue.HasPending, Is.False);
            Assert.That(queue.Finish(out _), Is.False);
        }

        [Test]
        public void ResetDuringAnimation_ClearsQueueAndInterrupts()
        {
            var queue = new TurnQueue();
            queue.BeginTurnAnimation();
            queue.Submit(GameAction.Left);
            Assert.That(queue.Submit(GameAction.Reset), Is.EqualTo(QueueDecision.RunNowInterrupting));
            Assert.That(queue.HasPending, Is.False);
        }

        [Test]
        public void SweptWave_AcceptsNothingUntilItEnds()
        {
            var queue = new TurnQueue();
            queue.BeginSweptAnimation();
            Assert.That(queue.Submit(GameAction.Right), Is.EqualTo(QueueDecision.Dropped));
            Assert.That(queue.Submit(GameAction.Undo), Is.EqualTo(QueueDecision.Dropped));
            queue.Finish(out _);
            Assert.That(queue.Submit(GameAction.Right), Is.EqualTo(QueueDecision.RunNow));
        }

        [Test]
        public void Hint_NeverWaitsForAnimation()
        {
            var queue = new TurnQueue();
            queue.BeginTurnAnimation();
            Assert.That(queue.Submit(GameAction.Hint), Is.EqualTo(QueueDecision.RunNow));
            Assert.That(queue.HasPending, Is.False);
        }
    }
}
