using ConNuoc.Core;
using ConNuoc.Input;
using NUnit.Framework;

namespace ConNuoc.Tests
{
    /// <summary>§9 touch mapping and the input cases of §13 (pure parts).</summary>
    public class InputMappingTests
    {
        const float Dpi = 160f; // 1 dp = 1 px
        static readonly float Threshold = GestureMath.DpToPixels(GestureMath.SwipeThresholdDp, Dpi);

        // ---- dp conversion ----

        [Test]
        public void Dp_ScalesWithDpi()
        {
            Assert.That(GestureMath.DpToPixels(40f, 480f), Is.EqualTo(120f));
        }

        [Test]
        public void Dp_FallsBackTo160_WhenDpiIsZero()
        {
            Assert.That(GestureMath.DpToPixels(40f, 0f), Is.EqualTo(40f));
        }

        // ---- swipe ----

        [Test]
        public void SwipeShorterThanThreshold_GivesNoAction()
        {
            Assert.That(GestureMath.ClassifySwipe(39f, 0f, Threshold), Is.Null);
            Assert.That(GestureMath.ClassifySwipe(20f, 20f, Threshold), Is.Null); // 28 dp diagonal
        }

        [TestCase(40f, 0f, Direction.Right)]
        [TestCase(-40f, 0f, Direction.Left)]
        [TestCase(0f, 40f, Direction.Up)] // screen y is up
        [TestCase(0f, -40f, Direction.Down)]
        public void SwipeAtThreshold_MovesAlongAxis(float dx, float dy, Direction expected)
        {
            Assert.That(GestureMath.ClassifySwipe(dx, dy, Threshold), Is.EqualTo(expected));
        }

        [Test]
        public void DiagonalSwipeLeaningHorizontal_IsHorizontalMove()
        {
            Assert.That(GestureMath.ClassifySwipe(50f, 35f, Threshold), Is.EqualTo(Direction.Right));
            Assert.That(GestureMath.ClassifySwipe(-50f, -49f, Threshold), Is.EqualTo(Direction.Left));
        }

        [Test]
        public void DiagonalSwipeLeaningVertical_IsVerticalMove()
        {
            Assert.That(GestureMath.ClassifySwipe(35f, -50f, Threshold), Is.EqualTo(Direction.Down));
        }

        // ---- tap ----

        static readonly GridPos Player = new GridPos(2, 2);

        [TestCase(2, 1, Direction.Up)]
        [TestCase(2, 3, Direction.Down)]
        [TestCase(1, 2, Direction.Left)]
        [TestCase(3, 2, Direction.Right)]
        public void TapOnAdjacentTile_IsMoveTowardIt(int x, int y, Direction expected)
        {
            var tap = TapMapper.Map(new GridPos(x, y), Player, insideBoard: true);
            Assert.That(tap.Kind, Is.EqualTo(TapKind.Move));
            Assert.That(tap.Action, Is.EqualTo(GameAction.Move(expected)));
        }

        [TestCase(4, 2)]
        [TestCase(3, 3)] // a diagonal neighbour is not adjacent
        [TestCase(0, 0)]
        public void TapOnNonAdjacentTile_IsPreviewOnly(int x, int y)
        {
            var tap = TapMapper.Map(new GridPos(x, y), Player, insideBoard: true);
            Assert.That(tap.Kind, Is.EqualTo(TapKind.Preview));
            Assert.That(tap.Tile, Is.EqualTo(new GridPos(x, y)));
        }

        [Test]
        public void TapOnPlayer_DoesNothing_WaitIsButtonOnly()
        {
            Assert.That(TapMapper.Map(Player, Player, true).Kind, Is.EqualTo(TapKind.None));
        }

        [Test]
        public void TapOutsideBoard_DoesNothing()
        {
            Assert.That(TapMapper.Map(new GridPos(2, 1), Player, false).Kind, Is.EqualTo(TapKind.None));
        }

        [Test]
        public void TapOnNonAdjacentTile_SpendsNoBeat()
        {
            var session = new LevelSession(TestLevels.Level04());
            var tap = TapMapper.Map(new GridPos(5, 3), session.State.Player, true);
            Assert.That(tap.Kind, Is.EqualTo(TapKind.Preview));
            // A preview never becomes a GameAction, so the session is untouched.
            Assert.That(session.State.Steps, Is.EqualTo(0));
            Assert.That(session.Log.Count, Is.EqualTo(0));
        }

        // ---- gesture tracker ----

        static GestureTracker Tracker() => new GestureTracker(Threshold);

        [Test]
        public void Tracker_ShortStillTouch_IsTap()
        {
            var t = Tracker();
            t.Begin(100, 100, 0f);
            Assert.That(t.Update(0.2f).Kind, Is.EqualTo(GestureKind.None));
            var g = t.End(103, 98, 0.25f);
            Assert.That(g.Kind, Is.EqualTo(GestureKind.Tap));
            Assert.That(g.StartX, Is.EqualTo(100f));
        }

        [Test]
        public void Tracker_SwipeFiresOnceWhenThresholdIsCrossed()
        {
            var t = Tracker();
            t.Begin(100, 100, 0f);
            Assert.That(t.Move(120, 100, 0.03f).Kind, Is.EqualTo(GestureKind.None));
            var swipe = t.Move(145, 105, 0.06f);
            Assert.That(swipe.Kind, Is.EqualTo(GestureKind.Swipe));
            Assert.That(swipe.Direction, Is.EqualTo(Direction.Right));
            Assert.That(t.Move(300, 100, 0.1f).Kind, Is.EqualTo(GestureKind.None));
            Assert.That(t.End(300, 100, 0.12f).Kind, Is.EqualTo(GestureKind.None));
        }

        [Test]
        public void Tracker_FastFlickCrossingOnlyAtRelease_IsSwipe()
        {
            var t = Tracker();
            t.Begin(100, 100, 0f);
            var g = t.End(100, 30, 0.05f);
            Assert.That(g.Kind, Is.EqualTo(GestureKind.Swipe));
            Assert.That(g.Direction, Is.EqualTo(Direction.Down));
        }

        [Test]
        public void Tracker_HoldStill_StartsLongPress_ThenEndsOnRelease()
        {
            var t = Tracker();
            t.Begin(100, 100, 0f);
            Assert.That(t.Update(0.34f).Kind, Is.EqualTo(GestureKind.None));
            Assert.That(t.Update(0.35f).Kind, Is.EqualTo(GestureKind.LongPressStart));
            Assert.That(t.Update(0.5f).Kind, Is.EqualTo(GestureKind.None));
            Assert.That(t.Move(200, 100, 0.6f).Kind, Is.EqualTo(GestureKind.None), "no swipe after a long press");
            Assert.That(t.End(200, 100, 0.7f).Kind, Is.EqualTo(GestureKind.LongPressEnd));
        }

        // ---- hold buttons ----

        [Test]
        public void ResetQuickTap_DoesNotReset_AndAsksForHint()
        {
            var hold = new HoldToConfirm();
            hold.Press(0f);
            Assert.That(hold.Tick(0.1f), Is.False);
            Assert.That(hold.Release(), Is.True, "short tap shows the hold-to-restart hint");
        }

        [Test]
        public void ResetHeldFor06Seconds_Resets()
        {
            var hold = new HoldToConfirm();
            hold.Press(0f);
            Assert.That(hold.Tick(0.59f), Is.False);
            Assert.That(hold.Progress(0.3f), Is.EqualTo(0.5f).Within(1e-4));
            Assert.That(hold.Tick(0.6f), Is.True);
            Assert.That(hold.Tick(0.9f), Is.False, "fires once");
            Assert.That(hold.Release(), Is.False, "not a short tap");
        }

        [Test]
        public void UndoHold_RepeatsEvery015Seconds()
        {
            var hold = new HoldToRepeat();
            int fired = hold.Press(0f);
            fired += hold.Tick(0.1f);
            fired += hold.Tick(0.16f);
            fired += hold.Tick(0.46f);
            Assert.That(fired, Is.EqualTo(4)); // press + 0.15 + 0.30 + 0.45
            hold.Release();
            Assert.That(hold.Tick(1f), Is.EqualTo(0));
        }

        // ---- Android Back ----

        [Test]
        public void BackInLevel_OpensPause_AndLeavesTheLevelUntouched()
        {
            var session = TestLevels.Play(TestLevels.Level04(), TestLevels.D, TestLevels.D);
            var before = session.State;
            Assert.That(BackButton.Resolve(AppScreen.Level), Is.EqualTo(BackResult.OpenPause));
            Assert.That(session.State, Is.SameAs(before));
            Assert.That(session.Undo.Count, Is.EqualTo(2));
        }

        [Test]
        public void BackInPauseMenu_ReturnsToLevel()
        {
            Assert.That(BackButton.Resolve(AppScreen.PauseMenu), Is.EqualTo(BackResult.ClosePause));
        }

        [Test]
        public void BackOnTitle_AsksToQuit()
        {
            Assert.That(BackButton.Resolve(AppScreen.Title), Is.EqualTo(BackResult.AskQuit));
        }

        [Test]
        public void BackOnMap_GoesBackToTheTitleMenu()
        {
            // 3D remake: the map is a menu under the new title screen (§9 "ở menu: quay về màn trước").
            Assert.That(BackButton.Resolve(AppScreen.Map), Is.EqualTo(BackResult.GoBack));
        }
    }
}
