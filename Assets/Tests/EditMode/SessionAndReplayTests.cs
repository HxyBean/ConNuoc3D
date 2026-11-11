using System;
using System.Collections.Generic;
using ConNuoc.Core;
using NUnit.Framework;
using static ConNuoc.Tests.TestLevels;

namespace ConNuoc.Tests
{
    /// <summary>Undo / Reset / Hint (§3, §9), the action log and replay after the app is killed (§10, §13).</summary>
    public class SessionAndReplayTests
    {
        // ---- Undo / Reset / Hint never spend a beat ----

        [Test]
        public void Undo_RestoresPreviousState_IncludingTide()
        {
            var session = Play(Level04(), D, D);
            var afterOne = Play(Level04(), D).State;

            var result = session.Apply(GameAction.Undo);
            Assert.That(result.Outcome, Is.EqualTo(TurnOutcome.Undone));
            Assert.That(session.State, Is.EqualTo(afterOne));
            Assert.That(session.State.Steps, Is.EqualTo(1));
        }

        [Test]
        public void Undo_WithNothingToUndo_IsIgnored()
        {
            var session = new LevelSession(Level04());
            var start = session.State;
            Assert.That(session.Apply(GameAction.Undo).Outcome, Is.EqualTo(TurnOutcome.Ignored));
            Assert.That(session.State, Is.SameAs(start));
        }

        [Test]
        public void Undo_AfterWinning_ReturnsToPlay()
        {
            var session = Play(Level04(), D, D, R, W, R, R, R, U, U);
            session.Apply(GameAction.Undo);
            Assert.That(session.State.Won, Is.False);
            Assert.That(session.State.Steps, Is.EqualTo(8));
        }

        [Test]
        public void Reset_ReturnsToStart_AndClearsUndoAndLog()
        {
            var level = Level04();
            var session = Play(level, D, D, R);
            var result = session.Apply(GameAction.Reset);

            Assert.That(result.Outcome, Is.EqualTo(TurnOutcome.Restarted));
            Assert.That(session.State, Is.EqualTo(GameState.Initial(level)));
            Assert.That(session.Undo.Count, Is.EqualTo(0));
            Assert.That(session.Log.Count, Is.EqualTo(0));
        }

        [Test]
        public void Hint_ChangesNothing()
        {
            var session = Play(Level04(), D, D);
            var before = session.State;
            Assert.That(session.Apply(GameAction.Hint).Outcome, Is.EqualTo(TurnOutcome.Ignored));
            Assert.That(session.State, Is.SameAs(before));
            Assert.That(session.Log.Count, Is.EqualTo(2));
        }

        // ---- what gets recorded ----

        [Test]
        public void SweptAndBlockedTurns_AreNotRecorded()
        {
            var session = Play(Level04(), R, R, U); // R ok, R swept, U into wall
            Assert.That(session.Undo.Count, Is.EqualTo(1));
            Assert.That(session.Log.Serialize(), Is.EqualTo("R"));
        }

        [Test]
        public void UndoDepth_AlwaysEqualsLogLength()
        {
            var session = new LevelSession(Level04());
            var actions = new[] { D, D, R, R, GameAction.Undo, W, GameAction.Hint, L, GameAction.Undo, R, W };
            foreach (var action in actions)
            {
                session.Apply(action);
                Assert.That(session.Undo.Count, Is.EqualTo(session.Log.Count), $"after {action}");
            }
        }

        // ---- log text form ----

        [Test]
        public void Log_SerializesOneLetterPerAction_AndRoundTrips()
        {
            var session = Play(Level04(), D, D, R, W, R, R, R, U, U);
            Assert.That(session.Log.Serialize(), Is.EqualTo("DDRWRRRUU"));
            Assert.That(ActionLog.Deserialize("DDRWRRRUU"), Is.EqualTo(session.Log.Actions));
        }

        [Test]
        public void Log_UnknownLetter_Throws()
        {
            Assert.Throws<FormatException>(() => ActionLog.Deserialize("DDX"));
        }

        [Test]
        public void Log_RejectsActionsThatSpendNoBeat()
        {
            var log = new ActionLog();
            Assert.Throws<ArgumentException>(() => log.Append(GameAction.Undo));
            Assert.Throws<ArgumentException>(() => log.Append(GameAction.Reset));
            Assert.Throws<ArgumentException>(() => log.Append(GameAction.Hint));
        }

        [Test]
        public void Log_Empty_DeserializesToNoActions()
        {
            Assert.That(ActionLog.Deserialize(""), Is.Empty);
            Assert.That(ActionLog.Deserialize(null), Is.Empty);
        }

        // ---- §13: save the log mid-level, replay, get the identical state and undo stack ----

        [Test]
        public void ReplayMidLevel_RebuildsIdenticalStateAndUndoStack()
        {
            var level = Level04();
            var original = Play(level, D, D, R, R, W, GameAction.Undo, L, R, GameAction.Hint, R);
            string saved = original.Log.Serialize();

            var restored = ActionLog.Replay(level, ActionLog.Deserialize(saved));

            Assert.That(restored.State, Is.EqualTo(original.State));
            Assert.That(restored.Undo.Count, Is.EqualTo(original.Undo.Count));
            Assert.That(restored.Log.Serialize(), Is.EqualTo(saved));
            Assert.That(DrainUndo(restored), Is.EqualTo(DrainUndo(original)));
        }

        [Test]
        public void ReplayFullSolution_EndsWon()
        {
            var restored = ActionLog.Replay(Level04(), ActionLog.Deserialize("DDRWRRRUU"));
            Assert.That(restored.State.Won, Is.True);
            Assert.That(restored.State.Steps, Is.EqualTo(9));
            Assert.That(restored.Undo.Count, Is.EqualTo(9));
        }

        [Test]
        public void ReplayEmptyLog_IsLevelStart()
        {
            var level = Level04();
            var restored = ActionLog.Replay(level, ActionLog.Deserialize(""));
            Assert.That(restored.State, Is.EqualTo(GameState.Initial(level)));
            Assert.That(restored.Undo.Count, Is.EqualTo(0));
        }

        static List<GameState> DrainUndo(LevelSession session)
        {
            var states = new List<GameState>();
            while (session.Undo.TryPop(out var state)) states.Add(state);
            return states;
        }
    }
}
