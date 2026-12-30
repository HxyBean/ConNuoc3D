using ConNuoc.Core;

namespace ConNuoc.Input
{
    public enum GestureKind { None, Swipe, Tap, LongPressStart, LongPressEnd }

    public readonly struct Gesture
    {
        public readonly GestureKind Kind;
        public readonly Direction Direction;

        /// <summary>Where the finger went down (screen pixels): the tile a tap or long press refers to.</summary>
        public readonly float StartX;
        public readonly float StartY;

        public Gesture(GestureKind kind, Direction direction, float startX, float startY)
        {
            Kind = kind;
            Direction = direction;
            StartX = startX;
            StartY = startY;
        }

        public static readonly Gesture None = default;
    }

    /// <summary>
    /// One-finger gesture state machine (pure, time passed in).
    /// Swipe fires as soon as the finger travels the threshold (once per touch).
    /// Holding still for <see cref="GestureMath.LongPressSeconds"/> starts a long press, released → LongPressEnd.
    /// Releasing earlier without travelling the threshold is a tap.
    /// </summary>
    public sealed class GestureTracker
    {
        readonly float thresholdPixels;
        readonly float longPressSeconds;

        bool active;
        bool swiped;
        bool longPressing;
        float startX, startY, startTime;

        public GestureTracker(float thresholdPixels, float longPressSeconds = GestureMath.LongPressSeconds)
        {
            this.thresholdPixels = thresholdPixels;
            this.longPressSeconds = longPressSeconds;
        }

        public bool IsActive => active;

        public void Begin(float x, float y, float time)
        {
            active = true;
            swiped = false;
            longPressing = false;
            startX = x;
            startY = y;
            startTime = time;
        }

        public Gesture Move(float x, float y, float time)
        {
            if (!active || swiped || longPressing) return Gesture.None;
            var direction = GestureMath.ClassifySwipe(x - startX, y - startY, thresholdPixels);
            if (!direction.HasValue) return Update(time);
            swiped = true;
            return Make(GestureKind.Swipe, direction.Value);
        }

        public Gesture Update(float time)
        {
            if (!active || swiped || longPressing || time - startTime < longPressSeconds) return Gesture.None;
            longPressing = true;
            return Make(GestureKind.LongPressStart);
        }

        public Gesture End(float x, float y, float time)
        {
            if (!active) return Gesture.None;
            active = false;
            if (longPressing) return Make(GestureKind.LongPressEnd);
            if (swiped) return Gesture.None;
            // A fast flick may only cross the threshold on release.
            var direction = GestureMath.ClassifySwipe(x - startX, y - startY, thresholdPixels);
            return direction.HasValue ? Make(GestureKind.Swipe, direction.Value) : Make(GestureKind.Tap);
        }

        public void Cancel()
        {
            active = false;
        }

        Gesture Make(GestureKind kind, Direction direction = default) => new Gesture(kind, direction, startX, startY);
    }
}
