using System;
using ConNuoc.Core;
using UnityEngine;

namespace ConNuoc.Game
{
    /// <summary>
    /// Every number of the 3D board (01_CAU_TRUC_GAME.md §7). Pure maths on LevelData/GameState,
    /// no scene access, so EditMode tests can lock the "looks flooded ⇔ is flooded" contract.
    /// </summary>
    [Serializable]
    public class BoardMetrics
    {
        // ---- Tunable (shown inside BoardStyle) ----
        [Tooltip("B: top of a height-0 tile.")] public float baseHeight = 0.2f;
        [Tooltip("S: one height level.")] public float step = 0.25f;
        [Tooltip("A wall with nothing behind it to hide (row y-1 is wall or outside) stands this many steps above B; other walls match rock.")]
        public int wallSteps = 5;
        public float raftThickness = 0.18f;
        [Tooltip("How deep a floating raft sits in the water.")] public float raftDraft = 0.08f;

        /// <summary>G: the water surface sits half a step above a tile of the same level.</summary>
        public float Gap => step / 2f;

        // ---- Positions (board space: tile (x, y) → (x, 0, -y)) ----

        /// <summary>Centre of the tile's footprint on the ground plane (Y = 0); row 0 is farthest from the camera.</summary>
        public Vector3 CellCenter(GridPos tile) => new Vector3(tile.X, 0f, -tile.Y);

        /// <summary>Top face of a ground tile of height 0..4 (B + h·S). Walls use <see cref="WallTopY"/>.</summary>
        public float TopY(int height) => baseHeight + height * step;

        /// <summary>
        /// Wall top (NOTES.md, step 0.5): tall when the tile right behind it (row y − 1) is a wall or off the
        /// grid, since there is nothing behind it to hide; otherwise as high as rock, the lowest top that
        /// still stands G above the highest water.
        /// </summary>
        public float WallTopY(LevelData level, GridPos tile) =>
            HidesNothing(level, tile) ? baseHeight + wallSteps * step : TopY(LevelData.RockHeight);

        /// <summary>Top of whatever block stands on the tile: wall or ground.</summary>
        public float BlockTopY(LevelData level, GridPos tile) =>
            level.IsWall(tile) ? WallTopY(level, tile) : TopY(level.HeightAt(tile));

        /// <summary>Water surface at level w (B + w·S + G): always between two steps, never level with a tile top.</summary>
        public float WaterY(int waterLevel) => TopY(waterLevel) + Gap;

        /// <summary>Floating: RaftDraft below the surface. Grounded: resting on the tile top.</summary>
        public float RaftBottomY(int tileHeight, int waterLevel) =>
            TideRules.IsRaftFloating(tileHeight, waterLevel) ? WaterY(waterLevel) - raftDraft : TopY(tileHeight);

        public float RaftDeckY(int tileHeight, int waterLevel) => RaftBottomY(tileHeight, waterLevel) + raftThickness;

        /// <summary>Where Mây's feet are on <paramref name="tile"/>: the raft deck if a raft is there, else the tile top.</summary>
        public float StandY(LevelData level, GameState state, GridPos tile)
        {
            int height = level.HeightAt(tile);
            if (state.RaftAt(tile) == GameState.NoRaft) return TopY(height);
            return RaftDeckY(height, TideRules.WaterLevelAt(state, level, tile));
        }

        // ---- Checks ----
        public bool IsValid(out string reason)
        {
            reason = FirstProblem();
            return reason == null;
        }

        // ---- Helpers ----
        bool HidesNothing(LevelData level, GridPos tile)
        {
            var behind = new GridPos(tile.X, tile.Y - 1);
            return !level.InBounds(behind) || level.IsWall(behind);
        }

        string FirstProblem()
        {
            if (step <= 0f) return "step must be > 0";
            if (raftDraft < 0f || raftDraft >= Gap)
                return "raftDraft must be in [0, Gap): a raft floating on a just-flooded tile (water = h) needs water under it";
            if (raftThickness <= raftDraft) return "raftThickness must be > raftDraft, or the deck is under water";
            if (wallSteps < LevelData.RockHeight) return "wallSteps must be >= 4, or a tall wall is lower than rock";
            return null;
        }
    }
}
