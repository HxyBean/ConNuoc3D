using System.Collections.Generic;
using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// Rafts: a floating raft has water under it and bobs; a grounded raft rests on the tile top.
    /// Floating/grounded always comes from TideRules.IsRaftFloating.
    /// </summary>
    public class RaftView : MonoBehaviour
    {
        // ---- Inspector ----
        [SerializeField] BoardView board;
        [SerializeField] float bobAmplitude = 0.02f;
        [SerializeField] float bobSeconds = 1.6f;

        // ---- State ----
        readonly List<RaftPose> rafts = new List<RaftPose>();
        float animationStart;
        public bool IsAnimating { get; private set; }

        // Update is called once per frame
        void Update()
        {
            float t = IsAnimating ? Mathf.Clamp01((Time.unscaledTime - animationStart) / PlayerView.MoveSeconds) : 1f;
            float eased = Mathf.SmoothStep(0f, 1f, t);
            for (int i = 0; i < rafts.Count; i++) rafts[i].Apply(eased, Bob(i));
            if (t >= 1f) IsAnimating = false;
        }

        // ---- Public API ----
        public void Build(LevelData level)
        {
            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
            rafts.Clear();
            for (int i = 0; i < level.Rafts.Count; i++) rafts.Add(new RaftPose(Spawn(i)));
            IsAnimating = false;
        }

        /// <summary>Moves every raft to its tile, on the water when floating or on the tile top when grounded.</summary>
        public void Show(GameState state, bool animate)
        {
            for (int i = 0; i < rafts.Count; i++)
                rafts[i].Retarget(TargetOf(state, i), TideRules.IsRaftFloating(state, board.Level, i), animate);
            animationStart = Time.unscaledTime;
            IsAnimating = animate;
            if (!animate) Update();
        }

        public void FinishNow()
        {
            IsAnimating = false;
            Update();
        }

        /// <summary>World position of the centre of a raft's deck right now (also mid-animation, bob included).</summary>
        public Vector3 DeckPoint(int raftIndex) =>
            rafts[raftIndex].Transform.position + Vector3.up * board.Metrics.raftThickness;

        // ---- Helpers ----
        Transform Spawn(int index)
        {
            var raft = Instantiate(board.Style.raftPrefab, transform);
            raft.name = $"Raft {index}";
            return raft.transform;
        }

        /// <summary>Bottom of the raft, in world space (BoardMetrics.RaftBottomY).</summary>
        Vector3 TargetOf(GameState state, int index)
        {
            var tile = state.Rafts[index];
            int water = TideRules.WaterLevelAt(state, board.Level, tile);
            float bottom = board.Metrics.RaftBottomY(board.Level.HeightAt(tile), water);
            return board.CenterOf(tile) + board.transform.up * bottom;
        }

        float Bob(int index) =>
            Mathf.Sin((Time.unscaledTime / bobSeconds + index * 0.37f) * 2f * Mathf.PI) * bobAmplitude;

        /// <summary>One raft: where it was, where it goes, and whether it floats at the end (only floating rafts bob).</summary>
        sealed class RaftPose
        {
            public readonly Transform Transform;
            Vector3 from, to, rest; // rest = where the raft is without its bob
            bool floating;

            public RaftPose(Transform transform)
            {
                Transform = transform;
                rest = from = to = transform.position;
            }

            public void Retarget(Vector3 target, bool isFloating, bool animate)
            {
                from = animate ? rest : target;
                to = target;
                floating = isFloating;
            }

            public void Apply(float eased, float bob)
            {
                rest = Vector3.Lerp(from, to, eased);
                Transform.position = rest + Vector3.up * (floating ? bob : 0f);
            }
        }
    }
}
