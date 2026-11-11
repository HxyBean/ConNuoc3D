using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// Mây: stands on the tile top or the raft deck; hops, bumps and gets swept. While she is on a raft she
    /// is glued to its deck (rides along, rises and falls and bobs with it).
    /// </summary>
    public class PlayerView : MonoBehaviour
    {
        public const float MoveSeconds = 0.2f;
        public const float SweptSeconds = 0.3f;
        public const float BumpSeconds = 0.12f;
        const float BumpDistance = 0.18f;
        const float SweptReach = 0.55f;   // how far toward the flooded tile she lunges
        const float WaveAmplitude = 0.08f;

        enum Motion { None, Move, Ride, Bump, Swept }

        // ---- Inspector ----
        [SerializeField] BoardView board;
        [SerializeField] RaftView rafts;
        [SerializeField] float hopHeight = 0.3f;
        [Tooltip("Progress along the hop (0..1 in, 0..1 out).")]
        [SerializeField] AnimationCurve hopCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        // ---- State ----
        Motion motion;
        int raft = GameState.NoRaft;  // raft under Mây in the latest state
        Vector3 start, fixedTarget, offset;
        float startedAt, duration;
        public bool IsAnimating => motion != Motion.None;

        // LateUpdate runs after RaftView moved the rafts this frame, so Mây never lags one frame behind her deck
        void LateUpdate()
        {
            if (motion == Motion.None)
            {
                if (raft != GameState.NoRaft) transform.position = rafts.DeckPoint(raft);
                return;
            }
            float t = Mathf.Clamp01((Time.unscaledTime - startedAt) / duration);
            transform.position = Evaluate(t);
            if (t >= 1f) FinishNow();
        }

        // ---- Public API ----
        public void Place(GameState state)
        {
            motion = Motion.None;
            raft = state.RaftAt(state.Player);
            fixedTarget = StandPoint(state, state.Player);
            transform.position = RestPoint();
        }

        /// <summary>A Move or a Wait: hop to the new tile, or ride the raft that carried her.</summary>
        public void AnimateMove(GameState from, GameState to)
        {
            raft = to.RaftAt(to.Player);
            fixedTarget = StandPoint(to, to.Player);
            bool riding = raft != GameState.NoRaft && from.Rafts[raft] == from.Player;
            Begin(riding ? Motion.Ride : Motion.Move, MoveSeconds);
        }

        /// <summary>Blocked move or lever pull: a short push toward <paramref name="direction"/> and back.</summary>
        public void AnimateBump(GameState state, Direction direction)
        {
            raft = state.RaftAt(state.Player);
            fixedTarget = StandPoint(state, state.Player);
            offset = DirectionVector(state.Player, direction) * BumpDistance;
            Begin(Motion.Bump, BumpSeconds);
        }

        /// <summary>Lunge toward the tile, sink to where she would stand under the water, shake, snap back home.</summary>
        public void AnimateSwept(GameState home, GameState attempted)
        {
            raft = home.RaftAt(home.Player);
            fixedTarget = StandPoint(home, home.Player);
            var sink = StandPoint(attempted, attempted.Player);
            var homeCentre = board.CenterOf(home.Player);
            offset = Vector3.Lerp(homeCentre, board.CenterOf(attempted.Player), SweptReach) - homeCentre;
            offset.y = sink.y - fixedTarget.y;
            Begin(Motion.Swept, SweptSeconds);
        }

        public void FinishNow()
        {
            motion = Motion.None;
            transform.position = RestPoint();
        }

        // ---- Helpers ----
        void Begin(Motion kind, float seconds)
        {
            start = transform.position;
            motion = kind;
            startedAt = Time.unscaledTime;
            duration = seconds;
        }

        /// <summary>Where Mây stands when nothing plays: on her raft's deck (live), else on the tile top.</summary>
        Vector3 RestPoint() => raft != GameState.NoRaft ? rafts.DeckPoint(raft) : fixedTarget;

        Vector3 Evaluate(float t)
        {
            switch (motion)
            {
                case Motion.Move: return Hop(t);
                case Motion.Ride: return RestPoint();
                case Motion.Bump: return RestPoint() + offset * Mathf.Sin(t * Mathf.PI);
                default: return Swept(t);
            }
        }

        Vector3 Hop(float t)
        {
            var end = RestPoint();
            bool changesTile = (end - start).sqrMagnitude > 0.25f;
            float lift = changesTile ? Mathf.Sin(t * Mathf.PI) * hopHeight : 0f;
            return Vector3.Lerp(start, end, hopCurve.Evaluate(t)) + Vector3.up * lift;
        }

        Vector3 Swept(float t)
        {
            var home = RestPoint();
            var sunk = home + offset;
            if (t < 0.35f) return Vector3.Lerp(start, sunk, EaseOut(t / 0.35f));
            if (t < 0.75f) return sunk + board.transform.right * (Mathf.Sin((t - 0.35f) / 0.4f * Mathf.PI * 4f) * WaveAmplitude);
            return Vector3.Lerp(sunk, home, EaseOut((t - 0.75f) / 0.25f));
        }

        Vector3 StandPoint(GameState state, GridPos tile) =>
            board.transform.TransformPoint(board.Metrics.CellCenter(tile) + Vector3.up * board.Metrics.StandY(board.Level, state, tile));

        Vector3 DirectionVector(GridPos from, Direction direction) =>
            (board.CenterOf(from.Step(direction)) - board.CenterOf(from)).normalized;

        static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
    }
}
